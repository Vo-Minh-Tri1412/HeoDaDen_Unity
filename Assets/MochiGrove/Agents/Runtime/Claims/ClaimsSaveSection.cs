using System;

namespace MochiGrove.Agents.Runtime.Claims
{
    [Serializable]
    public sealed class ClaimsSaveSection
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public string attempt;
        public ClaimSave[] claims;
    }
}
