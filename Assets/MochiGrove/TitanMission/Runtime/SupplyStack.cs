using System;
namespace MochiGrove.TitanMission.Runtime
{
    [Serializable]
    public struct SupplyStack
    {
        public string id;
        public int quantity;
        public SupplyStack(string id, int quantity) { this.id = id; this.quantity = quantity; }
    }
}
