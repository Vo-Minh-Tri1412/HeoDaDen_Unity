using System;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.Gameplay.Runtime.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MochiGrove.PlayerUI.Tutorial
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PlayerUiTutorialView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup black;
        [SerializeField] private CanvasGroup gradient;
        [SerializeField] private CanvasGroup prompt;
        [SerializeField] private CanvasGroup glow;
        [SerializeField] private TMP_Text instruction;
        [SerializeField] private TMP_Text bindingLabel;
        [SerializeField] private Image bindingIcon;
        [SerializeField] private TutorialControlGlyph[] glyphs = Array.Empty<TutorialControlGlyph>();
        [SerializeField] private TutorialDashedGuide dashedGuide;
        [SerializeField] private CanvasGroup title;
        [SerializeField] private TMP_Text titleText;
        // TODO(author): set highlight fade and icon art in the existing PlayerUI style.
        [SerializeField, Min(0)] private float highlightFadeSeconds;

        private Func<string, (InputAction Action, int Index, string Label, string DeviceStyle)> bindingFor;
        private Action<float> desaturation;
        private TutorialBeatRunner beats;
        private OpeningSequenceRunner opening;
        private string actionId;
        private string instructionKey;
        private string titleKey;
        private StringTable strings;
        private bool dirty = true;
        private float appliedDesaturation;

        /// <summary>Supply the host's active action and binding index, including its device and rebind settings.</summary>
        public void Bind(TutorialBeatRunner beatRunner, OpeningSequenceRunner openingRunner,
            Func<string, (InputAction Action, int Index, string Label, string DeviceStyle)> resolveBinding,
            Action<float> setDesaturation)
        {
            if (black == null || gradient == null || prompt == null || glow == null || instruction == null ||
                bindingLabel == null || bindingIcon == null || dashedGuide == null || title == null || titleText == null)
                throw new InvalidOperationException("Assign the authored tutorial overlay references before binding it.");
            if (beatRunner == null)
                throw new ArgumentNullException(nameof(beatRunner));
            if (resolveBinding == null)
                throw new ArgumentNullException(nameof(resolveBinding));
            if (setDesaturation == null)
                throw new ArgumentNullException(nameof(setDesaturation));

            Clear();
            GetComponent<CanvasGroup>().blocksRaycasts = false;
            beats = beatRunner;
            opening = openingRunner;
            bindingFor = resolveBinding;
            desaturation = setDesaturation;
        }

        /// <summary>Call after a device, prompt style, or effective binding changes.</summary>
        public void InvalidateBindings() => dirty = true;

        public void Render(float unscaledSeconds, bool reduceMotion = false)
        {
            if (beats == null || !isActiveAndEnabled)
                return;

            var activePrompt = beats.Prompt;
            var trace = beats.TraceGuide;
            string key = trace != null && !string.IsNullOrWhiteSpace(trace.TextKey) ? trace.TextKey : activePrompt.TextKey;
            bool stringsChanged = strings != GameStrings.Current;
            if (dirty || stringsChanged || key != instructionKey || activePrompt.ActionId != actionId)
            {
                if (activePrompt.ActionId != actionId)
                    glow.alpha = 0;
                actionId = activePrompt.ActionId;
                instructionKey = key;
                instruction.text = Localize(instructionKey);
                PresentBinding();
                dirty = false;
            }

            dashedGuide.Show(trace);
            bool showPrompt = instruction.text.Length > 0 || bindingLabel.text.Length > 0 || bindingIcon.enabled;
            prompt.alpha = showPrompt ? 1 : 0;
            glow.alpha = !showPrompt || reduceMotion || highlightFadeSeconds <= 0 ? prompt.alpha :
                Mathf.MoveTowards(glow.alpha, 1, Mathf.Max(0, unscaledSeconds) / highlightFadeSeconds);

            string nextTitle = opening?.TitleTextKey;
            if (stringsChanged || nextTitle != titleKey)
            {
                titleKey = nextTitle;
                titleText.text = Localize(titleKey);
            }
            strings = GameStrings.Current;

            black.alpha = opening?.BlackOpacity ?? 0;
            gradient.alpha = opening?.GradientOpacity ?? 0;
            title.alpha = opening?.TitleOpacity ?? 0;
            SetDesaturation(beats.IsSlowing ? 1 : 0);
        }

        private void PresentBinding()
        {
            bindingIcon.sprite = null;
            bindingLabel.text = string.Empty;
            if (!string.IsNullOrEmpty(actionId))
            {
                var selected = bindingFor(actionId);
                bindingLabel.text = selected.Label ?? string.Empty;
                if (selected.Action != null && selected.Index >= 0 && selected.Index < selected.Action.bindings.Count)
                {
                    string path = selected.Action.bindings[selected.Index].effectivePath;
                    if (!string.IsNullOrEmpty(path))
                    {
                        bindingLabel.text = selected.Label ?? selected.Action.GetBindingDisplayString(selected.Index,
                            InputBinding.DisplayStringOptions.DontIncludeInteractions);
                        foreach (var glyph in glyphs)
                        {
                            if (glyph.Sprite == null || !glyph.Matches(path, selected.DeviceStyle))
                                continue;
                            bindingIcon.sprite = glyph.Sprite;
                            if (!glyph.IsGeneric)
                                break;
                        }
                    }
                }
            }
            bindingIcon.enabled = bindingIcon.sprite != null;
        }

        private static string Localize(string key) =>
            GameStrings.Current.TryGet(key, out string text) ? text : string.Empty;

        private void SetDesaturation(float strength)
        {
            if (appliedDesaturation == strength)
                return;
            desaturation(strength);
            appliedDesaturation = strength;
        }

        private void OnDisable() => Clear();

        private void Clear()
        {
            if (black != null) black.alpha = 0;
            if (gradient != null) gradient.alpha = 0;
            if (prompt != null) prompt.alpha = 0;
            if (glow != null) glow.alpha = 0;
            if (title != null) title.alpha = 0;
            if (dashedGuide != null) dashedGuide.Show(null);
            SetDesaturation(0);
            dirty = true;
        }
    }
}
