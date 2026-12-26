using UnityEngine;
using UnityModManagerNet;

namespace RTDynamicHud
{
    public enum PanelMode
    {
        Auto,
        AlwaysShown,
        AlwaysHidden
    }

    /// <summary>
    /// Saved by UMM as Settings.xml in the mod's folder. A field missing from an older file keeps
    /// the default given here, because XmlSerializer runs the constructor first.
    /// </summary>
    public class Settings : UnityModManager.ModSettings
    {
        public PanelMode Menu = PanelMode.Auto;
        public PanelMode SettingsButtons = PanelMode.Auto;
        public PanelMode ActionBar = PanelMode.Auto;
        public PanelMode Party = PanelMode.Auto;
        public PanelMode CombatLog = PanelMode.Auto;

        public KeyBinding ToggleKey = new KeyBinding { keyCode = KeyCode.G };

        /// <summary>Seconds without the mouse on a panel before "show everything" ends; 0 = never.</summary>
        public float HotkeyAutoHide = 10f;

        /// <summary>Off: the mouse only keeps panels that are already showing.</summary>
        public bool RevealOnHover = false;

        public float FadeDelay = 2f;
        public float CombatLinger = 10f;
        public float CargoReveal = 5f;

        /// <summary>Seconds the portraits show after the player selects characters; 0 = off.</summary>
        public float SelectionReveal = 3f;
        public float FadeIn = 0.15f;
        public float FadeOut = 0.4f;

        /// <summary>Pixels at a screen height of 2160; scaled for other heights.</summary>
        public float HoverMargin = 24f;

        public bool DebugOverlay;
        public bool LogChanges;

        public override void Save(UnityModManager.ModEntry modEntry)
        {
            Save(this, modEntry);
        }

        public PanelMode ModeOf(PanelId id)
        {
            switch (id)
            {
                case PanelId.Menu: return Menu;
                case PanelId.SettingsButtons: return SettingsButtons;
                case PanelId.ActionBar: return ActionBar;
                case PanelId.Party: return Party;
                case PanelId.CombatLog: return CombatLog;
                default: return PanelMode.AlwaysShown;
            }
        }
    }
}
