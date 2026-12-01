using UnityEngine;

namespace MochiGrove.Rpg.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/RPG/Delivery Quest")]
    public sealed class DeliveryQuest : ScriptableObject
    {
        [SerializeField] private string stableId;
        [SerializeField] private string title;
        [SerializeField, TextArea] private string objective;
        [SerializeField] private ItemDefinition requiredItem;
        [SerializeField, Min(1)] private int quantity = 1;

        public string Id => stableId;
        public string Title => title;
        public string Objective => objective;
        public ItemDefinition RequiredItem => requiredItem;
        public int Quantity => quantity;
    }
}
