using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Damage;
using MochiGrove.Gameplay.Runtime.Timing;
using UnityEngine;
namespace MochiGrove.Training.Runtime
{
    public sealed class TrainingAudioPresenter : MonoBehaviour
    {
        [SerializeField] private TrainingAudioProfile profile;
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource footsteps;
        [SerializeField] private AudioSource impacts;
        private GameplayActor actor;
        private SimulationClock clock;
        private long nextStep;
        public void Bind(GameplayActor target, SimulationClock simulation)
        {
            Unbind();
            if (profile == null || !profile.Approved) return; // Explicit authoring gate, never substitute unreviewed sounds.
            actor = target; clock = simulation; nextStep = clock.Tick;
            actor.HitAccepted += OnHit;
            music.outputAudioMixerGroup = profile.MusicGroup; music.volume = profile.MusicVolume;
            music.clip = profile.Music; music.loop = true; if (music.clip != null) music.Play();
            footsteps.outputAudioMixerGroup = profile.SfxGroup; footsteps.volume = profile.SfxVolume;
            impacts.outputAudioMixerGroup = profile.SfxGroup; impacts.volume = profile.SfxVolume;
        }
        public void Step()
        {
            if (actor == null || !actor.IsActive || clock == null || !profile.Approved || !actor.Motor.Grounded || actor.Motor.HorizontalSpeed < 0.3f) return;
            if (clock.Tick < nextStep) return;
            nextStep = clock.Tick + Mathf.Max(1, Mathf.RoundToInt(profile.StepSeconds * SimulationClock.TicksPerSecond));
            footsteps.transform.position = actor.transform.position;
            if (profile.Footstep != null) footsteps.PlayOneShot(profile.Footstep);
        }
        private void OnHit(ActionKind kind, HitRequest request, DamageResult result)
        {
            if (!profile.Approved || profile.Impact == null) return;
            impacts.transform.position = request.Point; impacts.PlayOneShot(profile.Impact);
        }
        public void Unbind()
        {
            if (!ReferenceEquals(actor, null)) actor.HitAccepted -= OnHit;
            actor = null; clock = null;
            if (music != null) music.Stop(); if (footsteps != null) footsteps.Stop(); if (impacts != null) impacts.Stop();
        }
        private void OnDisable() => Unbind();
    }
}
