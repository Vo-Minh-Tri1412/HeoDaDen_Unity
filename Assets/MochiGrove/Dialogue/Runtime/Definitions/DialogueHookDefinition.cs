using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Dialogue.Runtime.Definitions
{
    [Serializable]
    public sealed class DialogueHookDefinition
    {
        [SerializeField] private string id;
        [SerializeField] private string[] sourceKindIds = Array.Empty<string>();
        [SerializeField] private DialoguePartnerMode partnerMode;
        [SerializeField] private DialogueOpening opening;
        [SerializeField] private double ttlSeconds = 4;
        [SerializeField] private bool waitWhenBusy = true;
        [SerializeField] private bool decorative = false;

        public string Id => id;
        public IReadOnlyList<string> SourceKindIds => sourceKindIdsView ??= Array.AsReadOnly(sourceKindIds ?? Array.Empty<string>());
        public DialoguePartnerMode PartnerMode => partnerMode;
        public DialogueOpening Opening => opening;
        public double TtlSeconds => ttlSeconds;
        public bool WaitWhenBusy => waitWhenBusy;
        public bool Decorative => decorative;
        [NonSerialized] private IReadOnlyList<string> sourceKindIdsView;
        public DialogueHookDefinition(string id, string[] sourceKindIds, DialoguePartnerMode partnerMode, DialogueOpening opening, double ttlSeconds, bool waitWhenBusy, bool decorative)
        {
            this.id = id;
            this.sourceKindIds = sourceKindIds == null ? Array.Empty<string>() : (string[])sourceKindIds.Clone();
            this.partnerMode = partnerMode;
            this.opening = opening;
            this.ttlSeconds = ttlSeconds;
            this.waitWhenBusy = waitWhenBusy;
            this.decorative = decorative;
        }
    }
}
