using MochiGrove.Rpg.Runtime;
using UnityEngine;

namespace MochiGrove.Rpg.Unity
{
    [DisallowMultipleComponent]
    public sealed class ItemPickup : MonoBehaviour
    {
        [SerializeField] private string sourceId;
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int quantity = 1;
        [SerializeField] private GameObject presentation;
        public string SourceId => sourceId;
        public ItemDefinition Item => item;
        public int Quantity => quantity;
        public GameObject Presentation => presentation;

        public GrantResult Collect(PlayerProfile profile)
        {
            var result = profile.TryGrant(new GrantItem(sourceId, item != null ? item.Id : null, quantity));
            Refresh(profile);
            return result;
        }

        public void Refresh(PlayerProfile profile) => presentation.SetActive(!profile.HasCollected(sourceId));
    }
}
