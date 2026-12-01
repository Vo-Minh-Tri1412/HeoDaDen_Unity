using UnityEngine;

namespace MochiGrove.Rpg.Runtime
{
    [CreateAssetMenu(menuName = "MochiGrove/RPG/Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string stableId;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField, Min(1)] private int stackLimit = 1;

        public string Id => stableId;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public int StackLimit => stackLimit;
    }
}
