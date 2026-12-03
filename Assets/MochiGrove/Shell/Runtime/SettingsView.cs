using System;
using MochiGrove.Gameplay.Runtime.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MochiGrove.Shell.Runtime
{
    internal sealed class SettingsView
    {
        private static readonly string[] Tabs = { "graphics", "audio", "controls", "accessibility" };
        private readonly ShellView view;
        private readonly ShellBindings bindings;
        private readonly GameSettingsData original;
        private readonly GameSettingsData draft;
        private readonly Action<GameSettingsData, Action, Action> apply;
        private readonly Action<Action> back;
        private readonly Action<string, Action, Action> confirm;
        private readonly Action parent;
        private int tab;
        private int controlsPage;
        private bool gamepad;
        private Action pendingSwap;

        internal SettingsView(ShellView view, ShellBindings bindings, GameSettingsData original,
            Action<GameSettingsData, Action, Action> apply, Action<Action> back,
            Action<string, Action, Action> confirm, Action parent)
        {
            this.view = view;
            this.bindings = bindings;
            this.original = original;
            this.apply = apply;
            this.back = back;
            this.confirm = confirm;
            this.parent = parent;
            draft = JsonUtility.FromJson<GameSettingsData>(JsonUtility.ToJson(original));
        }

        internal void Show()
        {
            back(Cancel);
            view.Begin(L("settings"), 1120, 760, scroll: true);
            var tabs = view.Row();
            for (int i = 0; i < Tabs.Length; i++)
            {
                int next = i;
                view.AddButton(L(Tabs[i]), () => { tab = next; Show(); }, i != tab, tabs);
            }
            var footer = view.Row();
            view.AddButton(L("apply"), () => apply(draft, Show, parent), true, footer);
            view.AddButton(L("cancel"), Cancel, true, footer);
            view.AddButton(L("defaults"), ResetTab, true, footer);
            switch (tab)
            {
                case 0: Graphics(); break;
                case 1: Audio(); break;
                case 2: Controls(); break;
                case 3: Accessibility(); break;
            }
            view.FocusFirst();
        }

        private void Graphics()
        {
            Choice("quality", draft.quality, new[] { "low", "medium", "high" }, v =>
            {
                draft.quality = v;
                draft.shadowDistance = v switch { 0 => 45, 1 => 80, _ => 110 };
                Show();
            });
            Choice("display", draft.displayMode, new[] { "borderless", "exclusive", "windowed" }, v => { draft.displayMode = v; Show(); });
            var resolutions = Screen.resolutions;
            string resolution = draft.width == 0 ? L("native") : $"{draft.width} × {draft.height}";
            view.AddButton(GameStrings.Format("shell.setting_value", L("resolution"), resolution), () =>
            {
                int current = Array.FindLastIndex(resolutions, r => r.width == draft.width && r.height == draft.height);
                if (current + 1 >= resolutions.Length) draft.width = draft.height = 0;
                else
                {
                    var next = resolutions[current + 1];
                    draft.width = next.width;
                    draft.height = next.height;
                }
                Show();
            }, resolutions.Length > 0);
            Toggle("vsync", draft.vsync, v => draft.vsync = v);
            Choice("frame_limit", draft.frameLimit switch { 30 => 0, 60 => 1, 120 => 2, _ => 3 },
                new[] { "fps30", "fps60", "fps120", "unlimited" }, v => { draft.frameLimit = new[] { 30, 60, 120, -1 }[v]; Show(); });
            Scalar("shadows", draft.shadowDistance, 30, 140, 1, v => draft.shadowDistance = v, "{0:0} m");
            Scalar("fov", draft.fov, 60, 95, 1, v => draft.fov = v, "{0:0}°");
            Toggle("bloom", draft.bloom, v => draft.bloom = v);
        }

        private void Audio()
        {
            Scalar("master", draft.master, 0, 1, .05f, v => draft.master = v, "{0:P0}");
            Scalar("music", draft.music, 0, 1, .05f, v => draft.music = v, "{0:P0}");
            Scalar("sfx", draft.sfx, 0, 1, .05f, v => draft.sfx = v, "{0:P0}");
            Scalar("ambience", draft.ambience, 0, 1, .05f, v => draft.ambience = v, "{0:P0}");
            Scalar("ui", draft.ui, 0, 1, .05f, v => draft.ui = v, "{0:P0}");
            Toggle("mute_unfocused", draft.muteWhenUnfocused, v => draft.muteWhenUnfocused = v);
        }

        private void Controls()
        {
            var row = view.Row();
            view.AddButton(L("control_options"), () => { controlsPage = 0; Show(); }, controlsPage != 0, row);
            view.AddButton(L("keyboard"), () => { controlsPage = 1; gamepad = false; Show(); }, controlsPage != 1 || gamepad, row);
            view.AddButton(L("gamepad"), () => { controlsPage = 1; gamepad = true; Show(); }, controlsPage != 1 || !gamepad, row);
            if (controlsPage == 0)
            {
                Scalar("mouse_sensitivity", draft.mouseSensitivity, .25f, 3, .05f, v => draft.mouseSensitivity = v, "{0:0.00}×");
                Scalar("pad_sensitivity", draft.gamepadSensitivity, .25f, 3, .05f, v => draft.gamepadSensitivity = v, "{0:0.00}×");
                Toggle("invert_mouse", draft.invertMouse, v => draft.invertMouse = v);
                Toggle("invert_pad", draft.invertGamepad, v => draft.invertGamepad = v);
                Toggle("rumble", draft.rumble, v => draft.rumble = v);
                HoldToggle("sprint_behavior", draft.toggleSprint, v => draft.toggleSprint = v);
                HoldToggle("aim_behavior", draft.toggleAim, v => draft.toggleAim = v);
                HoldToggle("wheel_behavior", draft.toggleWheel, v => draft.toggleWheel = v);
                Choice("prompts", draft.promptStyle, new[] { "auto", "keyboard", "xbox", "playstation" },
                    v => { draft.promptStyle = v; Show(); });
                return;
            }
            string group = null;
            foreach (var action in bindings.EditableActions())
            {
                string next = action.actionMap == bindings.Ui ? "panel_group" : action.name switch
                {
                    "Move" or "Look" or "Jump" or "Dodge" or "Sprint" => "move_group",
                    "Map" or "Inventory" or "Spellbook" or "Pause" or "Save" or "ActingPalette" => "panel_group",
                    "Interact" or "Mount" or "Backpack" or "AutoRide" or "Rest" or "PlaceEgg" => "interaction_group",
                    _ => "combat_group"
                };
                if (next != group) { view.Text(L(next), 33, 22); group = next; }
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (!ShellBindings.Eligible(binding) || (binding.groups == "Gamepad") != gamepad) continue;
                    if (action.expectedControlType == "Vector2" && !binding.isPartOfComposite) continue;
                    int index = i;
                    string hint = action.GetBindingDisplayString(index);
                    string label = L("binding_" + action.name.ToLowerInvariant());
                    view.AddButton(GameStrings.Format("shell.setting_value", label, hint), () => Rebind(action, index));
                }
            }
        }

        private void Rebind(InputAction action, int index)
        {
            pendingSwap = null;
            back(bindings.CancelCapture);
            view.Begin(L("rebind"), 760, 265);
            view.Text(L("press_binding"), 60);
            view.AddButton(L("cancel"), bindings.CancelCapture);
            view.FocusFirst();
            bindings.CaptureBinding(action, index, (other, _, path, swap) => pendingSwap = () =>
                confirm(GameStrings.Format("shell.binding_conflict", L("binding_" + other.name.ToLowerInvariant()),
                    InputControlPath.ToHumanReadableString(path)), () => { swap(); Show(); }, Show),
                () =>
                {
                    Action next = pendingSwap;
                    pendingSwap = null;
                    if (next != null) next();
                    else Show();
                });
        }

        private void Accessibility()
        {
            Choice("text_scale", draft.textScale < 1 ? 0 : draft.textScale < 1.15f ? 1 : draft.textScale < 1.3f ? 2 : 3,
                new[] { "text90", "text100", "text115", "text130" }, v =>
                { draft.textScale = new[] { .9f, 1, 1.15f, 1.3f }[v]; Show(); });
            Toggle("subtitles", draft.subtitles, v => draft.subtitles = v);
            Toggle("reduced_motion", draft.reducedMotion, v => draft.reducedMotion = v);
            Scalar("shake", draft.screenShake, 0, 1, .5f, v => draft.screenShake = v, "{0:P0}");
            Toggle("damage_numbers", draft.damageNumbers, v => draft.damageNumbers = v);
            Toggle("needs", draft.alwaysShowNeeds, v => draft.alwaysShowNeeds = v);
            Choice("caption_size", draft.captionSize, new[] { "small", "medium", "large" }, v => { draft.captionSize = v; Show(); });
            Scalar("caption_bg", draft.captionBackground, 0, .9f, .05f, v => draft.captionBackground = v, "{0:P0}");
        }

        private void Scalar(string key, float value, float minimum, float maximum, float step, Action<float> assign, string format)
        {
            var slider = view.AddSlider(FormatValue(value), value, minimum, maximum, v => assign(Mathf.Round(v / step) * step));
            var label = slider.transform.parent.GetChild(0).GetComponent<TMPro.TMP_Text>();
            slider.onValueChanged.AddListener(v => label.text = FormatValue(Mathf.Round(v / step) * step));
            string FormatValue(float v) => GameStrings.Format("shell.setting_value", L(key), string.Format(format, v));
        }

        private void Toggle(string key, bool value, Action<bool> assign) =>
            Choice(key, value ? 1 : 0, new[] { "off", "on" }, v => { assign(v == 1); Show(); });

        private void HoldToggle(string key, bool value, Action<bool> assign) =>
            Choice(key, value ? 1 : 0, new[] { "hold", "toggle" }, v => { assign(v == 1); Show(); });

        private void Choice(string key, int value, string[] options, Action<int> assign)
        {
            value = Mathf.Clamp(value, 0, options.Length - 1);
            view.AddButton(GameStrings.Format("shell.setting_value", L(key), L(options[value])),
                () => assign((value + 1) % options.Length));
        }

        private void ResetTab()
        {
            var d = new GameSettingsData();
            switch (tab)
            {
                case 0:
                    draft.quality = d.quality; draft.displayMode = d.displayMode; draft.width = d.width; draft.height = d.height;
                    draft.vsync = d.vsync; draft.frameLimit = d.frameLimit; draft.shadowDistance = d.shadowDistance;
                    draft.fov = d.fov; draft.bloom = d.bloom;
                    break;
                case 1:
                    draft.master = d.master; draft.music = d.music; draft.sfx = d.sfx; draft.ambience = d.ambience;
                    draft.ui = d.ui; draft.muteWhenUnfocused = d.muteWhenUnfocused;
                    break;
                case 2:
                    draft.mouseSensitivity = d.mouseSensitivity; draft.gamepadSensitivity = d.gamepadSensitivity;
                    draft.invertMouse = d.invertMouse; draft.invertGamepad = d.invertGamepad;
                    draft.promptStyle = d.promptStyle; draft.rumble = d.rumble;
                    draft.toggleSprint = d.toggleSprint; draft.toggleAim = d.toggleAim; draft.toggleWheel = d.toggleWheel;
                    bindings.ResetBindings();
                    break;
                case 3:
                    draft.textScale = d.textScale; draft.subtitles = d.subtitles; draft.reducedMotion = d.reducedMotion;
                    draft.screenShake = d.screenShake; draft.damageNumbers = d.damageNumbers;
                    draft.captionSize = d.captionSize; draft.captionBackground = d.captionBackground;
                    draft.alwaysShowNeeds = d.alwaysShowNeeds;
                    break;
            }
            Show();
        }

        private void Cancel()
        {
            bindings.Load(original);
            parent();
        }

        private static string L(string key) => GameStrings.Get("shell." + key);
    }
}
