using System;

namespace MochiGrove.PlayerMap.Runtime
{
    [Flags]
    public enum MapFilter
    {
        None = 0,
        Settlements = 1 << 0,
        Landmarks = 1 << 1,
        RiversAndWater = 1 << 2,
        Regions = 1 << 3,
        All = Settlements | Landmarks | RiversAndWater | Regions
    }
}
