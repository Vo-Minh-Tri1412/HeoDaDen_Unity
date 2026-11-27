using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.View;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MochiGrove.PlayerFoundation.Runtime
{
    // Opt-in through the development Player flag. Uses a disposable slot outside the live save.
    public sealed class FoundationVerification : MonoBehaviour
    {
        [SerializeField] private PlayerFoundationHost host;
        [SerializeField] private HealthReceiver practiceHealth;
        [SerializeField] private ThirdPersonView view;
        [SerializeField] private Behaviour meadowSurface;
        private Keyboard keyboard;
        private Mouse mouse;
        private string output;
        private bool failed;
        private FoundationAudioPresenter audioPresenter;
        private FoundationAudioCapture audioCapture;
        private int[] audioCounts;
        private List<string> audioTimeline;
        private double audioStart;

        private void Start()
        {
            output = PlayerFoundationHost.VerifyDirectory();
            if (output == null) return;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            double timeout = Time.realtimeSinceStartupAsDouble + 125;
            while (!host.StartupFailed && (!host.Ready || !host.Actor.Motor.Grounded) &&
                Time.realtimeSinceStartupAsDouble < timeout)
                yield return null;
            if (!Check(host.Ready && host.Actor.Motor.Grounded, "Foundation spawn")) yield break;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            host.ScopeDevices(keyboard, mouse);

            if (Array.IndexOf(System.Environment.GetCommandLineArgs(), "-foundationReload") >= 0)
            {
                var restored = host.State;
                if (!Check(restored.Equipment.Any(slot => slot.Item.Id == "armor.field-coat"), "restored coat") ||
                    !Check(restored.Equipment.Any(slot => slot.Item.Id == "weapon.training-blade"), "restored blade") ||
                    !Check(restored.Spells.Any(spell => spell.Id == "ice-drawn-focused-v1" && spell.Unlocked), "restored spell") ||
                    !Check(restored.Hotbar[3].Id == "ice-drawn-focused-v1" && restored.Waypoint.HasValue, "restored hotbar and waypoint"))
                    yield break;
                Finish("reload");
                yield break;
            }

            if (!Check(host.Map.Texture && host.Map.Points.Count > 0, "real island map data") ||
                !Check(host.State.Hotbar.Count == 8 && host.State.Inventory.Count >= 6, "live authored HUD")) yield break;

            if (Array.IndexOf(System.Environment.GetCommandLineArgs(), "-foundationAudioProof") >= 0)
            {
                audioPresenter = host.AudioPresenter;
                var listener = view.Camera.GetComponent<AudioListener>();
                if (!Check(audioPresenter && listener, "Foundation SFX binding and listener")) yield break;
                audioCounts = new int[Enum.GetValues(typeof(FoundationAudioCue)).Length];
                audioTimeline = new List<string> { "seconds,cue" };
                audioPresenter.Played += RecordCue;
                audioCapture = listener.gameObject.AddComponent<FoundationAudioCapture>();
                audioStart = AudioSettings.dspTime;
                audioCapture.Begin();
            }

            // Confirm both entry points mutate the same bag, plus cancellation keeps the reservation.
            int hungerCount = Quantity("food.travel-ration");
            if (!Check(host.UseItem("food.travel-ration") == PlayerCommandResult.Ok, "begin consume")) yield break;
            yield return Tap(Key.Escape);
            if (!Check(Quantity("food.travel-ration") == hungerCount && CueCount(FoundationAudioCue.Eat) == 0,
                    "cancel consume keeps quantity and stays silent")) yield break;
            float hunger = host.State.Hunger;
            yield return Tap(Key.Digit2);
            yield return new WaitForSecondsRealtime(1.25f);
            if (!Check(Quantity("food.travel-ration") == hungerCount - 1 && host.State.Hunger > hunger, "hotbar eat")) yield break;
            float thirst = host.State.Thirst;
            int waterCount = Quantity("drink.water-flask");
            yield return Tap(Key.I);
            if (!Check(host.State.Panel == PlayerPanel.Inventory, "inventory key")) yield break;
            yield return Shot("Inventory.png");
            if (!Check(host.UseItem("drink.water-flask") == PlayerCommandResult.Ok, "inventory start drink")) yield break;
            yield return new WaitForSecondsRealtime(1f);
            if (!Check(host.State.Panel == PlayerPanel.None && Quantity("drink.water-flask") == waterCount - 1 &&
                host.State.Thirst > thirst, "inventory consume uses world action")) yield break;

            float originalHealth = host.State.MaxHealth;
            PlayerStats predicted = host.PreviewEquipment("armor.field-coat");
            yield return Tap(Key.C);
            if (!Check(host.State.Panel == PlayerPanel.Equipment && host.EquipmentPreview, "equipment preview RenderTexture"))
                yield break;
            if (!Check(host.Equip("armor.field-coat") == PlayerCommandResult.Ok &&
                    host.State.Stats.MaxHealth == predicted.MaxHealth && host.State.MaxHealth > originalHealth, "equip matches compare"))
                yield break;
            if (audioCapture) yield return new WaitForSecondsRealtime(.75f);
            if (!Check(host.Unequip(EquipmentSlot.Body) == PlayerCommandResult.Ok && host.State.MaxHealth == originalHealth,
                    "cleanly removed modifier")) yield break;
            if (audioCapture) yield return new WaitForSecondsRealtime(.75f);
            if (!Check(host.Equip("armor.field-coat") == PlayerCommandResult.Ok, "re-equip coat")) yield break;
            if (audioCapture) yield return new WaitForSecondsRealtime(.75f);
            if (!Check(host.Equip("weapon.training-blade") == PlayerCommandResult.Ok, "equip preview set")) yield break;

            if (!Check(host.AssignHotbar(4, HotbarKind.Spell, "ice-drawn-focused-v1") == PlayerCommandResult.Locked, "locked spell") ||
                !Check(host.UnlockSpell("ice-drawn-focused-v1") == PlayerCommandResult.Ok &&
                host.AssignHotbar(4, HotbarKind.Spell, "ice-drawn-focused-v1") == PlayerCommandResult.Ok, "unlock and assign"))
                yield break;

            int menuOpens = CueCount(FoundationAudioCue.MenuOpen);
            int confirms = CueCount(FoundationAudioCue.Confirm);
            host.SetPanel(PlayerPanel.Equipment);
            host.UnlockSpell("ice-drawn-focused-v1");
            double frozenAt = host.State.WorldSeconds;
            yield return new WaitForSecondsRealtime(2.7f);
            if (!Check(host.State.WorldSeconds == frozenAt && Time.timeScale == 0, "large menu suspends simulation")) yield break;
            if (!Check(CueCount(FoundationAudioCue.MenuOpen) == menuOpens && CueCount(FoundationAudioCue.Confirm) == confirms,
                    "no repeat cue from duplicate state or refresh")) yield break;
            yield return Shot("Equipment.png");
            if (!(host.EquipmentPreview is RenderTexture preview)) { Fail("equipment preview type"); yield break; }
            Camera previewCamera = Camera.allCameras.FirstOrDefault(camera => camera.targetTexture == preview);
            if (!Check(previewCamera && preview.IsCreated(), "equipment camera targets a live texture")) yield break;
            Vector3 initialPosition = previewCamera.transform.position;
            Quaternion initialRotation = previewCamera.transform.rotation;
            float initialSize = previewCamera.orthographicSize;
            host.RotateEquipmentPreview(75);
            host.SetEquipmentPreviewZoom(1.25f);
            if (!Check(Quaternion.Angle(previewCamera.transform.rotation, initialRotation) > 45 &&
                    previewCamera.orthographicSize < initialSize, "equipment preview rotates and zooms while paused"))
                yield break;
            host.ResetEquipmentPreview();
            if (!Check(Vector3.Distance(previewCamera.transform.position, initialPosition) < .001f &&
                    Quaternion.Angle(previewCamera.transform.rotation, initialRotation) < .1f &&
                    Mathf.Approximately(previewCamera.orthographicSize, initialSize), "equipment preview resets"))
                yield break;
            yield return Tap(Key.K);
            if (!Check(host.State.Panel == PlayerPanel.Spellbook && !host.EquipmentPreview &&
                    (!preview || !preview.IsCreated()), "preview released on tab change")) yield break;
            yield return Shot("Spellbook.png");
            yield return Tap(Key.M);
            if (!Check(host.State.Panel == PlayerPanel.WorldMap, "world map key") ||
                !Check(host.SetWaypoint(host.Map.WorldToUv(host.State.Position)) == PlayerCommandResult.Ok, "world map waypoint"))
                yield break;
            yield return Shot("WorldMap.png");
            yield return Tap(Key.Escape);
            host.ToggleStyleGuideForVerification();
            yield return Shot("UiKit.png");
            host.ToggleStyleGuideForVerification();

            float rest = host.State.Rest;
            double world = host.State.WorldSeconds;
            if (!Check(host.TryRest() == PlayerCommandResult.Ok, "shelter rest")) yield break;
            yield return new WaitForSecondsRealtime(8.5f);
            if (!Check(!host.State.Sleeping && host.State.Rest > rest && host.State.WorldSeconds >= world + 8, "rest advances world"))
                yield break;

            Vector3 outside = practiceHealth.transform.position + new Vector3(-1.4f, 0, -8);
            if (!host.TryGroundForVerification(outside, out var ground)) { Fail("cold ground"); yield break; }
            Place(ground.point + Vector3.up * .06f, Quaternion.identity);
            float warm = host.State.Warmth;
            yield return new WaitForSecondsRealtime(1.6f);
            if (!Check(host.State.ColdExposure > 0 && host.State.Warmth < warm &&
                host.TryRest() == PlayerCommandResult.Unsafe, "cold and unsafe rest")) yield break;

            Vector3 beforeWalk = host.Actor.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            for (int i = 0; i < 7; ++i) yield return MotionFrame("Walk", i);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            if (!Check(Vector3.Distance(beforeWalk, host.Actor.transform.position) > .25f, "native walk")) yield break;
            Place(ground.point + Vector3.up * .06f, Quaternion.identity);
            yield return Tap(Key.Digit4);
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
            yield return new WaitForSecondsRealtime(.32f);
            if (audioCapture)
            {
                yield return Tap(Key.Q);
                if (!Check(CueCount(FoundationAudioCue.IceCast) == 0 && CueCount(FoundationAudioCue.IceImpact) == 0,
                        "invalid stroke emits neither cast nor impact")) yield break;
                if (!Check(host.State.Feedback == "Không thể phóng phép", "invalid stroke shows its own feedback"))
                    yield break;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            timeout = Time.realtimeSinceStartupAsDouble + 4;
            while (!host.Actor.Interaction.IsCapturing && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            if (!Check(host.Actor.Interaction.IsCapturing, "draw capture")) yield break;
            Vector3 point = view.Camera.WorldToViewportPoint(practiceHealth.transform.position);
            var delta = new Vector2((point.x - .5f) * 1080 * view.Camera.aspect, (point.y - .5f) * 1080);
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta }.WithButton(MouseButton.Right));
            yield return null;
            float mana = host.Actor.Mana;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            float lowestMana = mana, actionWeight = 0;
            bool cooldownStarted = false;
            var rig = host.Actor.GetComponentInChildren<CharacterPresentation>();
            double nextMotionFrame = Time.realtimeSinceStartupAsDouble + .09;
            for (int frame = 0; frame < 7;)
            {
                yield return null;
                lowestMana = Mathf.Min(lowestMana, host.Actor.Mana);
                cooldownStarted |= host.Actor.RemainingCooldownTicks("ice-drawn-focused-v1") > 0;
                actionWeight = Mathf.Max(actionWeight, rig.ActionWeight);
                if (Time.realtimeSinceStartupAsDouble < nextMotionFrame) continue;
                CaptureMotion("Cast", frame++);
                nextMotionFrame = Time.realtimeSinceStartupAsDouble + .09;
            }
            InputSystem.QueueStateEvent(mouse, new MouseState());
            if (!Check(lowestMana < mana - 20 && cooldownStarted,
                    $"native draw spends focused spell mana and sets cooldown (spent {mana - lowestMana:F1}, cooldown observed {cooldownStarted})") ||
                !Check(practiceHealth.CurrentHealth < practiceHealth.MaximumHealth && rig.GraphReady && actionWeight > .05f,
                    "native collision, humanoid graph and cast motion")) yield break;
            if (audioCapture && !Check(host.State.Feedback != "Không thể phóng phép", "valid cast clears stale stroke error"))
                yield break;

            yield return Shot("HUD.png");
            string obstruction = Path.Combine(output, "profile.json.tmp");
            timeout = Time.realtimeSinceStartupAsDouble + 8;
            while (host.Saving && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            if (!Check(!host.Saving && !File.Exists(obstruction), "save idle before fault injection")) yield break;
            string profile = Path.Combine(output, "profile.json");
            string previous = File.ReadAllText(profile);
            Directory.CreateDirectory(obstruction);
            try
            {
                yield return Tap(Key.F5);
                timeout = Time.realtimeSinceStartupAsDouble + 8;
                while (!host.SaveFailed && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
                if (!Check(host.SaveFailed && File.ReadAllText(profile) == previous, "failed save keeps primary snapshot"))
                    yield break;
            }
            finally { Directory.Delete(obstruction); }
            yield return Tap(Key.F5);
            timeout = Time.realtimeSinceStartupAsDouble + 8;
            while (host.Saving && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            if (!Check(!host.Saving && !host.SaveFailed && File.ReadAllText(profile) != previous,
                    "F5 retries and saves live state")) yield break;
            bool gaitProof = Array.IndexOf(System.Environment.GetCommandLineArgs(), "-foundationFootstepProof") >= 0;
            if (gaitProof)
            {
                Place(ground.point + Vector3.up * .06f, Quaternion.identity);
                yield return new FoundationGaitVerification(host, keyboard, view, output, Check).Run();
                if (failed) yield break;
            }
            if (audioCapture && !WriteAudioProof(gaitProof ? 3 : 2)) yield break;
            if (Array.IndexOf(System.Environment.GetCommandLineArgs(), "-foundationMeadowProof") >= 0)
            {
                Place(ground.point + Vector3.up * .06f, Quaternion.identity);
                yield return new FoundationMeadowVerification(host.WorldForVerification, meadowSurface, view, output, Check).Run(outside);
                if (failed) yield break;
            }
            Finish("play");
        }

        private int CueCount(FoundationAudioCue cue) => audioCounts == null ? 0 : audioCounts[(int)cue];
        private void RecordCue(FoundationAudioCue cue)
        {
            audioCounts[(int)cue]++;
            audioTimeline.Add((AudioSettings.dspTime - audioStart).ToString("F4", CultureInfo.InvariantCulture) + "," + cue);
        }

        private bool WriteAudioProof(int menuTransitions)
        {
            var cues = (FoundationAudioCue[])Enum.GetValues(typeof(FoundationAudioCue));
            float peak = audioCapture.Write(Path.Combine(output, "Sfx.wav"));
            File.WriteAllLines(Path.Combine(output, "Sfx-timeline.csv"), audioTimeline);
            string levels = $"masterPeak={peak:F6}\n" + string.Join("\n", cues.Select(cue => cue + "=" + CueCount(cue)));
            File.WriteAllText(Path.Combine(output, "Sfx-receipt.txt"), levels);
            return Check(peak > .0001f && cues.All(cue => CueCount(cue) > 0) &&
                CueCount(FoundationAudioCue.IceCast) == 1 && CueCount(FoundationAudioCue.IceImpact) == 1 &&
                CueCount(FoundationAudioCue.Eat) == 1 && CueCount(FoundationAudioCue.Drink) == 1 &&
                CueCount(FoundationAudioCue.MenuOpen) == menuTransitions && CueCount(FoundationAudioCue.MenuClose) == menuTransitions &&
                CueCount(FoundationAudioCue.Confirm) == 3 && CueCount(FoundationAudioCue.Equip) == 4,
                "nine SFX cues and non-silent listener output");
        }

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(.45f);
            ScreenCapture.CaptureScreenshot(Path.Combine(output, name));
            yield return null;
            yield return null;
        }

        private IEnumerator MotionFrame(string prefix, int index)
        {
            yield return new WaitForSecondsRealtime(.09f);
            CaptureMotion(prefix, index);
            yield return null;
        }

        private void CaptureMotion(string prefix, int index) =>
            ScreenCapture.CaptureScreenshot(Path.Combine(output, prefix + "-" + index.ToString("00") + ".png"));

        private int Quantity(string id) => host.State.Inventory.FirstOrDefault(item => item.Id == id).Quantity;

        private void Place(Vector3 position, Quaternion rotation)
        {
            var actor = host.Actor;
            actor.Motor.Controller.enabled = false;
            actor.transform.SetPositionAndRotation(position, rotation);
            actor.Motor.ResetVelocity();
            actor.Motor.Controller.enabled = true;
            Physics.SyncTransforms();
            view.BindTarget(actor.CameraAnchor, true);
        }

        private bool Check(bool condition, string message)
        { if (!condition) Fail(message); return condition && !failed; }

        private void Fail(string message)
        {
            failed = true;
            Debug.LogError("[Foundation Verify] " + message);
            File.WriteAllText(Path.Combine(output, "failed.txt"), message);
            Application.Quit(1);
        }

        private void Finish(string stage)
        {
            File.WriteAllText(Path.Combine(output, stage + "-pass.txt"),
                "stage=" + stage + " worldSeconds=" + host.State.WorldSeconds + " itemCount=" + host.State.Inventory.Count);
            Application.Quit(0);
        }

        private void OnDestroy()
        {
            if (audioPresenter) audioPresenter.Played -= RecordCue;
            if (audioCapture) Destroy(audioCapture);
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        }
    }
}
