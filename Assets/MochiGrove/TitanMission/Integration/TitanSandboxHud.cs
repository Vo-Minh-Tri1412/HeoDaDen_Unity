using MochiGrove.Gameplay.Runtime.Actions;
using MochiGrove.PlayerFoundation.Contracts;
using UnityEngine;

namespace MochiGrove.TitanMission.Integration
{
    public sealed class TitanSandboxHud : MonoBehaviour
    {
        [SerializeField] private TitanMissionHost host;
        private GUIStyle text;
        private GUIStyle panelStyle;
        private Texture2D panelBg;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !host) return;
            EnsureStyles();
            if (!host.Ready)
            {
                Draw(new Rect(20, 20, 610, 58), string.IsNullOrEmpty(host.Message) ? "Loading v004 world..." : host.Message);
                return;
            }
            if (host.FoundationPanel != PlayerPanel.None) return;
            var sandbox = host.Sandbox;
            if (sandbox.Orb.Active)
            {
                Draw(new Rect(18, Screen.height - 230, 520, 56),
                    $"Scout Orb · {sandbox.Orb.RemainingSeconds:0}s    WASD · Space Up · Ctrl Down · Esc Return");
            }
            else if (!host.IsPaused)
            {
                int lines = 2;
                if (sandbox.RiverJob != null) lines++;
                if (sandbox.DeliveryPrompt != null) lines++;
                if (sandbox.IsChilled) lines++;

                float lineH = 26f;
                float infoHeight = lines * lineH + 14f;
                float bottomY = Screen.height - 242f;
                float infoTop = bottomY - infoHeight - 6f;

                Draw(new Rect(18, infoTop, 460, infoHeight), BuildStatusBlock(sandbox));

                var element = host.CurrentElement;
                string cast = element
                    ? $"[1-7] {element.DisplayName} · Hold Q to draw, release to cast" +
                      (element.Alternate ? $" · Shift+Q+E {element.Alternate.DisplayName}" : "")
                    : host.Field.UsesIslandRoute
                    ? "[6] Fire · Hold RMB + LMB to cast"
                    : "[Z] Light Fire";
                Draw(new Rect(18, bottomY, 460, 64),
                    $"{cast}\n{sandbox.PickupPrompt ?? "E Interact"} · I Bag & Gear · M Map · Alt Dodge");

                GUI.Label(new Rect(Screen.width * .5f - 6, Screen.height * .5f - 12, 18, 25), "+", text);
                if (Vector3.Distance(host.Actor.transform.position, host.TitanTransform.position) < 10)
                {
                    string prompt = host.TitanStrikePhase switch
                    {
                        ActionPhase.Windup => "The Blue winds up! Alt to Dodge",
                        ActionPhase.Recovery => "The Blue recovering",
                        _ => null
                    };
                    if (prompt != null) Draw(new Rect(Screen.width * .5f - 140, Screen.height * .5f + 36, 280, 42), prompt);
                }
            }
            if (host.CargoOpen) Draw(new Rect(Screen.width - 510, Screen.height - 288, 490, 58), "Mount Storage · J Store Hide · K Take Hide");
            if (host.IsPaused) Draw(new Rect(Screen.width * .5f - 160, 134, 320, 39), "Paused · Esc to Resume");
        }

        private static string BuildStatusBlock(TitanSandbox sandbox)
        {
            string header = $"{(int)sandbox.WorldHour:00}:{(int)(sandbox.WorldHour % 1 * 60):00} · {(sandbox.IsFoggy ? "Misty" : "Clear")}";
            var sb = new System.Text.StringBuilder();
            if (sandbox.RiverJob != null)
            {
                string line = !hostElementCheck(sandbox) && sandbox.CanCastRiverStroke
                    ? "Y · Channel frost across the river"
                    : sandbox.RiverJob.Prompt;
                sb.AppendLine(line);
            }
            if (sandbox.DeliveryPrompt is string goal) sb.AppendLine(goal);
            sb.Append(header);
            if (sandbox.IsChilled) sb.AppendLine().Append("Chilled · movement slowed");
            return sb.ToString();
        }

        private static bool hostElementCheck(TitanSandbox sandbox) => sandbox && sandbox.GetComponent<TitanMissionHost>()?.CurrentElement;

        private void EnsureStyles()
        {
            text ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                wordWrap = true,
                normal = { textColor = new Color(0.95f, 0.96f, 0.98f, 1f) }
            };
            if (!panelBg)
            {
                panelBg = new Texture2D(1, 1);
                panelBg.SetPixel(0, 0, new Color(0.06f, 0.08f, 0.13f, 0.78f));
                panelBg.Apply();
            }
            panelStyle ??= new GUIStyle(GUI.skin.box)
            {
                normal = { background = panelBg }
            };
        }

        private void Draw(Rect rect, string value)
        {
            GUI.Box(rect, GUIContent.none, panelStyle);
            GUI.Label(new Rect(rect.x + 12, rect.y + 7, rect.width - 24, rect.height - 12), value, text);
        }

        private void OnDestroy()
        {
            if (panelBg) Destroy(panelBg);
        }
    }
}
