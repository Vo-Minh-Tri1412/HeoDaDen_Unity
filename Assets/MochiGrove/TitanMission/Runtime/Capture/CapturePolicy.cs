using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime.Capture
{
    [Serializable]
    public sealed class CapturePolicy
    {
        // TODO(author): BB6's provisional detention and self-escape defaults.
        [SerializeField] private CaptureArrival arrival = CaptureArrival.Detain;
        [SerializeField] private bool allowSelfEscape;

        public CaptureArrival Arrival => arrival;
        public bool AllowSelfEscape => allowSelfEscape;

        public CapturePolicy() { }

        public CapturePolicy(CaptureArrival arrival, bool allowSelfEscape)
        {
            if (arrival is not (CaptureArrival.Detain or CaptureArrival.HandOff))
                throw new ArgumentOutOfRangeException(nameof(arrival));
            this.arrival = arrival;
            this.allowSelfEscape = allowSelfEscape;
        }
    }
}
