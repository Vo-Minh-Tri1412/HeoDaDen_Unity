using System;
using System.Collections;
using MochiGrove.Gameplay.Runtime.Input;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.Environment.Integration;
using MochiGrove.World.Runtime;
using UnityEngine;
namespace MochiGrove.Training.Runtime
{
    [DefaultExecutionOrder(-200)]
    public sealed class TrainingEntry : MonoBehaviour
    {
        [SerializeField] private TrainingDefinition definition;
        [SerializeField] private WorldStreamer world;
        [SerializeField] private GameplayInputBindings bindings;
        [SerializeField] private ThirdPersonView view;
        [SerializeField] private TrainingHUD hud;
        [SerializeField] private TrainingAudioPresenter audioPresenter;
        [SerializeField] private EnvironmentWorldHost environment;
        [SerializeField] private Transform returnAnchor;
        [SerializeField] private Transform contentRoot;
        [SerializeField] private bool autoStart = true;
        private SimulationClock clock;
        private TimeOverrideService time;
        private InputModeRouter modes;
        private GameplayInputSource controls;
        private TimeOverrideLease pause;
        private InputModeLease menu;
        private TrainingSession session;
        private bool initialized, operation, priorBackground;
        private int actorSequence;
        public TrainingSession Session => session;
        public WorldStreamer World => world;
        public TrainingDefinition Definition => definition;
        public ThirdPersonView View => view;
        public GameplayInputSource Controls => controls;
        public SimulationClock Clock => clock;
        public TimeOverrideService TimeService => time;
        public InputModeRouter InputModes => modes;
        public bool OperationActive => operation;
        public EnvironmentWorldHost Environment => environment;
        public bool PauseOnFocusLoss { get; set; } = true;
        public TrainingResult LastResult { get; private set; }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            try
            {
                if (definition == null || world == null || bindings == null || view == null || hud == null || returnAnchor == null || contentRoot == null ||
                    world.gameObject.scene != gameObject.scene) throw new InvalidOperationException("Standalone training host bindings/owned world missing.");
                definition.Validate(); hud.Validate(); view.Validate();
                if (!world.enabled) world.enabled = true;
                world.SetFocus(returnAnchor);
                priorBackground = Application.runInBackground; Application.runInBackground = true;
                clock = new SimulationClock(); time = new TimeOverrideService(new UnityTimeBackend());
                modes = new InputModeRouter(new UnityCursorBackend()); controls = new GameplayInputSource(bindings, modes);
                if (environment != null) environment.Initialize(world, clock, true);
                hud.BindControls(controls.Actions); view.BindTarget(returnAnchor, true);
                hud.StartRequested += RequestStart; hud.ResumeRequested += Resume;
                hud.ResetRequested += RequestReset; hud.ExitRequested += RequestExit;
                initialized = true;
                if (autoStart) RequestStart(); else OpenMenu();
            }
            catch (Exception exception) { Debug.LogError("[TrainingEntry] " + exception.Message, this); Cleanup(); enabled = false; }
        }
        private void Update()
        {
            if (!initialized) return;
            var frame = controls.Read();
            if (frame.Pause && operation && session?.Phase == TrainingPhase.Loading) RequestExit();
            if (frame.Pause && !operation && session != null && (session.Phase == TrainingPhase.Active || session.Phase == TrainingPhase.Paused))
            { if (hud.MenuVisible) Resume(); else OpenMenu(); }
            if (!operation) session?.ProcessInput(frame, Time.unscaledTimeAsDouble);
            clock.Accumulate(Time.unscaledDeltaTime * time.EffectiveScale);
            while (clock.TryStep()) { session?.Step(); environment?.Step(clock.Tick); audioPresenter?.Step(); }
            if (!operation && session != null && session.NeedsReturn) StartReset(false);
            if (!operation && session?.Phase == TrainingPhase.Failed && menu == null) OpenMenu();
            hud.Refresh(session, operation);
        }
        private void LateUpdate() => session?.Present();
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && PauseOnFocusLoss && initialized && !Application.isBatchMode && !operation && session?.Phase == TrainingPhase.Active) OpenMenu();
        }
        public void RequestStart()
        {
            if (!initialized || operation || (session != null && session.Phase != TrainingPhase.Stopped)) return;
            operation = true; StartCoroutine(EnterRoutine());
        }
        private IEnumerator EnterRoutine()
        {
            CloseScopes();
            session = new TrainingSession(); session.Ended += OnEnded;
            try
            {
                yield return session.Begin(new TrainingContext(definition, world, clock, time, modes, view, contentRoot, ++actorSequence,
                    environment != null ? environment.ProjectileObservers : null));
                if (session.Phase == TrainingPhase.Active && environment != null)
                    if (!BindEnvironmentContents()) yield break;
                if (session.Phase == TrainingPhase.Active) audioPresenter?.Bind(session.Actor, clock);
                if (session.Error != null) Debug.LogWarning("[Training] " + session.Error);
                if (session.Phase != TrainingPhase.Active) OpenMenu();
            }
            finally { operation = false; }
        }
        public void RequestReset() => StartReset(true);
        private bool BindEnvironmentContents()
        {
            try { environment.BindHierarchy(contentRoot, new Guid(actorSequence, 0x0114, 0x0B01, new byte[8])); return true; }
            catch (Exception) { session.Abort(); OpenMenu(); return false; }
        }
        private void StartReset(bool clear)
        {
            if (operation || session == null) return;
            operation = true; StartCoroutine(ResetRoutine(clear));
        }
        private IEnumerator ResetRoutine(bool clear)
        {
            try { yield return session.Reset(clear); if (session.Error != null) Debug.LogWarning("[Training] " + session.Error); }
            finally { operation = false; }
        }
        public void RequestExit()
        {
            if (session == null || session.Phase == TrainingPhase.Stopped) return;
            if (operation) StopAllCoroutines();
            operation = true; StartCoroutine(ExitRoutine());
        }
        private IEnumerator ExitRoutine()
        {
            audioPresenter?.Unbind();
            CloseScopes();
            try { yield return session.Stop(TrainingEndReason.UserExit); OpenMenu(); }
            finally { operation = false; }
        }
        private void OpenMenu()
        {
            session?.SetPaused(true);
            if (menu == null) menu = modes.Acquire(InputMode.UI);
            if (pause == null) pause = time.Acquire(0);
            hud.ShowMenu(session != null && session.Phase != TrainingPhase.Stopped);
        }
        private void Resume() { if (operation) return; CloseScopes(); session?.SetPaused(false); }
        private void CloseScopes()
        {
            menu?.Dispose(); menu = null; pause?.Dispose(); pause = null;
            if (hud != null) hud.ShowMenu(false);
        }
        private void OnEnded(TrainingResult result) { LastResult = result; if (session != null) session.Ended -= OnEnded; }
        private void Cleanup()
        {
            initialized = false; StopAllCoroutines();
            audioPresenter?.Unbind();
            // This entry is the standalone host. A borrowed integration calls TrainingSession directly.
            if (world != null) world.enabled = false;
            session?.Abort();
            environment?.Dispose();
            if (session != null) session.Ended -= OnEnded;
            CloseScopes();
            if (hud != null)
            {
                hud.StartRequested -= RequestStart; hud.ResumeRequested -= Resume;
                hud.ResetRequested -= RequestReset; hud.ExitRequested -= RequestExit; hud.UnbindControls();
            }
            controls?.Dispose(); modes?.Dispose(); time?.Dispose();
            if (clock != null) Application.runInBackground = priorBackground;
            operation = false;
        }
        private void OnDisable() { if (initialized || Application.isPlaying) Cleanup(); }
    }
}
