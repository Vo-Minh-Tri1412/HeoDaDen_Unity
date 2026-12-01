using System;
using MochiGrove.Gameplay.Runtime.Actor;
using MochiGrove.Gameplay.Runtime.Presentation;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    public sealed class FoundationAudioPresenter : MonoBehaviour
    {
        [SerializeField] private FoundationAudioProfile profile;
        [SerializeField] private AudioSource ui;
        [SerializeField] private AudioSource[] worldVoices;

        private GameplayActor actor;
        private int nextVoice;
        internal event Action<FoundationAudioCue> Played;
        internal event Action<FootContact> FootstepPlayed;

        internal void Bind(GameplayActor target)
        {
            Unbind();
            if (!isActiveAndEnabled) return;
            if (!profile || !profile.SfxGroup || !ui || worldVoices == null ||
                worldVoices.Length == 0 || Array.Exists(worldVoices, source => !source))
            {
                Debug.LogWarning("Foundation SFX requires a profile, an SFX mixer group and configured voices.", this);
                return;
            }

            ui.outputAudioMixerGroup = profile.SfxGroup;
            foreach (var source in worldVoices)
                source.outputAudioMixerGroup = profile.SfxGroup;
            actor = target;
            actor.ProjectileCommitted += OnProjectileCommitted;
            actor.ProjectileImpacted += OnProjectileImpacted;
            actor.FootPlanted += OnFootPlanted;
        }

        internal void PanelChanged(PlayerPanel previous, PlayerPanel current, bool playSound)
        {
            if (!playSound) return;
            if (current == PlayerPanel.None) PlayUi(FoundationAudioCue.MenuClose);
            else if (previous == PlayerPanel.None) PlayUi(FoundationAudioCue.MenuOpen);
        }

        internal void PlayUi(FoundationAudioCue cue)
        {
            if (!actor) return;
            var (clip, gain) = profile.Sound(cue);
            if (!clip || gain <= 0f || profile.UiVolume <= 0f) return;
            ui.PlayOneShot(clip, gain * profile.UiVolume);
            Played?.Invoke(cue);
        }

        internal void PlayAtActor(FoundationAudioCue cue)
        {
            if (actor) PlayWorld(cue, actor.transform.position);
        }

        private void OnProjectileCommitted(Vector3 origin) => PlayWorld(FoundationAudioCue.IceCast, origin);
        private void OnProjectileImpacted(ProjectileImpact impact)
        {
            if (!impact.SuppressDefaultPresentation) PlayWorld(FoundationAudioCue.IceImpact, impact.Point);
        }

        private void OnFootPlanted(FootContact contact)
        {
            if (PlayWorld(FoundationAudioCue.Footstep, contact.Position)) FootstepPlayed?.Invoke(contact);
        }

        private bool PlayWorld(FoundationAudioCue cue, Vector3 position)
        {
            if (!actor) return false;
            var (clip, gain) = profile.Sound(cue);
            if (!clip || gain <= 0f || profile.WorldVolume <= 0f) return false;
            // Leave earlier sounds where they started. At capacity, reuse the next voice.
            int selected = nextVoice;
            for (int offset = 0; offset < worldVoices.Length; offset++)
            {
                int candidate = (nextVoice + offset) % worldVoices.Length;
                if (worldVoices[candidate].isPlaying) continue;
                selected = candidate;
                break;
            }
            nextVoice = (selected + 1) % worldVoices.Length;
            var source = worldVoices[selected];
            source.Stop();
            source.transform.position = position;
            source.PlayOneShot(clip, gain * profile.WorldVolume);
            Played?.Invoke(cue);
            return true;
        }

        internal void Unbind()
        {
            if (actor)
            {
                actor.ProjectileCommitted -= OnProjectileCommitted;
                actor.ProjectileImpacted -= OnProjectileImpacted;
                actor.FootPlanted -= OnFootPlanted;
            }
            actor = null;
            nextVoice = 0;
            if (ui) ui.Stop();
            if (worldVoices == null) return;
            foreach (var source in worldVoices)
                if (source) source.Stop();
        }

        private void OnDisable() => Unbind();
    }
}
