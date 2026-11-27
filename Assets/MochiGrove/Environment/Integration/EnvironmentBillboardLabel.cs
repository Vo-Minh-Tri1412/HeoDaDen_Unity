using UnityEngine;

namespace MochiGrove.Environment.Integration
{
    public sealed class EnvironmentBillboardLabel : MonoBehaviour
    {
        [SerializeField] private Camera view;
        private void LateUpdate() { if (view != null) transform.rotation = view.transform.rotation; }
    }
}
