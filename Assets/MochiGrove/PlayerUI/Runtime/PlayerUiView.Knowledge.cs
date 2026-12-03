using System;
using System.Collections.Generic;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using UnityEngine;

namespace MochiGrove.PlayerUI
{
    public sealed partial class PlayerUiView
    {
        private RectTransform _knowledgeOverlay;
        private PlayerActing _acting;
        private PlayerUiActingPalette _actingPalette;
        private PlayerUiCornerNotices _cornerNotices;
        private CornerNotifications _noticeSource;
        private Func<long> _knowledgeTick;
        private Action _renderKnowledge;

        public bool KnowledgeBlocksMapShortcuts => _map?.Knowledge?.BlocksMapShortcuts == true;
        public bool ConsumeKnowledgeCancel() => _map?.Knowledge?.CloseLetter() == true;

        public void BindKnowledge(PlayerKnowledgeMap knowledge, ScoutOrbMap orbs, CornerNotifications notices,
            PlayerActing acting, Func<long> tick, Func<int> minute,
            IReadOnlyDictionary<string, KnowledgeSightSample> sight, IReadOnlyList<ScoutOrbPacket> packets,
            Func<string, Vector3, Vector2?> toUv, Func<long, string> timestamp,
            Func<string, (string TitleKey, string BodyKey)> letter, Func<bool> canAct)
        {
            UnbindKnowledge();
            _knowledgeTick = tick;
            _noticeSource = notices;
            _acting = acting;
            _map.BindKnowledge(knowledge, orbs, toUv, timestamp, id =>
            {
                var (title, body) = letter(id);
                return body == null ? null : new PlayerUiOrbLetter(title, body);
            });
            _renderKnowledge = () =>
            {
                _map.Knowledge.Render(tick(), minute(), sight, packets);
                _map.RefreshKnowledgeLayer();
            };
            _actingPalette = new PlayerUiActingPalette(_layout, _knowledgeOverlay, acting, tick, canAct);
            RefreshKnowledge(_active);
        }

        public void ToggleActing(string controlPath) => _actingPalette?.Toggle(controlPath);
        public bool CloseActing() => _actingPalette?.Close() == true;

        private void RefreshKnowledge(PlayerUiScreen screen)
        {
            if (_renderKnowledge == null) return;
            _map.Knowledge.SetVisible(screen == PlayerUiScreen.WorldMap);
            if (screen == PlayerUiScreen.WorldMap) _renderKnowledge();
            if (screen == PlayerUiScreen.Hud) _cornerNotices.Render(_noticeSource, _knowledgeTick());
            else _cornerNotices.Clear();
        }

        private void UnbindKnowledge()
        {
            _renderKnowledge = null;
            _noticeSource = null;
            _knowledgeTick = null;
            _map?.ClearKnowledge();
            _actingPalette?.Dispose();
            _actingPalette = null;
            _acting = null;
            _cornerNotices?.Clear();
        }
    }
}
