using System;
using System.Collections.Generic;
using MochiGrove.Gameplay.Runtime.Contracts.Actions;
using MochiGrove.Gameplay.Runtime.Food;

namespace MochiGrove.Gameplay.Tests.EditMode.Food
{
    // Each fake method stands in for an owner in the integrated simulation.
    internal sealed class FoodTestWorld : IFoodWorld
    {
        internal readonly Dictionary<Guid, (Guid Portion, SubjectRef? Holder)> Ledger = new();
        internal readonly Dictionary<SubjectRef, FoodTemperature> Samples = new();
        internal readonly List<FoodCommit> Transactions = new();
        internal FoodResult Death = FoodResult.Accepted;
        internal FoodResult Access = FoodResult.Accepted;
        internal FoodResult Offer = FoodResult.Pending;
        internal FoodResult CommitResult = FoodResult.Accepted;
        internal bool BagFull, PileFull, RecipientFull, MissingHeat;
        internal bool ThrowDuringCommit;
        internal long AccessRevision;
        internal float Satiety = 90, Warmth = 20, Health = 70;
        internal float Rest = 42;
        private long revision;
        private int nextEntry;

        public FoodResult CheckDeath(in HarvestSource source) => Death;

        public FoodResult CheckAccess(in FoodRequest request, CutRow row, long tick, out FoodAccess access)
        {
            access = default;
            if (Access != FoodResult.Accepted) return Access;
            string diet = request.Execution.Driver.Equals(FoodFixture.Hunter) ? "fixture-diet-wild" : "fixture-diet-human";
            Guid portion = Guid.Empty;
            if (row == null)
            {
                if (!Ledger.TryGetValue(request.EntryId, out var entry)) return FoodResult.Stale;
                if (entry.Holder.HasValue && !entry.Holder.Value.Equals(request.Execution.Driver) ||
                    request.Verb == FoodVerb.Offer && !entry.Holder.HasValue)
                    return FoodResult.OutOfReach;
                portion = entry.Portion;
            }
            access = new FoodAccess(portion, diet, revision, AccessRevision);
            return FoodResult.Accepted;
        }

        public FoodResult ReadOfferDecision(in FoodRequest request, long tick) => Offer;

        public bool TryReadTemperature(in SubjectRef target, long endTick, out FoodTemperature sample)
        {
            if (Samples.TryGetValue(target, out sample)) return true;
            sample = new FoodTemperature(18, false, 0);
            return !MissingHeat;
        }

        public FoodResult Commit(in FoodCommit commit, ReadOnlySpan<FoodOutput> outputs)
        {
            if (ThrowDuringCommit) throw new InvalidOperationException("Fixture writer failed after preparing the effect.");
            if (commit.WorldRevision != revision) return FoodResult.Stale;
            if (CommitResult != FoodResult.Accepted) return CommitResult;
            var request = commit.Request;
            switch (request.Verb)
            {
                case FoodVerb.Butcher:
                    if (BagFull && PileFull) return FoodResult.NoSpace;
                    foreach (var output in outputs)
                    {
                        // The ledger GUID is independent of the portion GUID in ItemEntry.State.
                        Guid entry = new Guid(++nextEntry, 0, 0, new byte[8]);
                        Ledger.Add(entry, (output.InstanceId, BagFull ? null : request.Execution.Driver));
                        Samples[FoodFixture.PortionTarget(output.InstanceId)] = new FoodTemperature(output.InitialCelsius, false, 0);
                    }
                    break;
                case FoodVerb.Offer:
                    if (RecipientFull) return FoodResult.NoSpace;
                    Ledger[request.EntryId] = (commit.FoodInstanceId, request.Recipient);
                    break;
                case FoodVerb.Eat:
                    Ledger.Remove(request.EntryId);
                    Samples.Remove(request.Target);
                    Apply(commit.Meal);
                    break;
                case FoodVerb.FeedOnCarcass:
                    Apply(commit.Meal);
                    break;
            }
            Transactions.Add(commit);
            revision++;
            return FoodResult.Accepted;
        }

        internal void Move(Guid entryId, SubjectRef? holder, double celsius, long siteRevision)
        {
            var entry = Ledger[entryId];
            Ledger[entryId] = (entry.Portion, holder);
            Samples[FoodFixture.PortionTarget(entry.Portion)] = new FoodTemperature(celsius, false, siteRevision);
            revision++;
            AccessRevision++;
        }

        private void Apply(in MealEffect meal)
        {
            Satiety = Math.Clamp(Satiety + meal.Satiety, 0, 100);
            Warmth = Math.Clamp(Warmth + meal.Warmth, 0, 100);
            Health = Math.Clamp(Health + meal.Health, 0, 100);
        }
    }
}
