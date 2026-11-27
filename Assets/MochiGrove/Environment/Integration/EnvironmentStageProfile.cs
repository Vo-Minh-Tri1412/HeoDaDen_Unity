using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    [Serializable]
    public sealed class EnvironmentStageProfile
    {
        [SerializeField] private string marker;
        [SerializeField] private double p95Milliseconds, maximumMilliseconds;
        private readonly List<double> samples = new List<double>(2400);
        public EnvironmentStageProfile(string name) { marker = name; }
        public void Frame(double milliseconds) { samples.Add(milliseconds); maximumMilliseconds = Math.Max(maximumMilliseconds, milliseconds); }
        public void Finish() { samples.Sort(); if (samples.Count > 0) p95Milliseconds = samples[Math.Min(samples.Count - 1, (int)(samples.Count * 0.95))]; }
    }
}
