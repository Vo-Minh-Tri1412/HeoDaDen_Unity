using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Input
{
    public interface ICursorBackend
    {
        CursorLockMode Lock { get; set; }
        bool Visible { get; set; }
    }
}
