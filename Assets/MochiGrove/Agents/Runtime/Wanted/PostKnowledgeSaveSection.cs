using System;

namespace MochiGrove.Agents.Runtime.Wanted
{
    [Serializable]
    public sealed class PostKnowledgeSaveSection
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public PostIntel[] facts;
    }
}
