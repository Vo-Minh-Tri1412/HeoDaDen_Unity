using UnityEngine;

namespace MochiGrove.PlayerAvatar.Runtime
{
    [DisallowMultipleComponent]
    public sealed class PlayerBackpackView : MonoBehaviour
    {
        [SerializeField] private GameObject backpack;

        public void SetWorn(bool worn)
        {
            if (backpack.activeSelf != worn)
                backpack.SetActive(worn);
        }
    }
}
