using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    /// <summary>One world-object slot's occupant and pending entry or exit.</summary>
    public sealed class CoverSlot
    {
        private readonly CoverSlotDefinition definition;
        private ActionEffectKey? pending;
        private SubjectRef? subject;
        private bool exiting, committing;
        private long expires;

        public SubjectRef? Occupant { get; private set; }

        public CoverSlot(in CoverSlotDefinition definition)
        {
            if (!AppraisalReadings.IsId(definition.Id)) throw new ArgumentException("Expected a slot definition.");
            this.definition = definition;
        }

        public bool TryReserve(in ActionEffectKey key, in SubjectRef candidate, bool exit, long tick, long expiresTick,
            bool openingClear, bool supported, Vector2 crossSection, float cubicMeters, float massKg)
        {
            if (committing) return false;
            Revalidate(tick, true);
            if (tick < 0 || tick >= expiresTick || !openingClear || !supported ||
                !AppraisalReadings.IsId(candidate.InstanceId) || candidate.Generation < 0 ||
                !AppraisalReadings.IsId(key.EffectId))
                return false;
            if (pending.HasValue)
                return pending.Value.Equals(key) && Nullable.Equals(subject, candidate) && exiting == exit;
            if (exit ? !Nullable.Equals(Occupant, candidate) : Occupant.HasValue ||
                !definition.Fits(crossSection, cubicMeters, massKg))
                return false;

            pending = key;
            subject = candidate;
            exiting = exit;
            expires = expiresTick;
            return true;
        }

        public bool TryCommit(in ActionEffectKey key, long tick, bool openingClear, bool supported,
            Func<bool> commitCustody)
        {
            if (committing || !pending.HasValue || !pending.Value.Equals(key)) return false;
            Revalidate(tick, openingClear && supported);
            if (!pending.HasValue || tick < 0 || commitCustody == null) return false;
            committing = true;
            try
            {
                if (!commitCustody()) return false;
                Occupant = exiting ? null : subject;
                ClearReservation();
                return true;
            }
            finally
            {
                committing = false;
            }
        }

        public bool Cancel(in ActionEffectKey key)
        {
            if (committing || !pending.HasValue || !pending.Value.Equals(key)) return false;
            ClearReservation();
            return true;
        }

        public void Revalidate(long tick, bool openingAndSupportReady)
        {
            if (!committing && pending.HasValue && (!openingAndSupportReady || tick >= expires)) ClearReservation();
        }

        public CoverSlotSnapshot CaptureSnapshot() =>
            new(CoverSlotSnapshot.CurrentVersion, definition.Id, Occupant, pending, subject, exiting, expires);

        public bool TryRestore(in CoverSlotSnapshot snapshot, long tick)
        {
            if (tick < 0 || snapshot.Version != CoverSlotSnapshot.CurrentVersion || snapshot.SlotId != definition.Id ||
                Occupant.HasValue || pending.HasValue || snapshot.PendingKey.HasValue != snapshot.PendingSubject.HasValue ||
                snapshot.Occupant.HasValue && !AppraisalReadings.IsId(snapshot.Occupant.Value.InstanceId) ||
                snapshot.PendingSubject.HasValue &&
                    (snapshot.ExpiresTick <= tick ||
                    (snapshot.Exiting ? !Nullable.Equals(snapshot.Occupant, snapshot.PendingSubject) : snapshot.Occupant.HasValue) ||
                    !AppraisalReadings.IsId(snapshot.PendingKey.Value.EffectId) ||
                    !AppraisalReadings.IsId(snapshot.PendingSubject.Value.InstanceId)))
                return false;

            Occupant = snapshot.Occupant;
            pending = snapshot.PendingKey;
            subject = snapshot.PendingSubject;
            exiting = snapshot.Exiting;
            expires = snapshot.ExpiresTick;
            return true;
        }

        private void ClearReservation()
        {
            pending = null;
            subject = null;
            expires = 0;
            exiting = false;
        }
    }
}
