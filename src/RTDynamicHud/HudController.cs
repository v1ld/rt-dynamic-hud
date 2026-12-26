using System;
using System.Reflection;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Code.UI.MVVM;
using Kingmaker.Code.UI.MVVM.View.ActionBar.PC;
using Kingmaker.Code.UI.MVVM.View.IngameMenu.PC;
using Kingmaker.Code.UI.MVVM.View.SurfaceCombat.PC;
using Kingmaker.Code.UI.MVVM.VM.ServiceWindows;
using Kingmaker.UI.InputSystems;
using Kingmaker.UI.Models;
using Kingmaker.UI.MVVM.View.CombatLog;
using UniRx;
using UnityEngine;
using UnityModManagerNet;

namespace RTDynamicHud
{
    /// <summary>
    /// Decides every frame which panels are wanted, and lets each Panel fade towards that.
    /// Runs last in LateUpdate so that our alpha wins over the game's tweens, which run in Update.
    /// </summary>
    [DefaultExecutionOrder(30000)]
    public class HudController : MonoBehaviour
    {
        private const float SearchSeconds = 3f;
        private const float ErrorPauseSeconds = 5f;
        private const int MaxErrors = 5;

        /// <summary>A selection this soon after a key or button counts as the player's own.</summary>
        private const float InputWindowSeconds = 0.5f;

        private static readonly FieldInfo s_ActionBar = AccessTools.Field(typeof(SurfaceHUDPCView), "m_ActionBarView");
        private static readonly FieldInfo s_Party = AccessTools.Field(typeof(SurfaceHUDPCView), "m_PartyPCView");
        private static readonly FieldInfo s_CombatLog = AccessTools.Field(typeof(SurfaceHUDPCView), "m_CombatLogPCView");
        private static readonly FieldInfo s_BarAnimator = AccessTools.Field(typeof(SurfaceActionBarPCView), "m_Animator");
        private static readonly FieldInfo s_LogPinned = AccessTools.Field(typeof(CombatLogBaseView), "IsPinned");

        private readonly Panel m_Menu = new Panel(PanelId.Menu, "Menu bar");
        private readonly Panel m_SettingsButtons = new Panel(PanelId.SettingsButtons, "Settings buttons");
        private readonly Panel m_ActionBar = new Panel(PanelId.ActionBar, "Action bar");
        private readonly Panel m_Party = new Panel(PanelId.Party, "Party portraits");
        private readonly Panel m_CombatLog = new Panel(PanelId.CombatLog, "Combat log");

        private DebugOverlay m_Overlay;
        private bool m_ShowAll;
        private float m_ShowAllUsedAt;
        private bool m_DragFromPanel;
        private bool m_WasInCombat;
        private float m_CombatUntil;
        private float m_CargoUntil;
        private float m_SelectionUntil;
        private float m_LastInputAt = -100f;
        private float m_LogUntil;
        private BoolReactiveProperty m_LogPinned;
        private float m_NextSearch;

        private int m_Errors;
        private float m_ResumeAt;

        internal Panel[] Panels { get; private set; }

        /// <summary>Whether "show everything" is on and will end by itself.</summary>
        internal bool AutoHidePending => m_ShowAll && Main.Settings.HotkeyAutoHide > 0f;

        /// <summary>Only meaningful while AutoHidePending.</summary>
        internal float AutoHideRemaining => m_ShowAllUsedAt + Main.Settings.HotkeyAutoHide - Time.unscaledTime;

        private void Awake()
        {
            Panels = new[] { m_Menu, m_SettingsButtons, m_ActionBar, m_Party, m_CombatLog };
            m_Overlay = gameObject.AddComponent<DebugOverlay>();
            m_Overlay.Controller = this;
            m_Overlay.enabled = false;
        }

        internal void Shutdown()
        {
            enabled = false;
            m_Overlay.enabled = false;
            foreach (Panel panel in Panels)
            {
                try
                {
                    panel.Detach();
                }
                catch (Exception e)
                {
                    Main.LogException("Could not restore " + panel.Name, e);
                }
            }
        }

        // ---- finding the views; the game rebuilds its UI on every area load ----

        internal void OnHudBound(SurfaceHUDPCView hud)
        {
            // The menu bar and settings buttons are bound by the HUD too, but have their own hooks.
            if (s_ActionBar?.GetValue(hud) is SurfaceActionBarPCView actionBar && actionBar != null)
            {
                var animator = s_BarAnimator?.GetValue(actionBar) as Component;
                m_ActionBar.Attach(actionBar, animator != null ? animator.transform : null);
            }
            m_Party.Attach(s_Party?.GetValue(hud) as Component);
            var log = s_CombatLog?.GetValue(hud) as CombatLogBaseView;
            m_CombatLog.Attach(log);
            m_LogPinned = log != null ? s_LogPinned?.GetValue(log) as BoolReactiveProperty : null;
        }

