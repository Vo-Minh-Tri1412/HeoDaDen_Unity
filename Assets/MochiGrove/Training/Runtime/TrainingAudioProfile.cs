using UnityEngine;
using UnityEngine.Audio;
namespace MochiGrove.Training.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Training/Audio Palette")]
    public sealed class TrainingAudioProfile : ScriptableObject
    {
        [SerializeField, Tooltip("Chỉ bật sau khi đã nghe kiểm tra các clip và vòng nối nhạc.")] private bool approvedForRuntime;
        [SerializeField] private AudioClip footstep;
        [SerializeField] private AudioClip woodImpact;
        [SerializeField] private AudioClip music;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField, Range(0, 1)] private float sfxVolume = 0.55f;
        [SerializeField, Range(0, 1)] private float musicVolume = 0.2f;
        [SerializeField, Min(0.1f)] private float walkingStepSeconds = 0.45f;
        public bool Approved => approvedForRuntime;
        public AudioClip Footstep => footstep;
        public AudioClip Impact => woodImpact;
        public AudioClip Music => music;
        public AudioMixerGroup SfxGroup => sfxGroup;
        public AudioMixerGroup MusicGroup => musicGroup;
        public float SfxVolume => sfxVolume;
        public float MusicVolume => musicVolume;
        public float StepSeconds => walkingStepSeconds;
    }
}
