using System;
using System.Globalization;
using MochiGrove.Gameplay.Runtime.Localization;
using MochiGrove.PlayerMap.Runtime;
using MochiGrove.PlayerMap.Runtime.Knowledge;
using UnityEngine;

namespace MochiGrove.PlayerUI
{
    public static class PlayerUiKnowledgePresentation
    {
        public static Color32 AffiliationColor(MapAffiliation affiliation) => affiliation switch
        {
            MapAffiliation.Self => new Color32(255, 255, 255, 255),
            MapAffiliation.Ally => new Color32(103, 177, 255, 255),
            MapAffiliation.Civilian => new Color32(112, 229, 144, 255),
            MapAffiliation.Guard => new Color32(255, 100, 113, 255),
            MapAffiliation.Titan => new Color32(190, 129, 255, 255),
            MapAffiliation.Wildlife => new Color32(215, 166, 83, 255),
            _ => new Color32(185, 183, 195, 255)
        };

        public static float Opacity(in KnowledgeMapMarker marker) => marker.Freshness01;

        public static (float Ink, float Gap) StrokePattern(MapLineStyle style) => style switch
        {
            MapLineStyle.Dashed => (10, 7),
            MapLineStyle.Dotted => (2, 5),
            _ => (1, 0)
        };

        public static string IconSymbol(MapIcon icon) => icon switch
        {
            MapIcon.Person => "♟",
            MapIcon.Animal => "▲",
            MapIcon.Trace => "⋮",
            MapIcon.Signal => "✦",
            MapIcon.Area => "◎",
            MapIcon.Packet => "●",
            _ => "?"
        };

        public static string MarkerTooltip(in KnowledgeMapMarker marker)
        {
            string name = GameStrings.Get(marker.NameKey) + (marker.QuestionMark ? " ?" : "");
            long minutes = marker.AgeTicks / (60 * PlayerKnowledge.TicksPerSecond);
            bool seen = marker.Source is KnowledgeSource.Direct or KnowledgeSource.ScoutSensor or KnowledgeSource.DeliveredReport;
            string age = seen
                ? minutes == 0 ? Copy("seen_now", "Seen less than a minute ago") :
                    Copy("seen_minutes", "Seen {0} min ago", minutes)
                : minutes == 0 ? Copy("learned_now", "Learned less than a minute ago") :
                    Copy("learned_minutes", "Learned {0} min ago", minutes);
            string text = name + "\n" + SourceLabel(marker.Source) + " · " + age;
            if (marker.HoverWindow is KnownRoutineWindow window)
                text += "\n" + Copy("route_window", "Learned window {0}–{1}", Clock(window.StartMinute), Clock(window.EndMinute));
            if (marker.ArrivalTicksRemaining.HasValue)
                text += "\n" + Copy("eta", "ETA {0}", Remaining(marker.ArrivalTicksRemaining.Value));
            return text;
        }

        public static string PacketText(in ScoutOrbPacketView packet, Func<long, string> timestamp)
        {
            string status = packet.Status switch
            {
                ScoutOrbPacketStatus.InTransit when packet.RemainingTicks > 0 =>
                    Copy("orb_eta", "In transit · ETA {0}", Remaining(packet.RemainingTicks.Value)),
                ScoutOrbPacketStatus.InTransit when packet.RemainingTicks == 0 =>
                    Copy("orb_eta_elapsed", "In transit · ETA elapsed"),
                ScoutOrbPacketStatus.InTransit => Copy("orb_in_transit", "In transit · ETA unknown"),
                ScoutOrbPacketStatus.Delivered when packet.DeliveredTick.HasValue =>
                    Copy("orb_delivered_at", "Delivered · {0}", timestamp(packet.DeliveredTick.Value)),
                ScoutOrbPacketStatus.Delivered => Copy("orb_delivered", "Delivered"),
                _ => Copy("orb_lost", "Lost or intercepted")
            };
            return (packet.Outgoing ? Copy("orb_outgoing", "Outgoing orb") :
                Copy("orb_incoming", "Incoming orb")) + "\n" + status;
        }

        public static bool CanReadLetter(in ScoutOrbPacketView packet) =>
            packet.ReportId != null && packet.Status == ScoutOrbPacketStatus.Delivered && !packet.Outgoing;

        public static string JournalText(in KnowledgeEntry entry, string nameKey, Func<long, string> timestamp,
            string disclosedSourceName = null)
        {
            string name = GameStrings.Get(nameKey);
            string detail = GameStrings.Get(entry.DetailKey);
            string source = SourceLabel(entry.Source);
            if (!string.IsNullOrWhiteSpace(disclosedSourceName)) source += " · " + disclosedSourceName;
            return name + (detail.Length > 0 && detail != name ? "\n" + detail : "") + "\n" +
                Copy("journal_metadata", "{0} · Learned {1}", source, timestamp(entry.AcquiredTick));
        }

        internal static string SourceLabel(KnowledgeSource source) => source switch
        {
            KnowledgeSource.Direct => Copy("source_direct", "Direct sight"),
            KnowledgeSource.ScoutSensor => Copy("source_scout", "Scout orb"),
            KnowledgeSource.DeliveredReport => Copy("source_report", "Delivered report"),
            KnowledgeSource.LearnedRoutine => Copy("source_routine", "Learned routine"),
            KnowledgeSource.Rumour => Copy("source_rumour", "Rumour"),
            KnowledgeSource.Legacy => Copy("source_legacy", "Prior knowledge"),
            KnowledgeSource.Planned => Copy("source_planned", "Plan"),
            _ => Copy("unknown", "Unknown")
        };

        internal static string AffiliationLabel(MapAffiliation affiliation) => affiliation switch
        {
            MapAffiliation.Self => Copy("who_self", "Player"),
            MapAffiliation.Ally => Copy("who_ally", "Allies"),
            MapAffiliation.Civilian => Copy("who_civilian", "Civilians"),
            MapAffiliation.Guard => Copy("who_guard", "Guards"),
            MapAffiliation.Titan => Copy("who_titan", "The Blue / egg"),
            MapAffiliation.Wildlife => Copy("who_wildlife", "Wildlife"),
            _ => Copy("unknown", "Unknown")
        };

        internal static string Clock(int minute) => $"{minute / 60:00}:{minute % 60:00}";

        private static string Remaining(long ticks)
        {
            long seconds = (long)Math.Ceiling(ticks / (double)PlayerKnowledge.TicksPerSecond);
            return Copy("duration", "{0}:{1:00}", seconds / 60, seconds % 60);
        }

        // TODO(author): English UI defaults for the offline screen. The active string table takes precedence.
        internal static string Copy(string key, string english, params object[] args) =>
            GameStrings.Current.TryGet("ui.knowledge." + key, out _)
                ? GameStrings.Format("ui.knowledge." + key, args)
                : args.Length == 0 ? english : string.Format(CultureInfo.InvariantCulture, english, args);
    }
}