        internal void OnMenuBound(IngameMenuNewPCView view) => m_Menu.Attach(view);

        internal void OnSettingsButtonsBound(IngameMenuSettingsButtonPCView view) => m_SettingsButtons.Attach(view);

        /// <summary>For views bound before the mod was switched on, or if a hook is missing.</summary>
        private void SearchViews(RootUIContext ui)
        {
            bool complete = m_Menu.View != null && m_SettingsButtons.View != null
                && (!ui.IsSurface || m_ActionBar.View != null);
            if (complete || Time.unscaledTime < m_NextSearch)
            {
                return;
            }
            m_NextSearch = Time.unscaledTime + SearchSeconds;
            if (m_Menu.View == null)
            {
                m_Menu.Attach(FindAnyObjectByType<IngameMenuNewPCView>(FindObjectsInactive.Include));
            }
            if (m_SettingsButtons.View == null)
            {
                m_SettingsButtons.Attach(FindAnyObjectByType<IngameMenuSettingsButtonPCView>(FindObjectsInactive.Include));
            }
            if (m_ActionBar.View == null && ui.IsSurface)
            {
                var hud = FindAnyObjectByType<SurfaceHUDPCView>(FindObjectsInactive.Include);
                if (hud != null)
                {
                    OnHudBound(hud);
                }
            }
        }

        // ---- triggers ----

        internal void OnCargoAdded()
        {
            m_CargoUntil = Time.unscaledTime + Main.Settings.CargoReveal;
        }

        /// <summary>
        /// The game also selects by itself: on loading, at the start of a turn, after a dialogue.
        /// Those must not reveal the portraits, so only a selection that follows input counts.
        /// </summary>
        internal void OnUnitSelected()
        {
            float now = Time.unscaledTime;
            // The game handles a key in the frame it goes down, which can be before our Update
            // has seen it, so ask the keyboard directly as well.
            bool input = Input.anyKey || now - m_LastInputAt <= InputWindowSeconds;
            if (Main.Settings.SelectionReveal > 0f && input)
            {
                m_SelectionUntil = now + Main.Settings.SelectionReveal;
            }
            else if (Main.Settings.LogChanges && Main.Settings.SelectionReveal > 0f)
            {
                Main.Log("Selection without input: ignored");
            }
        }

        /// <summary>
        /// The log's hotkey and its button both just flip the view's IsPinned, which is the log's
        /// open state. Showing the panel for as long as it is open means that the hotkey never
        /// closes a log that cannot be seen.
        /// </summary>
        private string LogReason(float now)
        {
            if (m_CombatLog.View != null && m_LogPinned != null && m_LogPinned.Value)
            {
                m_LogUntil = now + Main.Settings.FadeDelay;
                return "log open";
            }
            return now < m_LogUntil ? "log closed" : null;
        }

        private void Update()
        {
            // Held counts too: a drag box selects on release, when nothing is "down" any more.
            if (Input.anyKey)
            {
                m_LastInputAt = Time.unscaledTime;
            }
            try
            {
                KeyBinding key = Main.Settings.ToggleKey;
                if (key == null || !key.Down()
                    // UMM ignores extra modifiers; Ctrl+G must not count as G.
                    || KeyBinding.Ctrl() != ((key.modifiers & 1) != 0)
                    || KeyBinding.Shift() != ((key.modifiers & 2) != 0)
                    || KeyBinding.Alt() != ((key.modifiers & 4) != 0)
                    || IsModManagerOpen() || KeyboardAccess.IsInputFieldSelected())
                {
                    return;
                }
                SetShowAll(!m_ShowAll, "key");
            }
            catch (Exception e)
            {
                OnError(e);
            }
        }

        private void SetShowAll(bool on, string cause)
        {
            m_ShowAll = on;
            m_ShowAllUsedAt = Time.unscaledTime;
            if (Main.Settings.LogChanges)
            {
                Main.Log("Show everything: " + (on ? "on, " : "off, ") + cause);
            }
        }

        private static bool IsModManagerOpen()
        {
            return UnityModManager.UI.Instance != null && UnityModManager.UI.Instance.Opened;
        }

        private void LateUpdate()
        {
            if (m_Errors >= MaxErrors || Time.unscaledTime < m_ResumeAt)
            {
                return;
            }
            try
            {
                Tick();
                if (m_Errors > 0 && Time.unscaledTime > m_ResumeAt + 60f)
                {
                    m_Errors = 0;
                }
            }
            catch (Exception e)
            {
                OnError(e);
            }
        }

        /// <summary>Gives the HUD back to the game, retries later, and gives up when it keeps failing.</summary>
        private void OnError(Exception e)
        {
            m_Errors++;
            m_ResumeAt = Time.unscaledTime + ErrorPauseSeconds;
            Main.LogException(m_Errors >= MaxErrors
                ? "Too many errors: the HUD is left alone until the mod is switched off and on"
                : "Error: the HUD is left alone for a few seconds", e);
            ReleaseAll();
        }

