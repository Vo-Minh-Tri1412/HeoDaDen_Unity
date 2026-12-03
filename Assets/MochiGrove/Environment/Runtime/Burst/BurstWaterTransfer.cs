using System;
using System.Collections.Generic;

namespace MochiGrove.Environment.Runtime.Burst
{
    public sealed class BurstWaterTransfer
    {
        public string SourceId { get; }
        public IReadOnlyList<BurstWaterCredit> Credits { get; }
        public double CubicMetres { get; }

        private BurstWaterTransfer(string sourceId, BurstWaterCredit[] credits)
        {
            SourceId = sourceId;
            Credits = Array.AsReadOnly(credits);
            foreach (var credit in credits) CubicMetres += credit.CubicMetres;
        }

        /// <summary>Input is the resolved, exposed sample set for the configured material, one sample per volume.</summary>
        public static BurstWaterTransfer Plan(IReadOnlyList<BurstWaterSample> samples, double maximumCubicMetres)
        {
            if (!double.IsFinite(maximumCubicMetres) || maximumCubicMetres <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumCubicMetres));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var receivers = new List<BurstWaterSample>();
            BurstWaterSample? source = null;
            foreach (var sample in samples)
            {
                if (string.IsNullOrWhiteSpace(sample.Id) || !ids.Add(sample.Id) ||
                    !double.IsFinite(sample.Distance) || sample.Distance < 0 ||
                    !(sample.Weight is > 0 and <= 1) || !double.IsFinite(sample.Capacity) ||
                    !double.IsFinite(sample.Amount) || sample.Amount < 0 || sample.Capacity < sample.Amount)
                    throw new ArgumentException("Invalid exposed water sample.", nameof(samples));

                if (sample.Amount > 0 && (!source.HasValue || Compare(sample, source.Value) < 0))
                    source = sample;
                if (sample.Amount < sample.Capacity) receivers.Add(sample);
            }
            if (!source.HasValue) return new BurstWaterTransfer(null, Array.Empty<BurstWaterCredit>());
            var donor = source.Value;
            receivers.RemoveAll(sample => sample.Id == donor.Id);
            receivers.Sort(Compare);
            var credits = new double[receivers.Count];
            double left = Math.Min(donor.Amount, maximumCubicMetres);

            // Reallocate the unused portion from capped receivers with the same weights and order.
            for (int round = 0; left > 0 && round <= receivers.Count; round++)
            {
                double weight = 0;
                for (int i = 0; i < receivers.Count; i++)
                    if (Space(receivers[i], credits[i]) > 0) weight += receivers[i].Weight;
                if (weight == 0) break;

                double offered = left;
                bool capped = false;
                for (int i = 0; i < receivers.Count && left > 0; i++)
                {
                    var target = receivers[i];
                    double space = Space(target, credits[i]);
                    if (space <= 0) continue;
                    double share = offered * (target.Weight / weight);
                    double moved = Math.Min(left, Math.Min(share, space));
                    credits[i] += moved;
                    left -= moved;
                    capped |= share >= space;
                }
                if (!capped) break;
            }
            var movedTo = new List<BurstWaterCredit>(receivers.Count);
            for (int i = 0; i < receivers.Count; i++)
                if (credits[i] > 0) movedTo.Add(new BurstWaterCredit(receivers[i].Id, credits[i]));
            return new BurstWaterTransfer(donor.Id, movedTo.ToArray());
        }

        private static double Space(in BurstWaterSample sample, double credit) =>
            sample.Capacity - sample.Amount - credit;

        private static int Compare(BurstWaterSample left, BurstWaterSample right)
        {
            int distance = left.Distance.CompareTo(right.Distance);
            return distance != 0 ? distance : StringComparer.Ordinal.Compare(left.Id, right.Id);
        }
    }
}
