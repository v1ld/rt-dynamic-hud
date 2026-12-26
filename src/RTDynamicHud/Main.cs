using System;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace RTDynamicHud
{
    public static class Main
    {
        private static readonly string[] s_ModeNames = { "Auto", "Always shown", "Always hidden" };

        private static UnityModManager.ModEntry s_Entry;
        private static Harmony s_Harmony;

        internal static Settings Settings { get; private set; } = new Settings();
        internal static HudController Controller { get; private set; }

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            s_Entry = modEntry;
            Settings = UnityModManager.ModSettings.Load<Settings>(modEntry);
            if (Settings.ToggleKey == null)
            {
                Settings.ToggleKey = new KeyBinding();
            }

            modEntry.OnToggle = OnToggle;
            modEntry.OnGUI = OnGUI;
            modEntry.OnSaveGUI = entry => Settings.Save(entry);
            modEntry.OnUnload = entry =>
            {
                Stop();
                return true;
            };
            return true;
        }

        private static bool OnToggle(UnityModManager.ModEntry entry, bool enable)
        {
            if (enable)
            {
                Start();
            }
            else
            {
                Stop();
            }
            return true;
        }

        private static void Start()
        {
            if (Controller != null)
            {
                return;
            }
            var go = new GameObject("RTDynamicHud") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            Controller = go.AddComponent<HudController>();

            // One by one: if a game update renames a target, only that hook is lost. The
            // controller also searches for the views itself, so it works without the bind hooks.
            s_Harmony = new Harmony(s_Entry.Info.Id);
            foreach (Type patch in Patches.All)
            {
                try
                {
                    s_Harmony.CreateClassProcessor(patch).Patch();
                }
                catch (Exception e)
                {
                    LogException("Hook " + patch.Name + " not installed", e);
                }
            }
        }

        private static void Stop()
        {
            s_Harmony?.UnpatchAll(s_Harmony.Id);
            s_Harmony = null;
            if (Controller != null)
            {
                Controller.Shutdown();
                UnityEngine.Object.Destroy(Controller.gameObject);
            }
            Controller = null;
        }

        internal static void Log(string text) => s_Entry.Logger.Log(text);

        internal static void LogException(string context, Exception e) => s_Entry.Logger.LogException(context, e);

        // ---- settings window ----

        private static void OnGUI(UnityModManager.ModEntry entry)
        {
            Settings s = Settings;

            GUILayout.Label("Auto hides a panel until it is needed. Always shown leaves it to the game.");
            s.Menu = Mode("Menu bar", s.Menu);
            s.SettingsButtons = Mode("Settings / pause buttons", s.SettingsButtons);
            s.ActionBar = Mode("Action bar", s.ActionBar);
            s.Party = Mode("Party portraits", s.Party);
            s.CombatLog = Mode("Combat log", s.CombatLog);

            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Show everything on/off", GUILayout.Width(260f));
            UnityModManager.UI.DrawKeybinding(ref s.ToggleKey, "Show everything key");
            GUILayout.EndHorizontal();
            s.HotkeyAutoHide = Slider("Auto-hide after hotkey (s)", s.HotkeyAutoHide, 0f, 60f, 1f, "never");
            s.RevealOnHover = GUILayout.Toggle(s.RevealOnHover,
                " Reveal on mouse hover (when off, the mouse only keeps panels that are already showing)");

            GUILayout.Space(10f);
            s.FadeDelay = Slider("Stay after mouse / open log (s)", s.FadeDelay, 0f, 10f, 0.25f);
            s.CombatLinger = Slider("Stay after combat (s)", s.CombatLinger, 0f, 60f, 1f);
            s.CargoReveal = Slider("Menu bar on new cargo (s)", s.CargoReveal, 0f, 30f, 1f);
            s.SelectionReveal = Slider("Portraits on selecting characters (s)", s.SelectionReveal, 0f, 30f, 1f, "off");
            s.HoverMargin = Slider("Mouse margin (px at 2160p)", s.HoverMargin, 0f, 200f, 4f);
            s.FadeIn = Slider("Fade in (s)", s.FadeIn, 0f, 2f, 0.05f);
            s.FadeOut = Slider("Fade out (s)", s.FadeOut, 0f, 2f, 0.05f);

            GUILayout.Space(10f);
            s.DebugOverlay = GUILayout.Toggle(s.DebugOverlay, " Debug overlay: hover zones and panel states");
            s.LogChanges = GUILayout.Toggle(s.LogChanges, " Log state changes");
        }

        private static PanelMode Mode(string label, PanelMode mode)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(260f));
            int selected = GUILayout.Toolbar((int)mode, s_ModeNames, GUILayout.ExpandWidth(false));
            GUILayout.EndHorizontal();
            return (PanelMode)selected;
        }

        private static float Slider(string label, float value, float min, float max, float step,
            string zero = null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(260f));
            float moved = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(300f));
            GUILayout.Label(zero != null && value <= 0f ? zero : value.ToString("0.##"), GUILayout.Width(60f));
            GUILayout.EndHorizontal();
            // Only snap when moved, so a value typed into Settings.xml survives.
            return Mathf.Approximately(moved, value) ? value : Mathf.Round(moved / step) * step;
        }
    }
}
