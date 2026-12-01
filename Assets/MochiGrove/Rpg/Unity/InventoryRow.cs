using MochiGrove.Rpg.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace MochiGrove.Rpg.Unity
{
    public sealed class InventoryRow : MonoBehaviour
    {
        [SerializeField] private Text nameAndCount, description;
        [SerializeField] private Image icon;

        public void Show(ItemDefinition item, int count)
        {
            nameAndCount.text = item.DisplayName + "   ×" + count;
            description.text = item.Description;
            icon.sprite = item.Icon;
            icon.enabled = item.Icon != null;
            gameObject.SetActive(true);
        }
    }
}
