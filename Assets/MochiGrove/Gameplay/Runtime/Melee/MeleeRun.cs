using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    internal sealed class MeleeRun
    {
        internal MeleeIntent Intent;
        internal MeleeMove Move;
        internal MeleeTrack Track;
        internal Guid Grip;
        internal float DamageBonus;
        internal readonly HashSet<SubjectRef> Recipients = new(4);
        internal readonly HashSet<ImpactKey> Impacts = new(4);
        internal float Yaw, TargetYaw;
        internal int PhaseSequence;
        internal MeleePhase Phase;
        internal string StoppedWindow;

        internal void Begin(in MeleeIntent intent, MeleeMove move, MeleeTrack track, Guid grip, float damageBonus, float yaw)
        {
            Recipients.Clear();
            Impacts.Clear();
            PhaseSequence = 0;
            StoppedWindow = null;
            (Intent, Move, Track, Grip, DamageBonus, Yaw, TargetYaw) = (intent, move, track, grip, damageBonus, yaw,
                intent.Control.facingYaw);
        }

        internal long Elapsed(long tick) => tick - Intent.Tick;

        internal MeleePhase PhaseAt(long tick)
        {
            long elapsed = Elapsed(tick);
            return elapsed < Move.Timing.ActiveStart ? MeleePhase.Entry :
                elapsed < Move.Timing.ActiveEnd ? MeleePhase.Active :
                elapsed < Move.Timing.Duration ? MeleePhase.Recovery : MeleePhase.Finished;
        }

        internal long? EndOf(MeleePhase phase) => phase switch
        {
            MeleePhase.Entry => Intent.Tick + Move.Timing.ActiveStart,
            MeleePhase.Active => Intent.Tick + Move.Timing.ActiveEnd,
            MeleePhase.Recovery => Intent.Tick + Move.Timing.Duration,
            _ => null
        };
    }
}
