using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.PlayerFoundation.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/Player Foundation/Item")]
    public sealed class FoundationItem : ScriptableObject
    {
        [SerializeField] private string id, displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private ItemKind kind;
        [SerializeField] private EquipmentSlot slot;
        [SerializeField, Min(1)] private int stackLimit = 1;
        [SerializeField] private float attack, defense, maxHealth, maxMana, moveSpeed;
        [SerializeField] private float hunger, thirst, warmth, health;
        [SerializeField] private GameObject attachment;

        public string Id => id;
        public ItemKind Kind => kind;
        public EquipmentSlot Slot => slot;
        public int StackLimit => stackLimit;
        public float Hunger => hunger;
        public float Thirst => thirst;
        public float Warmth => warmth;
        public float Health => health;
        public GameObject Attachment => attachment;
        public PlayerStats Modifiers => new PlayerStats(attack, defense, maxHealth, maxMana, moveSpeed);
        public ItemView View(int quantity) => new ItemView(id, displayName, description, icon, quantity, kind, slot, Modifiers);
    }
}
