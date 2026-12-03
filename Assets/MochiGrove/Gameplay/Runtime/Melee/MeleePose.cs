using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Melee
{
    public readonly struct MeleePose
    {
        public readonly string RegionId;
        public readonly Vector3 Position;
        public readonly float Yaw, StanceFactor;
        public readonly bool Exact, LoadLegal, Held, Holding, FreeMovement, LostSupport;
        public readonly float WholeBodyMultiplier;
        public readonly string WholeBodySurfaceId;

        public MeleePose(string regionId, Vector3 position, float yaw, float stanceFactor,
            bool exact, bool loadLegal, bool held, bool holding, bool freeMovement, bool lostSupport,
            float wholeBodyMultiplier, string wholeBodySurfaceId) =>
            (RegionId, Position, Yaw, StanceFactor, Exact, LoadLegal, Held, Holding, FreeMovement, LostSupport,
                WholeBodyMultiplier, WholeBodySurfaceId) =
            (regionId, position, yaw, stanceFactor, exact, loadLegal, held, holding, freeMovement, lostSupport,
                wholeBodyMultiplier, wholeBodySurfaceId);
    }
}
