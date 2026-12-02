using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Feedback
{
    public readonly struct CombatFeedbackEvent
    {
        public FeedbackKind Kind { get; }
        public Vector3 Point { get; }
        public Vector3 Normal { get; }
        public float Damage { get; }
        public string ElementId { get; }
        public bool IsKill { get; }
        public bool Heavy { get; }
        public bool IsEvaded => Kind == FeedbackKind.Evaded;
        public FeedbackDelivery Delivery { get; }
        public string CueId { get; }
        public Collider Collider { get; }
        public float Radius { get; }
        public float Intensity { get; }

        public CombatFeedbackEvent(FeedbackKind kind, Vector3 point = default, Vector3 normal = default,
            float damage = 0, string elementId = null, bool isKill = false, bool heavy = false,
            FeedbackDelivery delivery = FeedbackDelivery.None, string cueId = null,
            Collider collider = null, float radius = 0, float intensity = 1)
        {
            Kind = kind;
            Point = point;
            Normal = normal;
            Damage = damage;
            ElementId = elementId;
            IsKill = isKill;
            Heavy = heavy;
            Delivery = delivery;
            CueId = cueId;
            Collider = collider;
            Radius = radius;
            Intensity = intensity;
        }
    }
}
