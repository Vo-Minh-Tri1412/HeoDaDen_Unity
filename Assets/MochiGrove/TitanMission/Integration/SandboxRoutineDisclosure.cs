using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    [Serializable]
    internal sealed class SandboxRoutineDisclosure
    {
        [SerializeField] private string id, edition, regionId, sourceId, subjectId, routineId, blockId;
        [SerializeField, Range(0, 1439)] private int startMinute, endMinute;
        [SerializeField] private Vector3[] points;

        internal string Id => id;
        internal string Edition => edition;
        internal string RegionId => regionId;
        internal string SourceId => sourceId;
        internal string SubjectId => subjectId;
        internal string RoutineId => routineId;
        internal string BlockId => blockId;
        internal int StartMinute => startMinute;
        internal int EndMinute => endMinute;
        internal Vector3[] Points => points;
    }
}
