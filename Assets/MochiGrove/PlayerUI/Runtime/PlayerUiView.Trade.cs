using System.Collections.Generic;
using System;
using MochiGrove.Gameplay.Runtime.Localization;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MochiGrove.PlayerUI
{
    public sealed partial class PlayerUiView
    {
        private RectTransform _trade;

        public void ShowTrade(IReadOnlyList<PlayerTradeRow> rows, Action close)
        {
            HideTrade();
            var center = PlayerUiLayout.Dock(transform, "Trade", Vector2.one * .5f, Vector2.zero, 500, 140 + rows.Count * 43);
            _trade = center;
            var card = _layout.Frame(center, "TradeCard", 0, 0, 500, center.rect.height, true);
            card.raycastTarget = true;
            _layout.Label(card.transform, "Title", GameStrings.Get("trade.title"), 22, 10, 454, 41, 26, bold: true);
            var closeButton = _layout.Button(card.transform, "Close", GameStrings.Get("trade.close"), 332, center.rect.height - 53, 145, 32, close);
            PlayerUiControl first = closeButton;
            if (rows.Count == 0)
                _layout.Label(card.transform, "Status", GameStrings.Get("trade.no_items"), 22, 60, 454, 30, 17);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var button = _layout.Button(card.transform, $"Offer {i + 1}", row.Label, 22, 58 + i * 43, 454, 35, row.Select);
                if (i == 0) first = button;
            }
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        public void HideTrade()
        {
            if (!_trade) return;
            ClearFocus(_trade);
            _trade.gameObject.SetActive(false);
            Destroy(_trade.gameObject);
            _trade = null;
        }
    }
}
