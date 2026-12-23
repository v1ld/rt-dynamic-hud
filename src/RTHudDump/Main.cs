using System;
using UnityEngine;
using UnityModManagerNet;

namespace RTHudDump
{
    public static class Main
    {
        // Not Ctrl+Shift+F10: UMM's own Ctrl+F10 ignores extra modifiers, so it would open too.
        internal const KeyCode HotkeyKey = KeyCode.F9;
        internal const string HotkeyText = "Ctrl+Shift+F9";

        private static UnityModManager.ModEntry s_Entry;
        private static DumpBehaviour s_Behaviour;
        private static string s_LastResult = "";

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            s_Entry = modEntry;
            try
            {
                var go = new GameObject("RTHudDump") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                s_Behaviour = go.AddComponent<DumpBehaviour>();
            }
            catch (Exception e)
            {
                // The settings button still works without the hotkey object.
                modEntry.Logger.LogException(e);
            }

            modEntry.OnToggle = OnToggle;
            modEntry.OnGUI = OnGUI;
            modEntry.Logger.Log("Loaded. Press " + HotkeyText + " to write a HUD dump.");
            return true;
        }

        private static bool OnToggle(UnityModManager.ModEntry entry, bool enabled)
        {
            if (s_Behaviour != null)
            {
                s_Behaviour.gameObject.SetActive(enabled);
            }
            return true;
        }

        private static void OnGUI(UnityModManager.ModEntry entry)
        {
            GUILayout.Label("Writes the HUD layout to a text file in: " + entry.Path);
            if (GUILayout.Button("Write HUD dump now (" + HotkeyText + " in game)", GUILayout.ExpandWidth(false)))
            {
                RunDump();
            }
            GUILayout.Label(s_LastResult);
        }

        internal static void RunDump()
        {
            try
            {
                string file = HudDumper.WriteDump(s_Entry.Path);
                s_LastResult = "HUD dump written: " + System.IO.Path.GetFileName(file);
                s_Entry.Logger.Log("HUD dump written: " + file);
            }
            catch (Exception e)
            {
                s_LastResult = "HUD dump failed: " + e.Message;
                s_Entry.Logger.LogException(e);
            }
            if (s_Behaviour != null)
            {
                s_Behaviour.ShowToast(s_LastResult);
            }
        }
    }

    public class DumpBehaviour : MonoBehaviour
    {
        private const float ToastSeconds = 4f;

        private string m_Toast;
        private float m_ToastUntil;
        private GUIStyle m_Style;

        private void Awake()
        {
            useGUILayout = false;
        }

        internal void ShowToast(string text)
        {
            m_Toast = text;
            m_ToastUntil = Time.unscaledTime + ToastSeconds;
        }

        private void Update()
        {
            if (Input.GetKeyDown(Main.HotkeyKey)
                && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                && !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt))
            {
                Main.RunDump();
            }
        }

        private void OnGUI()
        {
            if (m_Toast == null)
            {
                return;
            }
            if (Time.unscaledTime > m_ToastUntil)
            {
                m_Toast = null;
                return;
            }
            if (m_Style == null)
            {
                m_Style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
                m_Style.normal.textColor = Color.white;
            }
            m_Style.fontSize = Mathf.Max(14, Screen.height / 60);
            float width = Screen.width * 0.5f;
            float height = m_Style.fontSize * 2.5f;
            GUI.Box(new Rect((Screen.width - width) / 2f, Screen.height * 0.15f, width, height), m_Toast, m_Style);
        }
    }
}
