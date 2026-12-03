using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Tutorial
{
    [Serializable]
    public sealed class OpeningStepDefinition
    {
        [SerializeField] private OpeningStepKind kind;
        [SerializeField, Min(0)] private float seconds;
        [SerializeField, Min(0)] private float pulsePeriodSeconds;
        [SerializeField, Range(0, 1)] private float pulseDepth;
        [SerializeField, Range(0, 1)] private float gradientOpacity;
        [SerializeField, Min(0)] private float titleFadeSeconds;
        [SerializeField] private string dialogueHookId;
        [SerializeField] private string dialogueId;
        [SerializeField] private string cameraId;
        [SerializeField] private string titleTextKey;
        [SerializeField] private TutorialBeatDefinition beat;

        public OpeningStepKind Kind => kind;
        public float Seconds => seconds;
        public float PulsePeriodSeconds => pulsePeriodSeconds;
        public float PulseDepth => pulseDepth;
        public float GradientOpacity => gradientOpacity;
        public float TitleFadeSeconds => titleFadeSeconds;
        public string DialogueHookId => dialogueHookId;
        public string DialogueId => dialogueId;
        public string CameraId => cameraId;
        public string TitleTextKey => titleTextKey;
        public TutorialBeatDefinition Beat => beat;
        public bool IsCue => kind == OpeningStepKind.Dialogue || kind == OpeningStepKind.Camera;

        internal void Validate()
        {
            if (!Enum.IsDefined(typeof(OpeningStepKind), kind) ||
                (kind != OpeningStepKind.GuidedBeat && (!float.IsFinite(seconds) || seconds <= 0)))
                throw new ArgumentException("Opening steps need a valid kind and positive duration or cue deadline.");

            switch (kind)
            {
                case OpeningStepKind.BlackPulse:
                    if (!float.IsFinite(pulsePeriodSeconds) || pulsePeriodSeconds <= 0 ||
                        !float.IsFinite(pulseDepth) || pulseDepth <= 0 || pulseDepth > 1 ||
                        !float.IsFinite(gradientOpacity) || gradientOpacity <= 0 || gradientOpacity > 1)
                        throw new ArgumentException("The opening pulse needs a positive period, depth and opacity.");
                    break;
                case OpeningStepKind.Dialogue:
                    RequireId(dialogueHookId);
                    RequireId(dialogueId);
                    break;
                case OpeningStepKind.Camera:
                    RequireId(cameraId);
                    break;
                case OpeningStepKind.Title:
                    RequireId(titleTextKey);
                    if (!float.IsFinite(titleFadeSeconds) || titleFadeSeconds < 0 || titleFadeSeconds > seconds / 2)
                        throw new ArgumentException("The title fade must fit within half its duration.");
                    break;
                case OpeningStepKind.GuidedBeat:
                    if (beat == null)
                        throw new ArgumentException("The opening step needs a guided beat asset.");
                    beat.Validate();
                    break;
            }
        }

        private static void RequireId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("The opening step needs its authored ID or localization key.");
        }
    }
}
