using MochiGrove.Agents.Runtime;
using MochiGrove.Gameplay.Runtime.Timing;
using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.Gameplay.Runtime.Localization;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    /// <summary>
    /// Death is not a reload: Tuxedo wakes at the last rest point, exhausted, while the world really keeps running
    /// for a while (fast-forwarded simulation). Observations go stale, the carried egg is left where Tuxedo fell.
    /// Numbers are placeholders until the author designs the recovery activity.
    /// </summary>
    public sealed partial class TitanMissionHost
    {
        [Header("Death and recovery (placeholders)")]
        [SerializeField, Range(.05f, 1)] private float respawnHealth = .35f;
        [SerializeField, Range(0, 1)] private float respawnMana = .25f;
        [SerializeField, Range(0, 100)] private float respawnRest = 10;
        [SerializeField, Min(1)] private float respawnSkipSeconds = 600;
        [Tooltip("Simulated seconds per real second while the world catches up.")]
        [SerializeField, Min(1)] private float recoverySpeedup = 30;
        [SerializeField, Min(1)] private int maxRecoveryStepsPerFrame = 900;
        [SerializeField, Range(0, 100)] private float exhaustedBelowRest = 20;
        [SerializeField, Range(.1f, 1)] private float exhaustedPace = .8f;
        private bool recovering;
        private double recoveryLeft;
        private string deathCause;

        internal bool Recovering => recovering;
        internal float RecoveryProgress => recovering ? 1 - (float)(recoveryLeft / respawnSkipSeconds) : 0;
        internal bool Exhausted => vitals != null && vitals.Rest < exhaustedBelowRest;
        /// <summary>All movement penalties that come from the body: carried load and exhaustion.</summary>
        internal float MovementPace => CarryPace * (Exhausted ? exhaustedPace : 1) * (sneaking || CarriesAgent ? .6f : 1);

        private void CheckDeath()
        {
            if (recovering || vitals.Health > 0) return;
            string hit = vitals.LethalHitId;
            string cause = vitals.LethalSurvivalCause ?? (hit switch
            {
                "the-blue.strike" => "titan",
                "element.fire.burn" => "fire",
                _ when hit != null && hit == actor.MeleeId => "melee",
                _ when hit != null => "injury",
                _ => "unknown"
            });
            deathCause = GameStrings.Get("hud.death_" + cause);
            Vector3 fellAt = actor.transform.position;
            actor.InterruptActions();
            ReleaseSandboxVerb(PhysicalReleaseCause.Death);
            PlaceCarriedAgent();
            CloseAgentTrade();
            EndChannel();
            sandbox.ReleaseMatter();
            if (sandbox.Orb.Active) sandbox.Orb.End();
            ReleaseMountForDeath(fellAt);
            if (panel != PlayerPanel.None) SetPanel(PlayerPanel.None);
            if (Session.Data.sandbox.eggOwner == SandboxEggOwner.Player &&
                inventory.Bag.Ledger.TryConsume(TitanSandbox.EggItemId, 1, inventory.Bag.Personal()))
                sandbox.DropEggAt(fellAt);
            Session.Data.deaths++;
            Place(Session.Data.hasRestPoint ? Session.Data.restPoint : FieldStart);
            recovering = true;
            recoveryLeft = respawnSkipSeconds;
            Say(GameStrings.Get("notice.player_collapsed"));
            PublishFoundationView();
        }

        private void StepRecovery(float dt)
        {
            if (!recovering) return;
            recoveryLeft -= dt;
            if (recoveryLeft > 0) return;
            recovering = false;
            deathCause = null;
            vitals.Revive(respawnHealth, respawnRest, respawnSkipSeconds, inventory.Stats.MaxHealth);
            punchCombat?.Revive(TravellerSubject);
            actor.RestoreResources(inventory.Stats.MaxMana * respawnMana);
            Say(GameStrings.Get("notice.player_woke"));
        }

        /// <summary>Extra simulated time this frame while the world catches up after a death.</summary>
        private void AccumulateRecoveryTime()
        {
            if (!recovering) return;
            double extra = Time.unscaledDeltaTime * (recoverySpeedup - 1);
            extra = System.Math.Min(extra, maxRecoveryStepsPerFrame * SimulationClock.StepSeconds);
            if (extra > 0) clock.Accumulate(extra);
        }
    }
}
