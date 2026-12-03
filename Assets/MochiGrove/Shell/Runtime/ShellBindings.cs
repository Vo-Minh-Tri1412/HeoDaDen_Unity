using System;
using System.Collections.Generic;
using MochiGrove.PlayerFoundation.Runtime;
using MochiGrove.PlayerUI;
using MochiGrove.TitanMission.Integration;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace MochiGrove.Shell.Runtime
{
    public sealed class ShellBindings : IDisposable
    {
        private readonly InputActionAsset training;
        private readonly InputActionAsset mission;
        private readonly InputAction place;
        private readonly InputAction channel;
        private readonly List<InputActionReference> uiReferences = new();
        private InputActionRebindingExtensions.RebindingOperation operation;
        private bool gamepad;
        private bool playStation;
        private bool disposed;

        public static ShellBindings Active { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Active?.Dispose();
            PlayerUiInputHints.Bind(null);
        }

        public InputActionMap Ui => training.FindActionMap("UI", true);
        public InputActionAsset UiAsset => training;
        public bool Capturing => operation != null;

        internal ShellBindings(InputActionAsset gameplay, InputActionAsset expedition, CastMethod placed, CastMethod channelled)
        {
            training = UnityEngine.Object.Instantiate(gameplay);
            mission = UnityEngine.Object.Instantiate(expedition);
            place = placed.Trigger.Clone();
            channel = channelled.Trigger.Clone();
            Active = this;
            PlayerUiInputHints.Bind(Hint);
            InputSystem.onActionChange += TrackInput;
        }

        private void TrackInput(object value, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || value is not InputAction action) return;
            if (action.activeControl?.device is Gamepad pad)
            {
                gamepad = true;
                playStation = pad is UnityEngine.InputSystem.DualShock.DualShockGamepad;
            }
            else if (action.activeControl?.device is Keyboard or Mouse) gamepad = false;
        }

        public string Hint(string actionName)
        {
            var action = training.FindAction(actionName) ?? mission.FindAction(actionName) ??
                (actionName == place.name ? place : actionName == channel.name ? channel : null);
            if (action == null) return string.Empty;
            int style = GameSettingsStore.Current.promptStyle;
            bool pad = style == 0 ? gamepad : style >= 2;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (binding.isComposite || !Eligible(binding) || (binding.groups == "Gamepad") != pad) continue;
                string hint = action.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions);
                if (pad && (style == 3 || style == 0 && playStation))
                    hint = SonyName(binding.effectivePath, hint);
                if (binding.isPartOfComposite && Context(action, i) == "shift")
                    hint = (style == 3 || style == 0 && playStation ? "R1 + " : "RB + ") + hint;
                return hint;
            }
            return action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);
        }

        private static string SonyName(string path, string fallback) => path.Substring(path.LastIndexOf('/') + 1) switch
        {
            "buttonSouth" => "Cross", "buttonEast" => "Circle", "buttonWest" => "Square", "buttonNorth" => "Triangle",
            "leftTrigger" => "L2", "rightTrigger" => "R2", "leftShoulder" => "L1", "rightShoulder" => "R1",
            "select" or "touchpadButton" => "Touchpad", "start" => "Options", _ => fallback
        };

        internal IEnumerable<InputAction> EditableActions()
        {
            foreach (var action in training.FindActionMap("Gameplay", true).actions) yield return action;
            yield return training.FindAction("System/Pause", true);
            foreach (var action in Ui.actions)
                if (action.name is "CancelInventoryDrag" or "Secondary" or "RotateItem" or "Split" or "Unequip" or
                    "PreviousTab" or "NextTab" or "RotateAvatar" or "MapWaypoint" or "MapFilters" or "CenterMap")
                    yield return action;
            foreach (var action in mission.FindActionMap("The Blue", true).actions)
                if (action.name is not ("Scout" or "Rise" or "Descend" or "DropSupplies")) yield return action;
            yield return place;
            yield return channel;
        }

        internal static bool Eligible(InputBinding binding) =>
            !binding.isComposite && !string.IsNullOrEmpty(binding.groups) &&
            !string.Equals(binding.name, "Modifier", StringComparison.OrdinalIgnoreCase);

        internal void Load(GameSettingsData data)
        {
            training.LoadBindingOverridesFromJson(data.trainingOverrides ?? "");
            mission.LoadBindingOverridesFromJson(data.missionOverrides ?? "");
            place.LoadBindingOverridesFromJson(data.placeOverrides ?? "");
            channel.LoadBindingOverridesFromJson(data.channelOverrides ?? "");
        }

        internal void Capture(GameSettingsData data)
        {
            data.trainingOverrides = training.SaveBindingOverridesAsJson();
            data.missionOverrides = mission.SaveBindingOverridesAsJson();
            data.placeOverrides = place.SaveBindingOverridesAsJson();
            data.channelOverrides = channel.SaveBindingOverridesAsJson();
        }

        internal void ResetBindings()
        {
            training.RemoveAllBindingOverrides();
            mission.RemoveAllBindingOverrides();
            place.RemoveAllBindingOverrides();
            channel.RemoveAllBindingOverrides();
        }

        internal void ApplyTo(TitanMissionHost host, GameSettingsData data)
        {
            var gameplay = host.LiveGameplayBindings;
            var expedition = host.LiveMissionBindings;
            gameplay.LoadBindingOverridesFromJson(data.trainingOverrides ?? "");
            expedition.LoadBindingOverridesFromJson(data.missionOverrides ?? "");
            var livePlace = host.LiveCastBinding("place");
            var liveChannel = host.LiveCastBinding("channel");
            livePlace?.LoadBindingOverridesFromJson(data.placeOverrides ?? "");
            liveChannel?.LoadBindingOverridesFromJson(data.channelOverrides ?? "");
            Mirror(gameplay.FindAction("Gameplay/Jump"), expedition.FindAction("Rise"));
            Mirror(gameplay.FindAction("Gameplay/Dodge"), expedition.FindAction("Descend"));
            Mirror(expedition.FindAction("PlaceEgg"), expedition.FindAction("DropSupplies"));
            Mirror(livePlace, expedition.FindAction("Scout"));
            var look = gameplay.FindAction("Gameplay/Look", true);
            for (int i = 0; i < look.bindings.Count; i++)
            {
                var binding = look.bindings[i];
                bool pad = binding.groups == "Gamepad";
                float scale = pad ? data.gamepadSensitivity : data.mouseSensitivity;
                bool invert = pad ? data.invertGamepad : data.invertMouse;
                string processors = FormattableString.Invariant($"scaleVector2(x={scale},y={(invert ? -scale : scale)})");
                if (pad) processors = "mochiStickLook," + processors;
                look.ApplyBindingOverride(i, new InputBinding { overridePath = binding.overridePath, overrideProcessors = processors });
            }
            SetToggle(gameplay.FindAction("Gameplay/Sprint"), data.toggleSprint, true);
            SetToggle(gameplay.FindAction("Gameplay/Aim"), data.toggleAim);
            SetToggle(expedition.FindAction("QuickWheel"), data.toggleWheel);
        }

        private static void SetToggle(InputAction action, bool toggle, bool padToggle = false)
        {
            for (int i = 0; i < action.bindings.Count - 1; i++)
            {
                var binding = action.bindings[i];
                if (!binding.isComposite || !binding.path.StartsWith("MochiHoldToggle", StringComparison.Ordinal)) continue;
                bool next = toggle || padToggle && action.bindings[i + 1].groups == "Gamepad";
                action.ApplyBindingOverride(i, next ? "MochiHoldToggle(toggle=true)" : "MochiHoldToggle(toggle=false)");
            }
        }

        private static void Mirror(InputAction source, InputAction destination)
        {
            if (source == null || destination == null) return;
            foreach (var binding in source.bindings)
            {
                if (binding.overridePath == null || binding.isComposite) continue;
                for (int i = 0; i < destination.bindings.Count; i++)
                    if (destination.bindings[i].path == binding.path)
                        destination.ApplyBindingOverride(i, binding.overridePath);
            }
        }

        internal void WireUi(InputSystemUIInputModule module)
        {
            module.actionsAsset = training;
            module.point = Reference("Point");
            module.leftClick = Reference("Click");
            module.rightClick = Reference("RightClick");
            module.scrollWheel = Reference("ScrollWheel");
            module.move = Reference("Navigate");
            module.submit = Reference("Submit");
            module.cancel = Reference("Cancel");
        }

        private InputActionReference Reference(string name)
        {
            var action = Ui.FindAction(name, true);
            foreach (var existing in uiReferences) if (existing.action == action) return existing;
            var reference = InputActionReference.Create(action);
            uiReferences.Add(reference);
            return reference;
        }

        internal void CaptureBinding(InputAction action, int index, Action<InputAction, int, string, Action> conflict, Action finished)
        {
            CancelCapture();
            if (action.enabled) throw new InvalidOperationException("Rebinding requires an inactive draft action.");
            var binding = action.bindings[index];
            string old = binding.effectivePath;
            var capture = action.PerformInteractiveRebinding(index)
                .WithControlsHavingToMatchPath(binding.groups == "Gamepad" ? "<Gamepad>" : "<Keyboard>")
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Gamepad>/rightShoulder")
                .WithControlsExcluding("<Gamepad>/leftShoulder")
                .WithTimeout(10);
            if (action.name == "ActingPalette") capture.WithControlsExcluding("<Keyboard>/tab");
            operation = capture.OnApplyBinding((_, path) =>
                {
                    foreach (var other in EditableActions())
                    {
                        if ((action.actionMap == Ui) != (other.actionMap == Ui)) continue;
                        for (int i = 0; i < other.bindings.Count; i++)
                        {
                            if (other == action && i == index || !Eligible(other.bindings[i]) ||
                                !string.Equals(other.bindings[i].effectivePath, path, StringComparison.OrdinalIgnoreCase) ||
                                Context(action, index) != Context(other, i)) continue;
                            int otherIndex = i;
                            conflict(other, i, path, () =>
                            {
                                if (other.name == "ActingPalette" &&
                                    string.Equals(old, "<Keyboard>/tab", StringComparison.OrdinalIgnoreCase))
                                    other.RemoveBindingOverride(otherIndex);
                                else other.ApplyBindingOverride(otherIndex, old);
                                action.ApplyBindingOverride(index, path);
                            });
                            return;
                        }
                    }
                    action.ApplyBindingOverride(index, path);
                })
                .OnCancel(_ => Finish(finished))
                .OnComplete(_ => Finish(finished));
            if (binding.groups == "KeyboardMouse")
                operation.WithControlsHavingToMatchPath("<Mouse>");
            if (action.expectedControlType == "Vector2" && !binding.isPartOfComposite)
                operation.WithExpectedControlType("Vector2");
            else operation.WithExpectedControlType("Button");
            operation.Start();
        }

        private static string Context(InputAction action, int index)
        {
            var binding = action.bindings[index];
            if (!binding.isPartOfComposite) return "";
            while (index > 0 && !action.bindings[index].isComposite) index--;
            return action.bindings[index].path.Contains("shifted=true") ? "shift" : "";
        }

        private void Finish(Action finished)
        {
            var previous = operation;
            operation = null;
            previous?.Dispose();
            finished();
        }

        internal void CancelCapture() => operation?.Cancel();

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            CancelCapture();
            InputSystem.onActionChange -= TrackInput;
            if (Active == this)
            {
                Active = null;
                PlayerUiInputHints.Bind(null);
            }
            place.Dispose();
            channel.Dispose();
            foreach (var reference in uiReferences) UnityEngine.Object.Destroy(reference);
            UnityEngine.Object.Destroy(training);
            UnityEngine.Object.Destroy(mission);
        }
    }
}
