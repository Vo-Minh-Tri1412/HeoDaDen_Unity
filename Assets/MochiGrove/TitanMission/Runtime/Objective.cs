using System;
using UnityEngine;

namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public sealed class Objective
    {
        [SerializeField] private string id;
        [SerializeField] private string textKey;
        [SerializeField] private ObjectiveRule rule;
        [SerializeField] private Vector3 areaCenter;
        [SerializeField, Min(0)] private float areaRadius;
        [SerializeField] private bool optional;

        internal string Id => id;
        internal string TextKey => textKey;
        internal bool Optional => optional;
        internal bool Valid => !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(textKey) &&
            Enum.IsDefined(typeof(ObjectiveRule), rule) && (!UsesArea || float.IsFinite(areaRadius) && areaRadius > 0 &&
                float.IsFinite(areaCenter.x) && float.IsFinite(areaCenter.y) && float.IsFinite(areaCenter.z));

        private bool UsesArea => rule is ObjectiveRule.PlayerReachedArea or ObjectiveRule.EggPlacedInArea or ObjectiveRule.TitanReachedArea;

        internal bool Evaluate(MissionSession session) => rule switch
        {
            ObjectiveRule.StageEntered => true,
            ObjectiveRule.PlayerReachedArea => Contains(session.Data.player),
            ObjectiveRule.EggCarried => session.Data.sandbox?.eggOwner == SandboxEggOwner.Player,
            ObjectiveRule.EggPlacedInArea => session.TryEggPosition(out var egg) && Contains(egg),
            ObjectiveRule.TitanReachedArea => session.Data.titanHp > 0 && Contains(session.Data.titan),
            ObjectiveRule.CiviliansWitnessed => session.HasEnoughCivilianSightings,
            ObjectiveRule.PublicKnown => session.PublicKnown,
            ObjectiveRule.SearchActive => session.SearchActive,
            ObjectiveRule.UndetectedAtPublicReveal => session.PublicKnown && !session.GuardIdentifiedTitan,
            _ => false
        };

        private bool Contains(Vector3 point)
        {
            // The authored area is an XZ footprint. Surface height comes from the loaded field.
            float x = point.x - areaCenter.x, z = point.z - areaCenter.z;
            return x * x + z * z <= areaRadius * areaRadius;
        }
    }
}
