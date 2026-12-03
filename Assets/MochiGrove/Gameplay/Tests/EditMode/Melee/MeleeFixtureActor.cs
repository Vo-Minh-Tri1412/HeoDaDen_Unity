using System;
using System.Collections.Generic;
using UnityEngine;

namespace MochiGrove.Gameplay.Tests.EditMode.Melee
{
    internal sealed class MeleeFixtureActor
    {
        internal long Revision = 1;
        internal float Hp = 100, Condition = 1, Support = 1, FunctionalSupport = 1, Load, Stance = 1;
        internal bool Exact = true, GripUsable = true, Grounded = true, CanAct = true, Held, Holding, LoadLegal = true;
        internal bool LostSupport, Subduable = true;
        internal bool FreeMovement = true;
        internal Guid Grip;
        internal Vector3 Position;
        internal readonly List<(Guid, string, int)> Coverage = new();
    }
}
