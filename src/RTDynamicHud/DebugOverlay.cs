using UnityEngine;

namespace RTDynamicHud
{
    /// <summary>Draws each panel's hover zones and state. Only enabled while the setting is on.</summary>
    public class DebugOverlay : MonoBehaviour
    {
        private static readonly Color s_Reveal = new Color(0.2f, 1f, 0.3f);
        private static readonly Color s_Keep = new Color(1f, 0.75f, 0.1f);

        private GUIStyle m_Style;

        internal Panel[] Panels;

        private void Awake()
        {
            useGUILayout = false;
        }

        private void OnGUI()
        {
            if (Panels == null || Event.current.type != EventType.Repaint)
            {
                return;
            }
            if (m_Style == null)
            {
                m_Style = new GUIStyle(GUI.skin.label) { wordWrap = false };
                m_Style.normal.textColor = Color.white;
            }
            m_Style.fontSize = Mathf.Max(12, Screen.height / 90);
            float line = m_Style.fontSize * 1.5f;

            var list = new Rect(Screen.width * 0.02f, Screen.height * 0.3f, line * 32f, line * (Panels.Length + 1));
            Fill(list, new Color(0f, 0f, 0f, 0.6f));
            Vector3 mouse = Input.mousePosition;
            GUI.Label(new Rect(list.x + 8f, list.y, list.width, line), "Green: reveals. Orange: keeps. Mouse "
                + mouse.x.ToString("0") + ", " + mouse.y.ToString("0"), m_Style);

            for (int i = 0; i < Panels.Length; i++)
            {
                Panel panel = Panels[i];
                string state = panel.View == null ? "not found"
                    : !panel.View.gameObject.activeInHierarchy ? "off (game)"
                    : panel.HasZones ? panel.Weight.ToString("0.00")
                    : panel.Weight.ToString("0.00") + ", nothing on screen";
                GUI.Label(new Rect(list.x + 8f, list.y + line * (i + 1), list.width, line),
                    panel.Name + ": " + state + " (" + panel.Reason + ")", m_Style);
                if (!panel.HasZones)
                {
                    continue;
                }
                Outline(panel.KeepZone, s_Keep);
                Outline(panel.RevealZone, s_Reveal);
                Rect zone = ToGui(panel.RevealZone);
                GUI.Label(new Rect(Mathf.Clamp(zone.x + 6f, 0f, Screen.width - line * 10f), Mathf.Max(0f, zone.y),
                    line * 20f, line), panel.Name, m_Style);
            }
        }

        /// <summary>Clamped to the screen, so that edges outside it stay visible.</summary>
        private static Rect ToGui(Rect screen)
        {
            return Rect.MinMaxRect(Mathf.Max(0f, screen.xMin), Mathf.Max(0f, Screen.height - screen.yMax),
                Mathf.Min(Screen.width, screen.xMax), Mathf.Min(Screen.height, Screen.height - screen.yMin));
        }

        private static void Outline(Rect screen, Color color)
        {
            const float w = 3f;
            Rect r = ToGui(screen);
            Fill(new Rect(r.x, r.y, r.width, w), color);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), color);
            Fill(new Rect(r.x, r.y, w, r.height), color);
            Fill(new Rect(r.xMax - w, r.y, w, r.height), color);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = before;
        }
    }
}
