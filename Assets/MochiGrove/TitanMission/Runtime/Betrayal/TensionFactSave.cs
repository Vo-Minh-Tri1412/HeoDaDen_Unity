using System;

namespace MochiGrove.TitanMission.Runtime.Betrayal
{
    [Serializable]
    public sealed class TensionFactSave
    {
        public string id, rankId;
        public TensionFactKind kind;
        public float damage;
        public int people;
        public long tick;

        internal TensionFactSave Copy() => (TensionFactSave)MemberwiseClone();
    }
}
