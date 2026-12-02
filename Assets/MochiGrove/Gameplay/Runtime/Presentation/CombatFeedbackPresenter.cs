using System;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Feedback;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Timing;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.Gameplay.Runtime.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class CombatFeedbackPresenter : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] private float screenShakeScale = 1;
        [SerializeField] private bool floatingDamageNumbers = true;
        [SerializeField] private Material effectMaterial;
        [SerializeField] private AnimationClip sandboxHurtClip;
        private readonly DamageNumberPool numbers = new();
        private const int SandboxImpulseChannel = 8;
        private CombatFeedbackBus bus;
        private TimeOverrideService time;
        private TimeOverrideLease hitStop;
        private float hitStopUntil, hitStopFactor;
        private Transform worldViews;
        private Transform socket;
        private AbilityInteraction interaction;
        private CharacterPresentation character;
        private Func<string> currentElementId;
        private Vector3? channelPoint;
        private Camera view;
        private FeedbackEffects effects;
        private bool previousImpulseClock, ownsImpulseClock;
        private bool wasDrawing;

        public float ScreenShakeScale { get => screenShakeScale; set => screenShakeScale = Mathf.Clamp01(value); }
        public bool FloatingDamageNumbers { get => floatingDamageNumbers; set { floatingDamageNumbers = value; if (!value) numbers.Hide(); } }

        public void Bind(CombatFeedbackBus stream, TimeOverrideService timeOwner, Transform castingSocket,
            AbilityInteraction drawing, Func<string> elementId, CharacterPresentation playerCharacter)
        {
            Unsubscribe();
            bus = stream;
            time = timeOwner;
            socket = castingSocket;
            interaction = drawing;
            currentElementId = elementId;
            character = playerCharacter;
            if (character) character.BindHurtOverride(sandboxHurtClip);
            view = GetComponent<Camera>();
            if (!worldViews)
            {
                // Effects and numbers stay in world space while the camera moves.
                worldViews = new GameObject("Sandbox feedback views").transform;
                SceneManager.MoveGameObjectToScene(worldViews.gameObject, gameObject.scene);
            }
            if (effects == null && effectMaterial)
                effects = new FeedbackEffects(view, worldViews, effectMaterial);
            if (isActiveAndEnabled) bus.Received += Receive;
        }

        public void UpdateChannel(Vector3? point) => channelPoint = point;

        public void ShowStrike(Vector3 point, float radius, float progress, bool imminent, Func<Vector3, Vector3> ground)
        {
            if (isActiveAndEnabled) effects?.Strike(point, radius, progress, imminent, ground);
        }

        public void HideStrike() => effects?.EndStrike();

        private void Receive(CombatFeedbackEvent feedback)
        {
            switch (feedback.Kind)
            {
                case FeedbackKind.DamageDealt:
                    if (feedback.IsKill) StopAndShake(feedback, .07f, .04f, .26f, .2f, 12);
                    else if (feedback.ElementId != null) StopAndShake(feedback, .04f, .05f, .18f, .16f, 14);
                    else StopAndShake(feedback, .035f, .05f, .12f, .12f, 18);
                    Number(feedback, false);
                    effects?.Burst(feedback.Point, FeedbackPalette.Element(feedback.ElementId), .35f);
                    break;
                case FeedbackKind.DamageTaken:
                    if (character) character.ReactToHit(feedback.Normal, feedback.Heavy, feedback.IsKill);
                    if (feedback.Heavy) StopAndShake(feedback, .095f, .03f, .85f, .38f, 8);
                    else StopAndShake(feedback, .05f, .05f, .35f, .2f, 14);
                    effects?.Vignette(new Color(.91f, .11f, .2f, feedback.Heavy ? .55f : .35f), feedback.Heavy ? .5f : .32f);
                    break;
                case FeedbackKind.Evaded:
                    StopAndShake(feedback, .18f, .25f, .10f, .14f, 20);
                    Number(feedback, true);
                    effects?.Vignette(new Color(.39f, .91f, .83f, .4f), .2f);
                    break;
                case FeedbackKind.Impact:
                    if (feedback.Collider && feedback.Collider.TryGetComponent<Hurtbox>(out var hurtbox) &&
                        hurtbox.Receiver is Component receiver)
                    {
                        var renderer = receiver.GetComponentInChildren<SkinnedMeshRenderer>();
                        CombatHitFlash.Play(renderer, feedback.ElementId == null
                            ? new Color32(255, 242, 220, 255) : FeedbackPalette.Element(feedback.ElementId));
                    }
                    break;
                case FeedbackKind.CastCommitted:
                    if (feedback.Delivery == FeedbackDelivery.Placed)
                        effects?.Burst(feedback.Point, FeedbackPalette.Element(feedback.ElementId), Mathf.Max(.5f, feedback.Radius));
                    else if (feedback.Delivery is FeedbackDelivery.Drawn or FeedbackDelivery.Aimed)
                    {
                        effects?.Burst(feedback.Point, FeedbackPalette.Element(feedback.ElementId), .36f);
                        Shake(feedback.Normal, feedback.Delivery == FeedbackDelivery.Drawn ? .08f : .12f, .12f, 18);
                    }
                    break;
                case FeedbackKind.ChannelEnded:
                    channelPoint = null;
                    break;
                case FeedbackKind.TitanFootstep:
                    float distance = Vector3.Distance(view.transform.position, feedback.Point);
                    if (distance < 28) Shake(Vector3.down, Mathf.Clamp(6 / Mathf.Max(1, distance * distance), .05f, .22f), .18f, 6);
                    break;
                case FeedbackKind.Pickup:
                case FeedbackKind.Use:
                    if (feedback.Heavy) Shake(Vector3.down, .08f, .12f, 14);
                    break;
            }
        }

        private void Number(CombatFeedbackEvent feedback, bool evaded)
        {
            if (!floatingDamageNumbers) return;
            numbers.Show(worldViews, feedback.Point,
                evaded ? "DODGED" : Mathf.Max(1, Mathf.RoundToInt(feedback.Damage)).ToString(),
                evaded ? new Color32(100, 232, 212, 255) : FeedbackPalette.Element(feedback.ElementId), feedback.IsKill);
        }

        private void StopAndShake(CombatFeedbackEvent feedback, float duration, float factor, float gain, float length, float frequency)
        {
            float now = Time.unscaledTime;
            if (hitStop == null || now >= hitStopUntil || factor <= hitStopFactor)
            {
                hitStop?.Dispose();
                hitStop = time.Acquire(factor);
                hitStopUntil = now + duration;
                hitStopFactor = factor;
            }
            float distance = feedback.ElementId == null ? 0 : Vector3.Distance(view.transform.position, feedback.Point);
            Shake(feedback.Normal, gain * (1 - Mathf.Clamp01(distance / 20)), length, frequency);
        }

        private void Shake(Vector3 direction, float gain, float duration, float frequency)
        {
            if (screenShakeScale <= 0 || gain <= 0) return;
            // Each in-flight impulse retains its shape.
            var curve = new AnimationCurve();
            const int samples = 16;
            for (int i = 0; i <= samples; i++)
            {
                float t = (float)i / samples;
                curve.AddKey(t, Mathf.Sin(t * duration * frequency * 2 * Mathf.PI) * (1 - t));
            }
            var impulse = new CinemachineImpulseDefinition
            {
                ImpulseChannel = SandboxImpulseChannel,
                ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
                ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Custom,
                ImpulseDuration = duration,
                CustomImpulseShape = curve
            };
            impulse.CreateEvent(view.transform.position, (direction.sqrMagnitude > .01f ? direction.normalized : Vector3.down) * (gain * screenShakeScale));
        }

        private void LateUpdate()
        {
            if (!view) return;
            if (hitStop != null && Time.unscaledTime >= hitStopUntil)
            {
                hitStop.Dispose();
                hitStop = null;
            }
            numbers.Step(transform);
            bool drawing = interaction && interaction.IsCapturing;
            if (drawing != wasDrawing)
            {
                wasDrawing = drawing;
                bus.Publish(new CombatFeedbackEvent(drawing ? FeedbackKind.DrawStarted : FeedbackKind.DrawEnded,
                    socket ? socket.position : transform.position));
                if (!drawing && interaction &&
                    interaction.LastFailure is not (AbilityFailure.None or AbilityFailure.Cancelled))
                    bus.Publish(new CombatFeedbackEvent(FeedbackKind.CastRejected));
            }
            effects?.UpdateCasting(drawing, currentElementId?.Invoke(), socket, channelPoint);
            effects?.Step();
        }

        private void OnEnable()
        {
            var manager = CinemachineImpulseManager.Instance;
            previousImpulseClock = manager.IgnoreTimeScale;
            manager.IgnoreTimeScale = true;
            ownsImpulseClock = true;
            if (bus != null) bus.Received += Receive;
        }
        private void OnDisable()
        {
            Unsubscribe();
            if (ownsImpulseClock)
            {
                CinemachineImpulseManager.Instance.IgnoreTimeScale = previousImpulseClock;
                ownsImpulseClock = false;
            }
            numbers.Hide();
            effects?.Hide();
            channelPoint = null;
            if (wasDrawing && bus != null)
                bus.Publish(new CombatFeedbackEvent(FeedbackKind.DrawEnded));
            wasDrawing = false;
        }

        private void Unsubscribe()
        {
            if (bus != null) bus.Received -= Receive;
            hitStop?.Dispose();
            hitStop = null;
        }

        private void OnDestroy()
        {
            effects?.Dispose();
            if (worldViews) Destroy(worldViews.gameObject);
        }
    }
}
