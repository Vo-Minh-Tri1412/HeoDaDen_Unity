using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal static class FieldStimulus
    {
        internal static MissionSignal Strongest(MissionSession session, MissionField field, Vector3 listener,
            LayerMask blockers, Predicate<MissionSignal> accepts, List<MissionSignal> readings)
        {
            MissionSignal selected = null;
            float best = 0;
            double now = session.Data.clock;
            readings.Clear();
            session.CollectTraces(listener, float.MaxValue, StimulusChannel.Sight | StimulusChannel.Hearing | StimulusChannel.Scent, readings);
            foreach (var signal in readings)
            {
                if (signal.expires <= now || !accepts(signal)) continue;
                bool scent = signal.kind == MissionClue.Scent;
                bool sound = signal.kind == MissionClue.Sound;
                bool dark = signal.kind == MissionClue.Darkness; // the darkness itself is what looks wrong
                float nominal = signal.range;
                if (!scent && !sound && !dark)
                    nominal *= session.LocalVisibility(signal.position) * (field != null ? field.VisibilityAt(signal.position) : 1);
                if (session.Expedition == null && signal.covered) nominal *= .18f;
                if (nominal <= 0) continue;

                Vector3 source = signal.position + Vector3.up * .35f;
                float distance = Vector3.Distance(source, listener);
                if (distance > nominal) continue;
                if (!scent && (field != null ? !field.IsUnoccluded(listener, source, blockers) :
                    Physics.Linecast(listener, source, blockers, QueryTriggerInteraction.Ignore)))
                {
                    if (!sound) continue;
                    nominal *= .45f;
                }
                float strength = 1 - distance / nominal;
                if (strength <= best) continue;
                best = strength;
                selected = signal;
            }
            return selected;
        }
    }
}
