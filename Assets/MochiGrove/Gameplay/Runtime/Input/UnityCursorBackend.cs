using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Input
{
    public sealed class UnityCursorBackend : ICursorBackend
    {
        public CursorLockMode Lock { get => Cursor.lockState; set => Cursor.lockState = value; }
        public bool Visible { get => Cursor.visible; set => Cursor.visible = value; }
    }
}
