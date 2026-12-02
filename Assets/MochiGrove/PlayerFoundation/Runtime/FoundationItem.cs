using MochiGrove.PlayerFoundation.Contracts;
using MochiGrove.Inventory;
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
        [Tooltip("Inventory footprint in grid cells. Bulky items cover the whole 2x2 body grid.")]
        [SerializeField, Range(1, 8)] private int width = 1, height = 1;
        [Tooltip("Mass of one unit in kilograms (carry load).")]
        [SerializeField, Min(0)] private float mass = .5f;
        [SerializeField] private float attack, defense, maxHealth, maxMana, moveSpeed;
        [Tooltip("Cold protection, separate from damage defense.")]
        [SerializeField, Min(0)] private float insulation;
        [SerializeField] private float hunger, thirst, warmth, health;
        [SerializeField] private GameObject attachment;

        public string Id => id;
        public ItemKind Kind => kind;
        public EquipmentSlot Slot => slot;
        public int StackLimit => stackLimit;
        public ItemSpec Spec => new ItemSpec(id, width, height, stackLimit, mass);
        public float Hunger => hunger;
        public float Thirst => thirst;
        public float Warmth => warmth;
        public float Health => health;
        public GameObject Attachment => attachment;
        public PlayerStats Modifiers => new PlayerStats(attack, defense, maxHealth, maxMana, moveSpeed, insulation);
        public ItemView View(int quantity) => new ItemView(id, displayName, description, icon, quantity, kind, slot, Modifiers);
    }
}
