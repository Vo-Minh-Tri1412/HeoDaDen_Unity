using MochiGrove.Gameplay.Runtime.Input;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode
{
    public sealed class MemoryCursorBackend : ICursorBackend
    {
        public CursorLockMode Lock { get; set; } = CursorLockMode.Confined;
        public bool Visible { get; set; } = true;
    }
}
