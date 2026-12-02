using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Agents/Search Policy")]
    public sealed class SearchPolicy : ScriptableObject
    {
        [SerializeField, Min(1)] private int massCasualtyCount = 10;
        [SerializeField, Min(1)] private int incidentWindowTicks;
        [SerializeField, Min(1)] private int casualtyReportWindowTicks;
        [SerializeField, Min(0)] private int deploymentDelayTicks;
        [SerializeField, Range(0, 1)] private float minimumEvidenceConfidence;
        [SerializeField] private string[] searchSightingTypeIds = Array.Empty<string>();
        [SerializeField] private string[] casualtyEvidenceTypeIds = Array.Empty<string>();

        public int MassCasualtyCount => massCasualtyCount;
        public int IncidentWindowTicks => incidentWindowTicks;
        public int CasualtyReportWindowTicks => casualtyReportWindowTicks;
        public int DeploymentDelayTicks => deploymentDelayTicks;
        public float MinimumEvidenceConfidence => minimumEvidenceConfidence;
        public IReadOnlyList<string> SearchSightingTypeIds => searchSightingTypeIds;
        public IReadOnlyList<string> CasualtyEvidenceTypeIds => casualtyEvidenceTypeIds;
    }
}
