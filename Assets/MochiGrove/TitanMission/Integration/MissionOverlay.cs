using System.Linq;
using MochiGrove.Gameplay.Runtime.Abilities;
using MochiGrove.Gameplay.Runtime.Interaction;
using MochiGrove.Gameplay.Runtime.Trajectory;
using MochiGrove.TitanMission.Runtime;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class MissionOverlay : MonoBehaviour
    {
        [SerializeField] private TitanMissionHost host;
        private GUIStyle label, title, wrap;
        private GUIStyle drawingLabel;
        private uint drawingFeedbackVersion;
        private double drawingFeedbackUntil;

        private void OnGUI()
        {
            float scale = Mathf.Min(Screen.width / 1360f, Screen.height / 760f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1360 * scale) * .5f, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 17 };
            title ??= new GUIStyle(label) { fontSize = 25, fontStyle = FontStyle.Bold };
            wrap ??= new GUIStyle(label) { wordWrap = true };
            if (!host.Ready)
            {
                GUI.Box(new Rect(24, 24, 930, 110), "");
                GUI.Label(new Rect(42, 40, 850, 80), "The Blue · " + host.Message, wrap);
                return;
            }
            var session = host.Session;
            var state = session.Data;
            var vitals = host.Vitals;
            var drawing = host.Actor.Interaction as DrawnAbilityInteraction;
            bool capturing = drawing != null && drawing.IsCapturing;
            Box(24, 20, 765, 164);
            GUI.Label(new Rect(40, 26, 700, 36), "HEODADEN · THE BLUE", title);
            Text(40, 62, 730, Goal(session, host.Field));
            Text(40, 93, 730, $"HP {vitals.Health:0}   MP {host.Actor.Mana:0}   Hunger {vitals.Hunger:0}   Thirst {vitals.Thirst:0}   Warmth {vitals.Warmth:0}   Rest {vitals.Rest:0}");
            Text(40, 124, 730, $"Groups seen {session.SeenGroups} · Reported {session.ReportedGroups} · Guards fallen {session.Deaths}");
            Text(40, 153, 730, $"Public awareness {(session.PublicKnown ? "known" : "insufficient")}     Full search {(session.SearchActive ? "active" : "inactive")}");
            if (host.Message.Length > 0)
            {
                Box(24, 196, 660, 74);
                GUI.Label(new Rect(40, 205, 630, 65), host.Message, wrap);
            }
            var nearby = host.NearestSite;
            if (nearby && !capturing)
            {
                Box(24, 593, 650, 97);
                Text(40, 603, 610, "E · " + nearby.Title);
                GUI.Label(new Rect(40, 631, 612, 56), nearby.Description, wrap);
            }
            if (host.IsPaused) Text(820, 27, 495, "Paused · Esc to resume");
            if (!capturing && !host.MapOpen && !host.InventoryOpen && !host.IsPaused)
                WorldLabels(session);
            if (host.Pending != null && !host.Field)
            {
                Box(819, 40, 514, 104);
                Text(833, 49, 480, "A guard has spotted The Blue.");
                GUI.Label(new Rect(833, 77, 480, 65), "Approach · 1 Confront / 2 Spare guard", wrap);
            }
            if (host.Field)
            {
                Text(827, 24, 505, host.Pending != null ? "Guard spotted · waiting to escape/report" :
                    (session.PublicKnown || session.SearchActive ? "Route outcome recorded · F5 save" : "v004 Route · M view route"));
                MissionSite nearest = null;
                float distance = float.PositiveInfinity;
                foreach (var site in host.Sites)
                {
                    if (site.Kind != MissionSiteKind.Egg) continue;
                    float candidate = (site.transform.position - host.Actor.transform.position).sqrMagnitude;
                    if (candidate >= distance) continue;
                    nearest = site;
                    distance = candidate;
                }
                if (nearest) Text(827, 54, 510, $"{nearest.Title} · {Mathf.Sqrt(distance):0} m");
            }
            if (!capturing && host.MarketOpen && nearby && nearby.Kind == MissionSiteKind.Market)
                Text(40, 566, 780, "1 Warm  ·  2 Cook & Eat  ·  3 Freeze water");
            if (host.MapOpen) DrawMap(session);
            else if (host.InventoryOpen) DrawInventory();
            else if (host.CargoOpen) DrawCargo();
            if (!capturing && session.IsField && session.Expedition != null)
            {
                Text(828, 612, 500, $"Backpack: {BackpackLabel(host.Backpack)} · 4 Eat cooked meat");
                if (host.NearHorse)
                    Text(828, 640, 500, "H Mount/Dismount · B Store/Take pack · O Horse cargo");
                Text(828, 668, 500, "Hunt wildlife and press E nearby to loot.");
            }
            Box(24, 716, 1310, 36);
            Text(39, 719, 1280, "WASD Move   Shift Sprint   E Interact   F Scout   M Map   I Bag   LMB Attack   RMB + Q Draw Spell   F5 Save");
            if (Event.current.type == EventType.Repaint && !host.IsPaused && !host.MapOpen && !host.InventoryOpen && !host.CargoOpen &&
                drawing != null)
                DrawSpellFeedback(drawing, scale);
        }

        private void DrawSpellFeedback(DrawnAbilityInteraction drawing, float scale)
        {
            double now = Time.unscaledTimeAsDouble;
            if (drawingFeedbackVersion != drawing.FeedbackVersion)
            {
                drawingFeedbackVersion = drawing.FeedbackVersion;
                drawingFeedbackUntil = !drawing.IsCapturing && drawing.LastFailure != AbilityFailure.None ? now + 1.6 : 0;
            }
            bool aiming = host.View.IsAiming;
            bool showFailure = now < drawingFeedbackUntil;
            if (!drawing.IsCapturing && !aiming && !showFailure) return;
            var error = drawing.LastTrajectoryError;
            bool valid = drawing.IsCapturing && error == TrajectoryError.None;
            var ink = (aiming && !drawing.IsCapturing && !showFailure) || (valid && !drawing.PreviewHasContact)
                ? new Color(.57f, .92f, 1) : new Color(1, .77f, .44f);
            string cue = drawing.IsCapturing ? error switch
            {
                TrajectoryError.None => drawing.PreviewHasContact ? "Contact ready · Release Q to cast" : "Release Q to cast",
                TrajectoryError.StrokeTooShort => "Drag mouse to draw trajectory",
                _ => StrokeFeedback(error)
            } : showFailure ? drawing.LastFailure switch
            {
                AbilityFailure.None => null,
                AbilityFailure.InvalidTrajectory => StrokeFeedback(error),
                AbilityFailure.InsufficientMana => "Insufficient mana",
                AbilityFailure.Cooldown => "Spell on cooldown",
                AbilityFailure.TimedOut => "Draw timed out",
                AbilityFailure.Cancelled => "Stroke cancelled",
                AbilityFailure.SpawnBlocked => "Obstacle in front",
                _ => "Cannot cast spell"
            } : "Hold Q and drag mouse to draw";
            if (cue == null) return;

            Matrix4x4 previous = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            Rect viewport = host.View.Camera.pixelRect;
            var panel = new Rect(viewport.center.x - 184 * scale, 551 * scale, 368 * scale, 35 * scale);
            drawingLabel ??= new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            drawingLabel.fontSize = Mathf.Max(12, Mathf.RoundToInt(17 * scale));
            Fill(panel, new Color(.035f, .065f, .12f, .90f));
            if (drawing.IsCapturing)
            {
                Vector2 cursor = DrawingPoint(viewport, drawing.Cursor);
                if (!valid)
                {
                    Color trace = new Color(ink.r, ink.g, ink.b, .45f);
                    for (int i = 1; i < drawing.Stroke.Count; i++)
                        Trace(DrawingPoint(viewport, drawing.Stroke[i - 1]), DrawingPoint(viewport, drawing.Stroke[i]), 2 * scale, trace);
                }
                DrawPointer(cursor, valid ? 7 * scale : 5 * scale, ink);
                Fill(new Rect(panel.x, panel.yMax, panel.width, 3 * scale), new Color(.035f, .065f, .12f, .90f));
                Fill(new Rect(panel.x, panel.yMax, panel.width * drawing.RemainingFraction, 3 * scale), ink);
            }
            else if (aiming)
                DrawPointer(DrawingPoint(viewport, Vector2.one * .5f), 3 * scale, ink);
            GUI.color = ink;
            GUI.Label(panel, cue, drawingLabel);
            GUI.color = previousColor;
            GUI.matrix = previous;
        }

        private static string StrokeFeedback(TrajectoryError error) => error switch
        {
            TrajectoryError.StrokeTooShort => "Stroke too short · Drag further",
            TrajectoryError.OutsideRange => "Out of range · Draw closer to center",
            TrajectoryError.BehindCamera => "End point too close · Aim further",
            TrajectoryError.ExcessiveCurvature => "Too sharp · Draw a smoother curve",
            TrajectoryError.PathTooLong or TrajectoryError.RawPointLimit or TrajectoryError.WorldPointLimit => "Path too long · Draw shorter",
            _ => "Invalid stroke"
        };

        private static Vector2 DrawingPoint(Rect viewport, Vector2 point) =>
            new Vector2(viewport.x + point.x * viewport.width, Screen.height - viewport.y - point.y * viewport.height);

        private static void DrawPointer(Vector2 center, float size, Color ink)
        {
            GUIUtility.RotateAroundPivot(45, center);
            Fill(new Rect(center.x - size - 2, center.y - size - 2, 2 * size + 4, 2 * size + 4), new Color(.02f, .04f, .08f, .92f));
            Fill(new Rect(center.x - size, center.y - size, 2 * size, 2 * size), ink);
            GUI.matrix = Matrix4x4.identity;
        }

        private static void Trace(Vector2 from, Vector2 to, float thickness, Color color)
        {
            Vector2 delta = to - from;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
            Fill(new Rect(from.x, from.y - thickness * .5f, delta.magnitude, thickness), color);
            GUI.matrix = Matrix4x4.identity;
        }

        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        private void DrawMap(MissionSession session)
        {
            var state = session.Data;
            Box(820, 154, 513, 450);
            Text(837, 163, 470, "Route log · time since leaving hub");
            const float y = 220;
            GUI.Box(new Rect(858, y, 424, 24), "");
            Text(846, y - 27, 480, host.Field ? "Snow                        Riverbank                        Plains" :
                "Snow                          Plains                            Wall");
            Marker(host.Actor.transform.position, y, "+");
            if (state.lastObservedAt >= 0)
                Marker(state.lastObserved, y + 22, "◉");
            string target = state.stage < MissionStage.Campaign ? "Scout trial beacon" : "Last Titan sighting";
            Text(837, 278, 480, state.lastObservedAt >= 0
                ? $"{target} · z {state.lastObserved.z:0} m · at {state.lastObservedAt:0.0} s"
                : target + " · Unknown");
            var clues = state.clues.Where(c => !c.covered &&
                Vector3.Distance(host.Actor.transform.position, c.position) <= session.Tuning.scoutRange *
                    (c.kind == MissionClue.Scent ? 1 : session.LocalVisibility(c.position))).ToArray();
            Text(837, 309, 480, clues.Length > 0 ? "Nearby traces · " +
                string.Join(", ", clues.Select(c => MissionWitnessView.ClueLabel(c.kind)).Distinct()) : "Nearby traces · None");
            if (!state.knowsSchedules) Text(837, 342, 470, "City patrol schedule · Unknown");
            else
            {
                Text(837, 340, 470, "Source                          Departs · Expected Return");
                int row = 0;
                foreach (var entry in session.Tuning.witnesses)
                    if (entry.role != WitnessRole.WallPublic && row < 9)
                        Text(837, 367 + row++ * 24, 477, $"{entry.label}     {entry.departure:0}s → {entry.departure + entry.fieldDuration + entry.transit * 2:0}s");
            }
        }

        private void DrawInventory()
        {
            Box(819, 210, 514, 320);
            Text(836, 222, 478, "Personal Bag · Wearing Backpack");
            int row = 0;
            foreach (var item in host.Inventory) Text(836, 254 + row++ * 25, 470, item.Key + "  ×" + item.Value);
        }

        private void DrawCargo()
        {
            Box(819, 210, 514, 320);
            Text(836, 222, 478, "Horse Cargo · J Store hide · K Take hide");
            int row = 0;
            foreach (var item in host.Cargo) Text(836, 254 + row++ * 25, 470, item.id + "  ×" + item.quantity);
            if (row == 0) Text(836, 254, 470, "Cargo is empty.");
        }

        private static string BackpackLabel(BackpackLocation location) => location switch
        {
            BackpackLocation.Mount => "on mount",
            BackpackLocation.Camp => "at camp",
            _ => "equipped"
        };

        private void WorldLabels(MissionSession mission)
        {
            var camera = host.View.Camera;
            foreach (var site in host.Sites)
            {
                Vector3 position = site.transform.position;
                if ((position.z >= 0) != (mission.Data.stage >= MissionStage.Campaign) ||
                    Vector3.Distance(host.Actor.transform.position, position) > 18) continue;
                Vector3 point = camera.WorldToViewportPoint(position + Vector3.up * 1.45f);
                if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < .20f || point.y > .72f) continue;
                float x = point.x * 1360 - 90, y = (1 - point.y) * 760;
                Box(x, y, 185, 27);
                Text(x + 6, y, 173, site.Title);
            }
        }

        private static string Goal(MissionSession session, bool field) => session.Data.stage switch
        {
            MissionStage.Hub => $"Learn the three stations then meet Tabby   {Lesson(session, MissionLesson.Freeze | MissionLesson.Warm | MissionLesson.Cook, "Market")}   {Lesson(session, MissionLesson.Cover, "Neon")}   {Lesson(session, MissionLesson.Library, "Library")}",
            MissionStage.ScoutTrial => "Look at the blue beacon, press F to scout, open M then speak to Tabby.",
            MissionStage.Preparation => "Visit the briefing table and press E to read each message, then head to the snowfield.",
            MissionStage.Campaign => field ? "Hide the egg and step back. Pick the ice bridge or bypass, then follow the messenger." :
                "Advance through egg stashes. Observe from afar. Freeze a path across the river.",
            MissionStage.Duel => $"Duel Tabby · Opponent HP {session.Data.tabbyHp:0} · attack or draw spells",
            MissionStage.Respawn => "Defeated by Tabby · press E to revive and retry",
            MissionStage.ReturnToKingdom => "Return to Outer Gate · E to rally the kingdom. Lure The Blue to the intercept zone.",
            MissionStage.Intercept => $"Intercept The Blue · Titan HP {session.Data.titanHp:0} · Kingdom forces assisting",
            _ => "Recorded intercept outcome and summon spell reward. Demo scope complete."
        };

        private static string Lesson(MissionSession session, MissionLesson lesson, string name) =>
            (session.Data.lessons & lesson) == lesson ? "✓ " + name : "□ " + name;
        private static void Box(float x, float y, float width, float height) => GUI.Box(new Rect(x, y, width, height), "");
        private void Text(float x, float y, float width, string text) => GUI.Label(new Rect(x, y, width, 29), text, label);
        private void Marker(Vector3 position, float y, string glyph)
        {
            float along = host.Field ? host.Field.Progress(position) : Mathf.InverseLerp(0, 140, position.z);
            Text(860 + along * 404, y - 3, 28, glyph);
        }
    }
}
