using System;

namespace MochiGrove.PlayerUI
{
    public readonly struct PlayerTradeRow
    {
        public string Label { get; }
        public Action Select { get; }

        public PlayerTradeRow(string label, Action select)
        {
            Label = label;
            Select = select;
        }
    }
}
