using UnityEngine;
using UnityEngine.Audio;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Player Foundation/SFX Profile")]
    public sealed class FoundationAudioProfile : ScriptableObject
    {
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioClip footstep, iceCast, iceImpact, eat, drink, equip, menuOpen, menuClose, confirm;
        [SerializeField, Range(0f, 1f)] private float worldVolume = 1f, uiVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float footstepGain = .42f, iceCastGain = .55f, iceImpactGain = .55f;
        [SerializeField, Range(0f, 1f)] private float eatGain = .60f, drinkGain = .45f, equipGain = .70f;
        [SerializeField, Range(0f, 1f)] private float menuOpenGain = .29f, menuCloseGain = .27f, confirmGain = .23f;

        internal AudioMixerGroup SfxGroup => sfxGroup;
        internal float WorldVolume => worldVolume;
        internal float UiVolume => uiVolume;

        internal (AudioClip clip, float gain) Sound(FoundationAudioCue cue) => cue switch
        {
            FoundationAudioCue.Footstep => (footstep, footstepGain),
            FoundationAudioCue.IceCast => (iceCast, iceCastGain),
            FoundationAudioCue.IceImpact => (iceImpact, iceImpactGain),
            FoundationAudioCue.Eat => (eat, eatGain),
            FoundationAudioCue.Drink => (drink, drinkGain),
            FoundationAudioCue.Equip => (equip, equipGain),
            FoundationAudioCue.MenuOpen => (menuOpen, menuOpenGain),
            FoundationAudioCue.MenuClose => (menuClose, menuCloseGain),
            FoundationAudioCue.Confirm => (confirm, confirmGain),
            _ => default
        };
    }
}
