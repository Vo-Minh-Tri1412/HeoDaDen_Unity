using System;
using MochiGrove.Agents.Runtime;
using MochiGrove.Agents.Runtime.EggCondition;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.TitanMission.Runtime;
using MochiGrove.TitanMission.Runtime.Attempts;
using Unity.Profiling;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed partial class TitanMissionHost : IEggConditionWorld
    {
        private static readonly Guid SandboxEggIdentity = new("1b894057-ab98-4098-a2c4-1e3b1b9e53c3");
        internal static readonly ProfilerMarker EggMarker = new("MochiGrove.Sandbox.EggCondition");
        private EggConditionSystem eggCondition;
        private AttemptEggLedger attemptEggs;
        private bool terminalEggSavePending;

        private bool EggAttemptEnded => attemptEggs?.Terminal.HasValue == true;

        private void BindEggCondition()
        {
            if (Session.Expedition == null) return;
            // TODO(author): decay curve and impact threshold for the original sandbox egg.
            var expedition = tuning.expedition;
            var profile = new EggDefinition("sandbox-titan-egg",
                new[] { new Vector2(-273.15f, 0), new Vector2(expedition.coldEggC, expedition.chilledSpoil / expedition.warmSpoilSeconds),
                    new Vector2(expedition.ambientEggC, 1 / expedition.warmSpoilSeconds) },
                new[] { new Vector2(expedition.coldEggC, expedition.chilledScent), new Vector2(expedition.ambientEggC, 1) },
                new[] { Vector2.zero, new Vector2(500, 1) });
            var saved = agentCheckpoint?.egg;
            bool lost = Session.Data.sandbox.eggOwner == SandboxEggOwner.Lost;
            double fresh = Session.Expedition.State.eggFreshness;
            // The legacy save did not persist a decay cursor. Start a new interval at its migration tick.
            if (!lost && fresh <= 0) fresh = 1;
            var state = new EggConditionState
            {
                Egg = SandboxEggIdentity, DefinitionId = profile.Id, Recipient = EggSubject,
                Tick = AgentTick, Freshness = fresh, Integrity = 1, DecayStartTick = AgentTick,
                DecayStartFreshness = fresh
            };
            if (saved != null)
            {
                state.Tick = saved.tick;
                state.Freshness = state.DecayStartFreshness = saved.freshness;
                state.DecayStartTick = saved.tick;
                state.Integrity = saved.integrity;
                state.Loss = saved.loss;
                state.LossRevision = saved.loss == EggLoss.None ? 0 : 1;
            }
            var loss = new EggLost(SandboxEggIdentity, state.Loss, state.Tick, state.LossRevision);
            attemptEggs = new AttemptEggLedger(attemptId, 0, new[] { SandboxEggIdentity },
                lost ? new[] { loss } : null,
                lost ? new AttemptTerminal(attemptId, 0, loss) : (AttemptTerminal?)null);
            eggCondition = new EggConditionSystem(this, _ => profile, new[] { state });
            eggCondition.Lost += OnEggLost;
        }

        private void StepEggCondition()
        {
            if (eggCondition == null || EggAttemptEnded) return;
            using var sample = EggMarker.Auto();
            eggCondition.Step(SandboxEggIdentity, AgentTick);
            if (eggCondition.TryRead(SandboxEggIdentity, out var state))
                Session.Expedition.State.eggFreshness = state.fresh01;
        }

        private void OnEggLost(EggLost loss)
        {
            attemptEggs.ApplyLoss(attemptId, 0, loss);
            terminalEggSavePending = EggAttemptEnded;
            Say(GameStrings.Get("notice.egg_attempt_lost"));
        }

        bool IEggConditionWorld.TrySample(Guid egg, long firstTick, long throughTick, out long sampledThrough, out double celsius)
        {
            // Each tick is sampled after Environment commits the temperature at its holder.
            sampledThrough = throughTick;
            bool exposed = Session.Data.sandbox.eggOwner is SandboxEggOwner.Ground or SandboxEggOwner.Player;
            celsius = exposed ? Session.Expedition.State.eggC : -273.15;
            return egg == SandboxEggIdentity;
        }

        bool IEggConditionWorld.TryTombstone(in EggLost loss)
        {
            if (loss.Egg != SandboxEggIdentity || Session.Data.sandbox.eggOwner == SandboxEggOwner.Lost) return false;
            if (Session.Data.sandbox.eggOwner == SandboxEggOwner.Player)
            {
                foreach (var container in supplies.Ledger.Containers)
                {
                    foreach (var entry in container.Entries)
                    {
                        if (entry.ItemId != TitanSandbox.EggItemId) continue;
                        if (!supplies.Ledger.TryTake(entry, 1)) return false;
                        Session.Data.sandbox.eggOwner = SandboxEggOwner.Lost;
                        return true;
                    }
                }
                return false;
            }
            Session.Data.sandbox.eggOwner = SandboxEggOwner.Lost;
            return true;
        }

        private SandboxEggSave CaptureEggCondition()
        {
            if (eggCondition == null) return null;
            var state = eggCondition.Capture().States[0];
            return new SandboxEggSave { tick = state.Tick, freshness = state.Freshness, integrity = state.Integrity, loss = state.Loss };
        }
    }
}
