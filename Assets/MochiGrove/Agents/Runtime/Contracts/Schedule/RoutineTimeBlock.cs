using System;
using UnityEngine;

namespace MochiGrove.Agents.Runtime
{
    [Serializable]
    public struct RoutineTimeBlock
    {
        [SerializeField] private string id;
        [SerializeField, Range(0, 24)] private float startHour;
        [SerializeField, Range(0, 24)] private float endHour;
        [SerializeField] private string activityId;
        [SerializeField] private string siteId;
        [SerializeField] private RoutineRoute route;
        [SerializeField] private string checkInNodeId;
        [SerializeField, Min(0)] private int checkInDeadlineOffsetTicks;

        public string Id => id;
        public float StartHour => startHour;
        public float EndHour => endHour;
        public string ActivityId => activityId;
        public string SiteId => siteId;
        public RoutineRoute Route => route;
        public string CheckInNodeId => checkInNodeId;
        public int CheckInDeadlineOffsetTicks => checkInDeadlineOffsetTicks;
    }
}
