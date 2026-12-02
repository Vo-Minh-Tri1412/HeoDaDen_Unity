using System;
using UnityEngine;

namespace MochiGrove.Gameplay.Runtime.Feedback
{
    /// <summary>One main-thread presentation stream per sandbox. Subscribers cannot reject gameplay outcomes.</summary>
    public sealed class CombatFeedbackBus
    {
        private Action<CombatFeedbackEvent> subscribers;
        private Action<CombatFeedbackEvent>[] listeners = Array.Empty<Action<CombatFeedbackEvent>>();

        public void Publish(CombatFeedbackEvent feedback)
        {
            foreach (var listener in listeners)
            {
                try { listener(feedback); }
                catch (Exception error) { Debug.LogException(error); }
            }
        }

        public event Action<CombatFeedbackEvent> Received
        {
            add { subscribers += value; RefreshListeners(); }
            remove { subscribers -= value; RefreshListeners(); }
        }

        private void RefreshListeners()
        {
            var snapshot = subscribers?.GetInvocationList();
            if (snapshot == null)
            {
                listeners = Array.Empty<Action<CombatFeedbackEvent>>();
                return;
            }
            var next = new Action<CombatFeedbackEvent>[snapshot.Length];
            for (int i = 0; i < next.Length; i++)
                next[i] = (Action<CombatFeedbackEvent>)snapshot[i];
            listeners = next;
        }
    }
}
