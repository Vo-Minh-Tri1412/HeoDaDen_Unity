using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Editor
{
    [Serializable]
    internal sealed class TitanV004Survey
    {
        public Vector2 player, titan, camp, riverAction, bridgeFrom, bridgeTo, plainExit;
        public Vector2 horse;
        public Vector2[] eggs;
        public string[] eggNames;
        public Vector2[] animals;
        public TitanV004WitnessSurvey[] witnesses;
        public Vector2 boundsX, boundsZ;
        public Vector2Int[] textureCells;
        public float channelLength;
        public float waterY;
        public float bridgeWidth;
        public float lureRange = 85;
        public int[] shortEggs, bypassEggs;
        public Vector2[] bypassWalk;
    }
}