        private void ReleaseAll()
        {
            foreach (Panel panel in Panels)
            {
                try
                {
                    panel.Release();
                }
                catch (Exception e)
                {
                    Main.LogException("Could not release " + panel.Name, e);
                }
            }
        }

        private void Tick()
        {
            Settings settings = Main.Settings;
            m_Overlay.enabled = settings.DebugOverlay;

            // HasInstance first: Game.Instance creates a game when there is none.
            if (!Game.HasInstance || !Game.Instance.IsControllerMouse)
            {
                ReleaseAll();
                return;
            }
            Game game = Game.Instance;
            RootUIContext ui = game.RootUiContext;
            if (ui == null || !(ui.IsSurface || ui.IsSpace || ui.IsProcessionalMap))
            {
                ReleaseAll();
                return;
            }
            SearchViews(ui);

            float now = Time.unscaledTime;
            bool inCombat = game.TurnController.TurnBasedModeActive;
            if (m_WasInCombat && !inCombat)
            {
                m_CombatUntil = now + settings.CombatLinger;
            }
            m_WasInCombat = inCombat;

            string combatReason = inCombat ? "combat"
                : game.CursorController.SelectedAbility != null ? "targeting"
                : now < m_CombatUntil ? "after combat"
                : null;
            // The game's own choice of panels stands while a window is open: portraits pick the
            // character there, and the menu bar switches between windows.
            string windowReason = ui.FullScreenUIType != FullScreenUIType.Unknown
                || ui.CurrentServiceWindow != ServiceWindowsType.None ? "window open" : null;
            string cargoReason = now < m_CargoUntil ? "new cargo" : null;
            string logReason = LogReason(now);
            string selectionReason = now < m_SelectionUntil ? "selection" : null;
            m_DragFromPanel &= Input.GetMouseButton(0);

            Decide(m_Menu, windowReason ?? cargoReason);
            Decide(m_SettingsButtons, windowReason);
            Decide(m_ActionBar, combatReason);
            Decide(m_Party, windowReason ?? combatReason ?? selectionReason, windowReason);
            Decide(m_CombatLog, combatReason ?? logReason);

            // After Decide, which notes whether the mouse is using a panel. Combat and the other
            // triggers are not affected: this ends only what the key began.
            if (m_DragFromPanel)
            {
                m_ShowAllUsedAt = now;
            }
            if (AutoHidePending && AutoHideRemaining <= 0f)
            {
                SetShowAll(false, "not used");
            }

            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            for (int i = 0; i < Panels.Length; i++)
            {
                Panels[i].Apply(deltaTime, settings.FadeIn, settings.FadeOut);
            }
        }

        /// <param name="reason">Why an Auto panel is needed now, or null.</param>
        /// <param name="overrule">Why even an Always hidden panel is needed: portraits are part of a window.</param>
        private void Decide(Panel panel, string reason, string overrule = null)
        {
            Settings settings = Main.Settings;
            panel.UpdateZones(settings.HoverMargin * Screen.height / 2160f);

            switch (settings.ModeOf(panel.Id))
            {
                case PanelMode.AlwaysShown:
                    Want(panel, true, "always shown");
                    return;
                case PanelMode.AlwaysHidden:
                    Want(panel, overrule != null, overrule ?? "always hidden");
                    return;
            }

            float now = Time.unscaledTime;
            bool hovered = Application.isFocused && panel.IsHovered(Input.mousePosition, settings.RevealOnHover);
            // A drag that began on the panel, such as resizing the log, may leave its zone.
            bool dragging = now < panel.HoverUntil && Input.GetMouseButton(0);
            if (hovered || dragging)
            {
                panel.HoverUntil = now + settings.FadeDelay;
            }
            if (hovered)
            {
                m_ShowAllUsedAt = now;
                // Stricter than above: holding the button to walk just after leaving a panel must
                // not stop the countdown.
                m_DragFromPanel |= Input.GetMouseButtonDown(0);
            }

            if (m_ShowAll)
            {
                Want(panel, true, "show everything");
            }
            else if (reason != null)
            {
                Want(panel, true, reason);
            }
            else if (hovered || now < panel.HoverUntil)
            {
                Want(panel, true, "mouse");
            }
            else
            {
                Want(panel, false, "idle");
            }
        }

        private static void Want(Panel panel, bool wanted, string reason)
        {
            if (panel.Wanted != wanted && Main.Settings.LogChanges)
            {
                Main.Log(panel.Name + (wanted ? ": show, " : ": hide, ") + reason);
            }
            panel.Wanted = wanted;
            panel.Reason = reason;
        }
    }
}
