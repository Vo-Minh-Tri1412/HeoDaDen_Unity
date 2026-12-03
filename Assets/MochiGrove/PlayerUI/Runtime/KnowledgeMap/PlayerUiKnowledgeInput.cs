using System;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using UnityEngine.InputSystem;

namespace MochiGrove.PlayerUI
{
    /// <summary>Subscribes to the host's live (possibly rebound) asset. The host owns enabling its maps.</summary>
    internal sealed class PlayerUiKnowledgeInput : IDisposable
    {
        private readonly InputAction map, acting;
        private readonly Action toggleMap;
        private readonly Action<string> toggleActing;

        internal PlayerUiKnowledgeInput(InputActionAsset asset, string mapActionPath, string actingActionPath,
            Action toggleMap, Action<string> toggleActing)
        {
            if (asset == null) throw new ArgumentNullException(nameof(asset));
            map = asset.FindAction(mapActionPath, true);
            acting = asset.FindAction(actingActionPath, true);
            if (map == acting || map.type != InputActionType.Button || acting.type != InputActionType.Button ||
                acting.name != PlayerActing.OpenActionName)
                throw new ArgumentException("World map and ActingPalette require separate button actions.");
            this.toggleMap = toggleMap ?? throw new ArgumentNullException(nameof(toggleMap));
            this.toggleActing = toggleActing ?? throw new ArgumentNullException(nameof(toggleActing));
            map.performed += OnMap;
            acting.performed += OnActing;
        }

        private void OnMap(InputAction.CallbackContext context)
        {
            if (Allowed(context)) toggleMap();
        }

        private void OnActing(InputAction.CallbackContext context)
        {
            if (Allowed(context)) toggleActing(context.control.path);
        }

        private static bool Allowed(InputAction.CallbackContext context)
        {
            if (!PlayerActing.CanBindControl(context.control?.path)) return false;
            var bindings = context.action.bindings;
            // The callback reports a control, so check composite groups that could have used it.
            for (int i = 0; i < bindings.Count; i++)
            {
                if (!bindings[i].isComposite) continue;
                bool matches = false, hasTab = false;
                for (int part = i + 1; part < bindings.Count && bindings[part].isPartOfComposite; part++)
                {
                    string path = bindings[part].effectivePath;
                    if (string.IsNullOrEmpty(path)) continue;
                    matches |= InputControlPath.Matches(path, context.control);
                    hasTab |= !PlayerActing.CanBindControl(path);
                }
                if (matches && hasTab) return false;
            }
            return true;
        }

        public void Dispose()
        {
            map.performed -= OnMap;
            acting.performed -= OnActing;
        }
    }
}
