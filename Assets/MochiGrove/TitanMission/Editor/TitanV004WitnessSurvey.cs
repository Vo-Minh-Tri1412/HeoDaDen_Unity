using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    [Serializable]
    internal sealed class TitanV004WitnessSurvey
    {
        public string id, label;
        public bool guard;
        public Vector2 post, faces, home;
        public bool via;
        public Vector2 waypoint;
        public float departure, delay, transit;
        public float sightRange, fieldOfView;
    }
}
