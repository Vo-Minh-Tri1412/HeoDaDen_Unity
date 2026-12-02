using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct RoutineWaypoint
    {
        [SerializeField] private string siteId;
        [SerializeField, Min(0)] private int dwellTicks;
        [SerializeField] private bool overrideLook;
        [SerializeField] private Vector3 lookDirection;

        public string SiteId => siteId;
        public int DwellTicks => dwellTicks;
        public bool OverrideLook => overrideLook;
        public Vector3 LookDirection => lookDirection;
    }
}
