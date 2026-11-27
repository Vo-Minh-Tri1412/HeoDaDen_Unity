using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Training.Runtime
{
    [Serializable]
    public sealed class CastSpikeReport
    {
        [SerializeField] private string status = "running", error;
        [SerializeField] private int shots, samples;
        [SerializeField] private double frameP95Ms, maximumFrameMs, maximumPreparationMs, maximumFlightMs, maximumEnvironmentMs;
        [SerializeField] private double[] frameMilliseconds, preparationMilliseconds, flightMilliseconds, environmentMilliseconds;
        private readonly List<double> frames = new List<double>(1200), preparation = new List<double>(1200), flight = new List<double>(1200), environment = new List<double>(1200);
        public void Frame(double frameMs, double preparationMs, double flightMs, double environmentMs)
        {
            frames.Add(frameMs); preparation.Add(preparationMs); flight.Add(flightMs); environment.Add(environmentMs); ++samples;
            maximumFrameMs = Math.Max(maximumFrameMs, frameMs); maximumPreparationMs = Math.Max(maximumPreparationMs, preparationMs);
            maximumFlightMs = Math.Max(maximumFlightMs, flightMs); maximumEnvironmentMs = Math.Max(maximumEnvironmentMs, environmentMs);
        }
        public void Shot() => ++shots;
        public void Finish(string failure)
        {
            error = failure; status = failure == null ? "passed" : "failed";
            frameMilliseconds = frames.ToArray(); preparationMilliseconds = preparation.ToArray(); flightMilliseconds = flight.ToArray(); environmentMilliseconds = environment.ToArray();
            frames.Sort(); if (frames.Count > 0) frameP95Ms = frames[Math.Min(frames.Count - 1, (int)(frames.Count * 0.95))];
        }
    }
}
