using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Feedback;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MochiGrove.PlayerFoundation.Runtime
{
    public sealed class FoundationAudioPresenter : MonoBehaviour
    {
        [SerializeField] private FoundationAudioCueTable cues;
        private readonly AudioSource[] voices = new AudioSource[16];
        private readonly string[] playing = new string[16];
        private readonly Dictionary<string, float> lastPlayed = new();
        private FoundationAudioCrossfade music, ambience;
        private AudioSource channel, drawLoop;
        private Transform voiceRoot;
        private bool drawing;
        private CombatFeedbackBus bus;

        public void Bind(CombatFeedbackBus stream)
        {
            if (bus != null) bus.Received -= Receive;
            bus = stream;
            if (!cues) { Debug.LogError("Sandbox audio needs a cue table.", this); return; }
            if (music == null)
            {
                music = new FoundationAudioCrossfade(CreateVoice("Music A"), CreateVoice("Music B"));
                ambience = new FoundationAudioCrossfade(CreateVoice("Ambience A"), CreateVoice("Ambience B"));
                channel = CreateVoice("Channel loop");
                drawLoop = CreateVoice("Draw loop");
            }
            if (isActiveAndEnabled) bus.Received += Receive;
        }

        public void SetArea(bool snow, bool night, bool pursuing)
        {
            if (!isActiveAndEnabled || music == null) return;
            music.Select(pursuing ? "mus.titan_pursuit" : snow ? "mus.explore_snow" : "mus.explore_plains", pursuing ? 1.5f : 3, cues);
            ambience.Select(snow ? "amb.snow_wind" : night ? "amb.plains_night" : "amb.plains_day", 3, cues);
        }

        private void Receive(CombatFeedbackEvent feedback)
        {
            if (feedback.Kind == FeedbackKind.DrawStarted)
            {
                SetDrawing(true);
                PlayLoop(drawLoop, "magic.draw_loop");
            }
            else if (feedback.Kind == FeedbackKind.DrawEnded)
            {
                drawLoop.Stop();
                SetDrawing(false);
                return;
            }
            if (feedback.Kind == FeedbackKind.ChannelEnded)
            {
                channel.Stop();
                Play(oneShot: "magic.channel_release", feedback);
                return;
            }
            if (feedback.Kind == FeedbackKind.CastCommitted && feedback.Delivery == FeedbackDelivery.Channelled)
                PlayLoop(channel, "magic.channel_loop");
            if (feedback.Kind == FeedbackKind.CastCommitted && feedback.Delivery == FeedbackDelivery.Placed)
                Play("magic.place_release", feedback);

            string element = feedback.ElementId == "darkness" ? "shadow" : feedback.ElementId;
            string id = feedback.CueId ?? (feedback.Kind switch
            {
                FeedbackKind.Ui => "ui.click",
                FeedbackKind.CastRejected => "ui.invalid",
                FeedbackKind.DrawStarted => "magic.draw_enter",
                FeedbackKind.AimStarted => "magic.aim_enter",
                FeedbackKind.Pickup => "world.item_pickup",
                FeedbackKind.DamageDealt => feedback.IsKill ? "combat.enemy_death" :
                    feedback.Heavy ? "combat.hit_titan" : element == null ? "combat.hit_flesh" : null,
                FeedbackKind.DamageTaken => feedback.IsKill ? "combat.player_collapse" : "combat.player_hurt",
                FeedbackKind.Evaded => "combat.perfect_dodge",
                FeedbackKind.CastCommitted when element != null => "magic.cast." + element,
                FeedbackKind.Impact when element != null => "magic.impact." + element,
                FeedbackKind.Dodge => "move.dodge",
                FeedbackKind.Jump => "move.jump",
                FeedbackKind.Land => feedback.Heavy ? "move.land_hard" : "move.land_soft",
                FeedbackKind.MeleeSwing => "combat.melee_swing",
                FeedbackKind.TitanFootstep => "titan.footstep",
                FeedbackKind.TitanWindup => "titan.strike_windup",
                FeedbackKind.TitanSlam => "titan.strike_slam",
                FeedbackKind.TitanMiss => "titan.strike_miss",
                _ => null
            });
            Play(id, feedback);
        }

        public bool SetBusVolume(string busName, float linear) => cues && cues.SetBusVolume(busName, linear);

        public void SetChannelMana(float fraction)
        {
            if (channel && channel.isPlaying) channel.pitch = 1 + .12f * (1 - Mathf.Clamp01(fraction * 4));
        }

        private void PlayLoop(AudioSource source, string id)
        {
            source.Stop();
            if (!cues.TryCue(id, out var cue)) return;
            source.clip = cue.Select();
            if (!source.clip) return;
            source.outputAudioMixerGroup = cues.Group(cue.Bus);
            source.volume = cue.Gain;
            source.pitch = 1;
            source.loop = true;
            if (source.outputAudioMixerGroup) source.Play();
        }

        private void SetDrawing(bool active)
        {
            drawing = active;
            foreach (var voice in voices)
                if (voice && voice.TryGetComponent<AudioLowPassFilter>(out var filter))
                    filter.enabled = active && voice.spatialBlend > 0;
        }

        private void Play(string oneShot, CombatFeedbackEvent feedback)
        {
            if (!cues.TryCue(oneShot, out var cue)) return;
            var clip = cue.Select();
            if (!clip) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(oneShot, out float previous) && now - previous < cue.CooldownSeconds) return;

            int free = -1, polyphony = 0;
            for (int i = 0; i < voices.Length; i++)
            {
                if (!voices[i] || !voices[i].isPlaying)
                {
                    if (free < 0) free = i;
                }
                else if (playing[i] == oneShot) polyphony++;
            }
            if (free < 0 || polyphony >= cue.MaxPolyphony) return;
            var group = cues.Group(cue.Bus);
            if (!group) return;
            var voice = voices[free];
            if (!voice) voice = voices[free] = CreateVoice("Feedback voice");
            voice.outputAudioMixerGroup = group;
            bool spatial = cue.Bus is "SFX" or "Voice" && cue.MaxDistance > 0;
            voice.spatialBlend = spatial ? 1 : 0;
            if (!voice.TryGetComponent<AudioLowPassFilter>(out var lowPass))
            {
                lowPass = voice.gameObject.AddComponent<AudioLowPassFilter>();
                lowPass.cutoffFrequency = 800;
            }
            lowPass.enabled = spatial && drawing && feedback.Kind != FeedbackKind.DrawStarted;
            voice.transform.position = feedback.Point;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.maxDistance = Mathf.Max(voice.minDistance + .1f, cue.MaxDistance);
            voice.pitch = cue.Pitch;
            voice.clip = clip;
            voice.volume = Mathf.Clamp01(cue.Gain * cue.Volume * feedback.Intensity);
            voice.Play();
            lastPlayed[oneShot] = now;
            playing[free] = oneShot;
        }

        private AudioSource CreateVoice(string name)
        {
            if (!voiceRoot)
            {
                voiceRoot = new GameObject("Sandbox audio voices").transform;
                SceneManager.MoveGameObjectToScene(voiceRoot.gameObject, gameObject.scene);
            }
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(voiceRoot, false);
            source.playOnAwake = false;
            source.dopplerLevel = 0;
            return source;
        }

        private void Update()
        {
            music?.Step();
            ambience?.Step();
        }

        private void OnEnable() { if (bus != null && cues) bus.Received += Receive; }
        private void OnDisable()
        {
            if (bus != null) bus.Received -= Receive;
            music?.Stop();
            ambience?.Stop();
            if (channel) channel.Stop();
            if (drawLoop) drawLoop.Stop();
            foreach (var voice in voices)
                if (voice) voice.Stop();
            lastPlayed.Clear();
            SetDrawing(false);
        }

        private void OnDestroy()
        {
            if (voiceRoot) Destroy(voiceRoot.gameObject);
        }
    }
}
