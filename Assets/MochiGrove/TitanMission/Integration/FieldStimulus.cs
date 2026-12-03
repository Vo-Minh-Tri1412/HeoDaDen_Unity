using System;
using System.Collections.Generic;
using MochiGrove.Agents.Runtime;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    internal static class FieldStimulus
    {
        internal static bool TryStrongest(MissionSession session, MissionField field, Vector3 listener,
            LayerMask blockers, Predicate<AgentTrace> accepts, List<AgentTrace> readings, out AgentTrace selected)
        {
            selected = default;
            float best = 0;
            readings.Clear();
            session.TraceField.Collect(new AgentTraceQuery(new AgentWorldPoint(session.TraceRegion, listener), float.MaxValue,
                StimulusChannel.Sight | StimulusChannel.Hearing | StimulusChannel.Scent, session.TraceTick, 64), readings);
            foreach (var trace in readings)
            {
                if (!Enum.TryParse<MissionClue>(trace.KindId, out var kind) || !accepts(trace)) continue;
                bool scent = kind == MissionClue.Scent;
                bool sound = kind == MissionClue.Sound;
                bool dark = kind == MissionClue.Darkness;
                Vector3 position = trace.Location.Position;
                float nominal = trace.RangeMeters;
                if (!scent && !sound && !dark)
                    nominal *= session.LocalVisibility(position) * (field != null ? field.VisibilityAt(position) : 1);
                if (session.Expedition == null) nominal *= 1 - trace.Cover01;
                if (nominal <= 0) continue;

                Vector3 source = position + Vector3.up * .35f;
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
                selected = trace;
            }
            return selected.TraceId != null;
        }
    }
}
