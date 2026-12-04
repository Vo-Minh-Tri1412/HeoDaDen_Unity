using System;
using System.Collections;
using System.IO;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.TitanMission.Integration;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MochiGrove.Shell.Runtime
{
    public sealed class GameShellController : MonoBehaviour
    {
        [SerializeField] private TextAsset strings;
        [SerializeField] private TextAsset credits;
        [SerializeField] private InputActionAsset training;
        [SerializeField] private InputActionAsset mission;
        [SerializeField] private CastMethod place;
        [SerializeField] private CastMethod channel;
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private Font bodyFont;
        [SerializeField] private Texture2D titleTexture, loadingTexture;
        [SerializeField] private string gameplayScene;

        private TitanMissionHost host;
        private string bootScene;
        private ShellView view;
        private ShellBindings inputs;
        private SaveSlotService slots;
        private GameSettingsStore settings;
        private GameSettingsData data;
        private EventSystem menuEvents;
        private Action back;
        private TMP_Text menuHint;
        private InputAction cancelUi, pauseInput, spellbook, nextElement, previousElement;
        private int selectedSlot;
        private string labScene;
        private bool requireCheckpoint;
        private bool busy;
        private bool pauseVisible;
        private bool ownsSingleton;
        private static GameShellController instance;
        internal string StorageRootOverride { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            if (!ReferenceEquals(instance, null)) SceneManager.sceneLoaded -= instance.SceneLoaded;
            instance = null;
            AudioListener.volume = 1;
        }

        private void Awake()
        {
            if (instance && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            ownsSingleton = true;
            bootScene = gameObject.scene.path;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += SceneLoaded;
        }

        private void Start()
        {
            if (!ownsSingleton) return;
            GameStrings.Load(strings);
            string root = StorageRootOverride ?? Path.Combine(Application.persistentDataPath, "MochiGrove");
            settings = new GameSettingsStore(root);
            slots = new SaveSlotService(root);
            inputs = new ShellBindings(training, mission, place, channel);
            cancelUi = inputs.Ui.FindAction("Cancel", true);
            data = settings.Load();
            try { inputs.Load(data); }
            catch (Exception problem)
            {
                Debug.LogWarning("[Shell] Binding overrides could not be read: " + problem.Message, this);
                inputs.ResetBindings();
                inputs.Capture(data);
            }
            settings.Apply(data, mixer);
            if (data.width > 0 || data.displayMode != 0) GameSettingsStore.ApplyDisplay(data);
            OnApplicationFocus(Application.isFocused);
            view = new ShellView(transform, bodyFont, titleTexture, loadingTexture);
            var eventRoot = new GameObject("Title EventSystem");
            eventRoot.transform.SetParent(transform, false);
            menuEvents = eventRoot.AddComponent<EventSystem>();
            inputs.WireUi(eventRoot.AddComponent<InputSystemUIInputModule>());
            Title();
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            bool isLab = scene.path == labScene;
            if (!isLab && (scene.path != gameplayScene || selectedSlot == 0)) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var candidate = root.GetComponentInChildren<TitanMissionHost>(true);
                if (!candidate) continue;
                if (host) throw new InvalidOperationException("The mission scene has more than one host.");
                host = candidate;
            }
            if (!host) return;
            if (isLab)
            {
                if (!busy)
                {
                    pauseVisible = false;
                    back = null;
                    view.Clear();
                }
                host.ConfigureShell(null, false, null, OnHostBack, MissionInputsReady);
                return;
            }
            int slot = selectedSlot;
            host.ConfigureShell(slots.DirectoryFor(slot), requireCheckpoint,
                (stage, hour, deaths) => slots.Record(slot, stage, hour, deaths), OnHostBack, MissionInputsReady);
        }

        private void MissionInputsReady(TitanMissionHost readyHost)
        {
            inputs.ApplyTo(readyHost, data);
            inputs.WireUi(readyHost.ShellUiInput);
            pauseInput = readyHost.LiveGameplayBindings.FindAction("System/Pause", true);
            spellbook = readyHost.LiveMissionBindings.FindAction("Spellbook", true);
            nextElement = readyHost.LiveMissionBindings.FindAction("NextElement", true);
            previousElement = readyHost.LiveMissionBindings.FindAction("PreviousElement", true);
            ApplyMissionGraphics();
        }

        private void Update()
        {
            if (busy || inputs == null) return;
            view.RevealKeyboardSelection();
            if (menuHint)
            {
                string hint = GameStrings.Format("shell.select_hint", Application.version, inputs.Hint("UI/Submit"));
                if (menuHint.text != hint) menuHint.text = hint;
            }
            if (host && host.ShellReady && !host.ShellPaused)
            {
                if (spellbook.WasPerformedThisFrame())
                    host.SetPanel(host.State.Panel == PlayerPanel.Spellbook ? PlayerPanel.None : PlayerPanel.Spellbook);
                if (host.State.Panel == PlayerPanel.None)
                {
                    int step = nextElement.WasPerformedThisFrame() ? 1 : previousElement.WasPerformedThisFrame() ? -1 : 0;
                    if (step != 0) host.ActivateHotbar((host.State.SelectedHotbar - 1 + step + 7) % 7 + 1);
                }
            }
            if (host && host.ShellPaused && !pauseVisible)
            {
                pauseVisible = true;
                Pause();
                return;
            }
            if (back != null && cancelUi.WasPressedThisFrame() &&
                (!host || pauseInput?.WasPressedThisFrame() != true))
                Back();
        }

        private void OnHostBack()
        {
            if (pauseVisible && !busy) Back();
        }

        private void Back()
        {
            if (inputs.Capturing) { inputs.CancelCapture(); return; }
            back?.Invoke();
        }

        private void Title()
        {
            pauseVisible = false;
            back = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            view.Begin(L("title"), 540, 650, titleScreen: true);
            int latest = slots.MostRecent();
            if (latest != 0)
                view.AddButton(GameStrings.Format("shell.continue_slot", Describe(latest)), () => StartSlot(latest, true));
            view.AddButton(L("new"), () => SlotPicker(true));
            view.AddButton(L("load"), () => SlotPicker(false), latest != 0);
            view.AddButton(L("settings"), () => OpenSettings(Title));
            view.AddButton(L("credits"), Credits);
            if (Application.isEditor || Debug.isDebugBuild)
                view.AddButton(L("labs"), Labs, Application.isEditor || SceneUtility.GetBuildIndexByScenePath(FeatureLabScenes.Path(0)) >= 0);
            view.AddButton(L("quit"), () => Confirm(L("quit_confirm"), Application.Quit, Title));
            menuHint = view.Text(GameStrings.Format("shell.select_hint", Application.version, inputs.Hint("UI/Submit")));
            view.FocusFirst();
        }

        private string Describe(int slot)
        {
            var summary = slots.Read(slot);
            if (summary == null) return GameStrings.Format("shell.slot_empty", slot);
            string stage = L("stage_" + (summary.stage ?? "unknown").ToLowerInvariant());
            int minutes = (int)(summary.worldHour * 60);
            return GameStrings.Format("shell.slot_info", slot, stage, minutes / 60, minutes % 60);
        }

        private void SlotPicker(bool create)
        {
            Action previous = host ? Pause : Title;
            back = previous;
            view.Begin(L(create ? "new" : "load"), 870, 545);
            for (int slot = 1; slot <= SaveSlotService.Count; slot++)
            {
                int number = slot;
                var summary = slots.Read(number);
                var row = view.Row();
                view.AddButton(Describe(number), () =>
                {
                    if (create && slots.HasData(number))
                        Confirm(GameStrings.Format("shell.overwrite", number), () =>
                            Protect(() => { slots.Archive(number); StartSlot(number, false); }, () => SlotPicker(create)),
                            () => SlotPicker(create));
                    else if (host)
                        Confirm(L("leave_confirm"), () => StartSlot(number, true), () => SlotPicker(create));
                    else StartSlot(number, !create);
                }, create || summary != null, row);
                if (!host && slots.HasData(number))
                    view.AddButton(L("delete"), () => Confirm(GameStrings.Format("shell.delete_confirm", number), () =>
                        Protect(() => { slots.Archive(number); SlotPicker(create); }, () => SlotPicker(create)),
                        () => SlotPicker(create)), true, row);
                if (summary != null)
                    view.Text(GameStrings.Format("shell.slot_details", new DateTime(summary.savedUtcTicks, DateTimeKind.Utc).ToLocalTime(),
                        summary.deaths), 26, 19);
            }
            view.AddButton(L("back"), previous);
            view.FocusFirst();
        }

        private void StartSlot(int slot, bool requireSave)
        {
            if (busy) return;
            busy = true;
            StartCoroutine(LoadSlot(slot, requireSave, gameplayScene));
        }

        private void Labs()
        {
            back = Title;
            view.Begin(L("labs"), 540, 650, titleScreen: true);
            for (int i = 0; i < FeatureLabScenes.Names.Length; i++)
            {
                string path = FeatureLabScenes.Path(i);
                view.AddButton($"L{i + 1}  {FeatureLabScenes.Names[i]}", () =>
                {
                    if (busy) return;
                    busy = true;
                    StartCoroutine(LoadSlot(0, false, path));
                });
            }
            view.AddButton(L("back"), Title);
            view.FocusFirst();
        }

        private IEnumerator LoadSlot(int slot, bool requireSave, string path)
        {
            back = null;
            if (host) yield return host.CloseForShell();
            UnbindMission();
            selectedSlot = slot;
            labScene = slot == 0 ? path : null;
            requireCheckpoint = requireSave;
            pauseVisible = false;
            menuEvents.gameObject.SetActive(false);
            var group = view.Begin(L("loading"), 950, 275, loading: true);
            var status = view.Text(L("loading_scene"), 45);
            var progress = view.AddSlider(L("loading_tip"), 0, 0, 1, _ => { });
            progress.interactable = false;
            double began = Time.realtimeSinceStartupAsDouble;
            var load = LoadScene(path);
            if (load == null)
            {
                busy = false;
                if (!EventSystem.current || !EventSystem.current.isActiveAndEnabled) menuEvents.gameObject.SetActive(true);
                Error(L("load_failed"), ReturnToTitle);
                yield break;
            }
            while (!load.isDone)
            {
                progress.SetValueWithoutNotify(load.progress / .9f * .5f);
                yield return null;
            }
            progress.SetValueWithoutNotify(.5f);
            status.text = L("loading_world");
            double deadline = Time.realtimeSinceStartupAsDouble + 115;
            while (host && !host.ShellReady && host.ShellLoadingError == null && Time.realtimeSinceStartupAsDouble < deadline)
            {
                progress.SetValueWithoutNotify(.5f + Mathf.Min(host.ShellLoadingProgress, .95f) * .5f);
                yield return null;
            }
            if (!host || !host.ShellReady)
            {
                busy = false;
                if (!EventSystem.current || !EventSystem.current.isActiveAndEnabled) menuEvents.gameObject.SetActive(true);
                Error(host && host.ShellLoadingError != null ? host.ShellLoadingError : L("load_failed"), ReturnToTitle);
                yield break;
            }
            progress.SetValueWithoutNotify(1);
            while (Time.realtimeSinceStartupAsDouble - began < .4) yield return null;
            float fade = data.reducedMotion ? .08f : .3f;
            for (float elapsed = 0; elapsed < fade; elapsed += Time.unscaledDeltaTime)
            {
                group.alpha = 1 - elapsed / fade;
                yield return null;
            }
            view.Clear();
            busy = false;
        }

        private void Pause()
        {
            back = Resume;
            view.Begin(L("paused"), 460, 540);
            if (selectedSlot != 0)
            {
                var summary = slots.Read(selectedSlot);
                view.Text(summary == null ? L("not_saved") : GameStrings.Format("shell.last_saved",
                    new DateTime(summary.savedUtcTicks, DateTimeKind.Utc).ToLocalTime()));
            }
            view.AddButton(L("resume"), Resume);
            if (selectedSlot != 0) view.AddButton(L("save"), () =>
            {
                if (host.SaveFromShell()) Pause();
                else Error(L("save_failed"), Pause);
            });
            view.AddButton(L("load"), () => SlotPicker(false), slots.MostRecent() != 0);
            view.AddButton(L("settings"), () => OpenSettings(Pause));
            view.AddButton(L("title_return"), () => Confirm(L("leave_confirm"), ReturnToTitle, Pause));
            view.AddButton(L("quit"), () => Confirm(L("quit_confirm"), Application.Quit, Pause));
            view.FocusFirst();
        }

        private void Resume()
        {
            back = null;
            view.Clear();
            host.ResumeFromShell();
            pauseVisible = false;
        }

        private void ReturnToTitle()
        {
            if (busy) return;
            busy = true;
            StartCoroutine(LoadTitle());
        }

        private IEnumerator LoadTitle()
        {
            back = null;
            view.Begin(L("loading"), 660, 210, loading: true);
            if (host) yield return host.CloseForShell();
            UnbindMission();
            selectedSlot = 0;
            labScene = null;
            yield return LoadScene(bootScene);
            menuEvents.gameObject.SetActive(true);
            GameStrings.Load(strings);
            busy = false;
            Title();
        }

        private void UnbindMission()
        {
            host = null;
            pauseInput = spellbook = nextElement = previousElement = null;
        }

        private static AsyncOperation LoadScene(string path)
        {
#if UNITY_EDITOR
            if (SceneUtility.GetBuildIndexByScenePath(path) < 0)
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                    new LoadSceneParameters(LoadSceneMode.Single));
#endif
            return SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
        }

        private void Credits()
        {
            back = Title;
            view.Begin(L("credits"), 960, 700, scroll: true);
            view.AddButton(L("back"), Title);
            view.Credit(L("credit_team"));
            if (credits)
                foreach (string paragraph in credits.text.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
                    view.Credit(paragraph.Trim());
            view.FocusFirst();
        }

        private void OpenSettings(Action parent)
        {
            new SettingsView(view, inputs, data, ApplySettings, SetBack, Confirm, parent).Show();
        }

        private void SetBack(Action callback) => back = callback;

        private void ApplySettings(GameSettingsData draft, Action reopen, Action parent)
        {
            if (draft.width == data.width && draft.height == data.height && draft.displayMode == data.displayMode)
            {
                Protect(() => { CommitSettings(draft); parent(); }, reopen);
                return;
            }
            GameSettingsStore.ApplyDisplay(draft);
            StartCoroutine(DisplayConfirmation(draft, reopen, parent));
        }

        private IEnumerator DisplayConfirmation(GameSettingsData draft, Action reopen, Action parent)
        {
            bool? accept = null;
            back = () => accept = false;
            view.Begin(L("display"), 610, 290);
            var countdown = view.Text("");
            view.AddButton(L("revert"), () => accept = false);
            view.AddButton(L("keep"), () => accept = true);
            view.FocusFirst();
            double deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (!accept.HasValue && Time.realtimeSinceStartupAsDouble < deadline)
            {
                countdown.text = GameStrings.Format("shell.display_countdown",
                    Mathf.CeilToInt((float)(deadline - Time.realtimeSinceStartupAsDouble)));
                yield return null;
            }
            if (accept == true)
            {
                Protect(() => { CommitSettings(draft); parent(); }, () => { GameSettingsStore.ApplyDisplay(data); reopen(); });
            }
            else
            {
                GameSettingsStore.ApplyDisplay(data);
                reopen();
            }
        }

        private void CommitSettings(GameSettingsData draft)
        {
            inputs.Capture(draft);
            settings.Save(draft);
            data = draft;
            settings.Apply(data, mixer);
            OnApplicationFocus(Application.isFocused);
            if (host && host.ShellReady)
            {
                inputs.ApplyTo(host, data);
                ApplyMissionGraphics();
            }
        }

        private void ApplyMissionGraphics()
        {
            host.ApplyShellFieldOfView(data.fov);
            foreach (var root in host.gameObject.scene.GetRootGameObjects())
            {
                foreach (var feedback in root.GetComponentsInChildren<CombatFeedbackPresenter>(true))
                {
                    feedback.ScreenShakeScale = data.screenShake;
                    feedback.FloatingDamageNumbers = data.damageNumbers;
                }
                foreach (var volume in root.GetComponentsInChildren<UnityEngine.Rendering.Volume>(true))
                    if (volume.sharedProfile && volume.sharedProfile.Has<UnityEngine.Rendering.Universal.Bloom>() &&
                        volume.profile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var bloom))
                        bloom.active = data.bloom;
            }
        }

        private void Confirm(string message, Action confirm, Action cancel)
        {
            back = cancel;
            view.Begin(L("confirm"), 680, 285);
            view.Text(message, 65);
            view.AddButton(L("cancel"), cancel);
            view.AddButton(L("confirm"), confirm);
            view.FocusFirst();
        }

        private void Error(string message, Action dismiss)
        {
            back = dismiss;
            view.Begin(L("error"), 730, 275);
            view.Text(message, 70);
            view.AddButton(L("back"), dismiss);
            view.FocusFirst();
        }

        private void Protect(Action action, Action retry)
        {
            try { action(); }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("[Shell] " + problem.Message, this);
                Error(L("storage_error"), retry);
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            // The Editor owns Game View audio and reports focus for its windows and tests.
            AudioListener.volume = !Application.isEditor && !focused && data?.muteWhenUnfocused == true ? 0 : 1;
        }

        private void OnDestroy()
        {
            if (!ownsSingleton) return;
            SceneManager.sceneLoaded -= SceneLoaded;
            settings?.Dispose();
            inputs?.Dispose();
            view?.Dispose();
            AudioListener.volume = 1;
            if (instance == this) instance = null;
        }

        private static string L(string key) => GameStrings.Get("shell." + key);

    }
}
