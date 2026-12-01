using System;
namespace MochiGrove.TitanMission.Runtime
{
    [Flags]
    public enum MissionLesson { None = 0, Freeze = 1, Warm = 2, Cook = 4, Cover = 8, Library = 16, All = 31 }
}
