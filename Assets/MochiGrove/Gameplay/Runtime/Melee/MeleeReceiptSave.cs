using System;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Contracts.Melee;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    [Serializable]
    public sealed class MeleeReceiptSave
    {
        public string DriverId, RecipientId, WindowId, FeatureId;
        public int DriverGeneration, RecipientGeneration;
        public long ExecutionNumber, Tick;
        public bool HasFact;
        public ImpactKind Kind;
        public ReactionKind Reaction;
        public ContactKind ContactKind;
        public ushort TimeOfImpact;
        public int Priority;
        public string RegionId, ContactFeatureId, PartId, SurfaceId, SourceRegionId, ReleasedEntry;
        public Vector3 Point, Incoming, SourcePosition;
        public float AppliedHp, RemainingHp, Impact, BalanceLoad;
        public bool Subdued;

        internal ImpactKey Key => new(new ActionExecutionId(new SubjectRef(SubjectKind.Agent, DriverId,
            DriverGeneration), ExecutionNumber), WindowId,
            new SubjectRef(SubjectKind.Agent, RecipientId, RecipientGeneration), FeatureId);

        internal static MeleeReceiptSave Capture(in ImpactKey key, HitResolved? fact)
        {
            var row = new MeleeReceiptSave
            {
                DriverId = key.Execution.Driver.InstanceId, DriverGeneration = key.Execution.Driver.Generation,
                RecipientId = key.Recipient.Value.InstanceId, RecipientGeneration = key.Recipient.Value.Generation,
                WindowId = key.WindowId, FeatureId = key.WorldFeatureId, ExecutionNumber = key.Execution.Number
            };
            if (!fact.HasValue) return row;
            HitResolved hit = fact.Value;
            row.HasFact = true;
            (row.Tick, row.Kind, row.Reaction, row.Subdued, row.ReleasedEntry) =
                (hit.Tick, hit.Kind, hit.Reaction, hit.Subdued, hit.ReleasedEntry?.ToString("D"));
            (row.ContactKind, row.TimeOfImpact, row.Priority, row.RegionId, row.ContactFeatureId, row.PartId, row.SurfaceId) =
                (hit.Contact.Kind, hit.Contact.TimeOfImpact, hit.Contact.Priority, hit.Contact.RegionId,
                    hit.Contact.FeatureId, hit.Contact.PartId, hit.Contact.SurfaceId);
            (row.Point, row.Incoming, row.SourcePosition) =
                (Vector(hit.Contact.Point), Vector(hit.Contact.Incoming), Vector(hit.SourcePosition));
            (row.SourceRegionId, row.AppliedHp, row.RemainingHp, row.Impact, row.BalanceLoad) =
                (hit.SourceRegionId, hit.Health.appliedHp, hit.Health.remainingHp, hit.Impact.impact, hit.Impact.balanceLoad);
            return row;
        }

        internal bool TryRestore(long checkpointTick, out HitResolved? fact)
        {
            fact = null;
            ImpactKey key = Key;
            if (!MeleeRules.Agent(key.Execution.Driver) || !MeleeRules.Agent(key.Recipient.Value) ||
                ExecutionNumber <= 0 || string.IsNullOrWhiteSpace(WindowId) || !string.IsNullOrEmpty(FeatureId)) return false;
            if (!HasFact) return true;
            Guid entry = default;
            if (Tick < 0 || Tick > checkpointTick || Kind != ImpactKind.Landed ||
                (ContactKind != ContactKind.Part && ContactKind != ContactKind.WholeBody) ||
                !Enum.IsDefined(typeof(ReactionKind), Reaction) || Subdued ||
                string.IsNullOrWhiteSpace(RegionId) || string.IsNullOrWhiteSpace(ContactFeatureId) ||
                string.IsNullOrWhiteSpace(SourceRegionId) ||
                !Finite(Point) || !Finite(Incoming) || !Finite(SourcePosition) ||
                !MeleeRules.Nonnegative(AppliedHp) || !MeleeRules.Nonnegative(RemainingHp) ||
                !MeleeRules.Nonnegative(Impact) || !MeleeRules.Nonnegative(BalanceLoad) ||
                (!string.IsNullOrEmpty(ReleasedEntry) && (!Guid.TryParse(ReleasedEntry, out entry) || entry == Guid.Empty))) return false;

            var contact = new ContactRead(key.Recipient, ContactKind, TimeOfImpact, Priority, RegionId, ContactFeatureId,
                PartId, SurfaceId, Tuple(Point), Tuple(Incoming));
            fact = new HitResolved(key, Tick, Kind, contact, SourceRegionId, Tuple(SourcePosition),
                (AppliedHp, RemainingHp), (Impact, BalanceLoad), Reaction, false, entry == Guid.Empty ? null : entry);
            return true;
        }

        private static Vector3 Vector((float x, float y, float z) v) => new(v.x, v.y, v.z);
        private static (float, float, float) Tuple(Vector3 v) => (v.x, v.y, v.z);
        private static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }
}
