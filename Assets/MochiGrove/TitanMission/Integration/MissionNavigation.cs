using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal interface MissionNavigation
    {
        bool Advance(Vector3 origin, Vector3 destination, double now, float distance, out Vector3 grounded);
    }
}
