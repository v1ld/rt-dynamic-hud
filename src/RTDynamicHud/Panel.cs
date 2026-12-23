using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.View.Party.PC;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RTDynamicHud
{
    public enum PanelId
    {
        Menu,
        SettingsButtons,
        ActionBar,
        Party,
        CombatLog
    }

    /// <summary>
    /// One HUD panel: its canvas group, hover zones and fade.
    ///
    /// Who owns the alpha. The game's tweens write to the same CanvasGroup as we do, so the two are
    /// kept apart as "game alpha" x Weight. At Weight 1 the panel is released: we write nothing and
    /// the game has full control. Below 1 we write every LateUpdate, after the tweens. Whenever the
    /// group no longer holds what we wrote last, the game has written: that value becomes the new
    /// game alpha. So a panel that the game hides stays hidden whatever Weight is, and releasing
    /// it puts back what the game wants. (A game write equal to ours goes unseen, which can only
    /// happen while both are 0; the next tween step after we stop writing 0 corrects it.)
    ///
    /// Per panel:
    ///  - Menu bar, settings buttons, combat log: the view's own group, shared with a FadeAnimator.
    ///    When that has faded out it deactivates the object. We release inactive objects, because
    ///    the game sets alpha again when it shows them.
    ///  - Action bar: the root has no group, so we add one. Only we write to it; the game fades
    ///    containers further down.
    ///  - Party: the group component is disabled, so the alpha the game tweens has no effect. We
    ///    enable it while overriding, count the game alpha as 1, and disable it on release.
    ///
    /// CanvasGroup.interactable is deliberately left alone. OwlcatSelectable caches it and is not
    /// told about changes while inactive, so a button deactivated while hidden would stay dead.
    /// </summary>
    internal sealed class Panel
    {
        private const float RescanSeconds = 0.5f;

        private readonly List<CanvasGroup> m_BarkGroups = new List<CanvasGroup>();
        private readonly List<bool> m_BarkOriginals = new List<bool>();
        private readonly List<BaseRaycaster> m_Scan = new List<BaseRaycaster>();
        private readonly List<BaseRaycaster> m_DisabledRaycasters = new List<BaseRaycaster>();

        private CanvasGroup m_Group;
        private bool m_AddedGroup;
        private Transform m_Bar;
        private Canvas m_Canvas;

        private bool m_Overriding;
        private float m_GameAlpha;
        private bool m_GameBlocks;
        private bool m_GameEnabled;
        private float m_LastAlpha;
        private bool m_LastBlocks;

        private float m_NextZoneScan;
        private float m_NextRaycasterScan;

        internal readonly PanelId Id;
        internal readonly string Name;

        internal Component View { get; private set; }

        /// <summary>0 = hidden by us, 1 = left to the game.</summary>
        internal float Weight { get; private set; } = 1f;

        /// <summary>Screen pixels, bottom-left origin. Only valid while HasZones.</summary>
        internal Rect RevealZone { get; private set; }
        internal Rect KeepZone { get; private set; }
        internal bool HasZones { get; private set; }

        internal float HoverUntil;
        internal bool Wanted = true;
        internal string Reason = "";

        internal Panel(PanelId id, string name)
        {
            Id = id;
            Name = name;
            m_NextZoneScan = (int)id * 0.1f; // spreads the scans over different frames
        }

        /// <param name="bar">Action bar only: the bar itself, without the current-unit panel.</param>
        internal void Attach(Component view, Transform bar = null)
        {
            if (view == null || view == View)
            {
                return;
            }
            Detach();
            View = view;
            m_Bar = bar;
            m_Canvas = view.GetComponentInParent<Canvas>(true);
            m_NextZoneScan = 0f;
        }

        /// <summary>Restores the view and forgets it.</summary>
        internal void Detach()
        {
            Release();
            if (m_AddedGroup && m_Group != null)
            {
                Object.Destroy(m_Group);
            }
            m_AddedGroup = false;
            m_Group = null;
            View = null;
            m_Bar = null;
            m_Canvas = null;
            HasZones = false;
        }

        // ---- fading ----

        internal void Apply(float deltaTime, float fadeIn, float fadeOut)
        {
            float target = Wanted ? 1f : 0f;
            if (View == null || !View.gameObject.activeInHierarchy)
            {
                Release();
                Weight = target; // so that the panel does not flash when the game brings it back
                return;
            }

            float duration = Wanted ? fadeIn : fadeOut;
            Weight = duration <= 0f ? target : Mathf.MoveTowards(Weight, target, deltaTime / duration);
            if (Weight >= 1f)
            {
                Release();
                return;
            }
            if (!m_Overriding && !Begin())
            {
                return;
            }

            if (m_Group.alpha != m_LastAlpha)
            {
                m_GameAlpha = m_Group.alpha;
            }
            if (m_Group.blocksRaycasts != m_LastBlocks)
            {
                m_GameBlocks = m_Group.blocksRaycasts;
            }

            bool hidden = Weight <= 0f;
            float alpha = (m_GameEnabled ? m_GameAlpha : 1f) * Weight;
            bool blocks = !hidden && (!m_GameEnabled || m_GameBlocks);
            if (m_Group.alpha != alpha)
            {
                m_Group.alpha = alpha;
            }
            if (m_Group.blocksRaycasts != blocks)
            {
                m_Group.blocksRaycasts = blocks;
            }
            m_LastAlpha = m_Group.alpha;
            m_LastBlocks = m_Group.blocksRaycasts;

            if (hidden)
            {
                DisableRaycasters();
            }
            else
            {
                RestoreRaycasters();
            }
        }

        private bool Begin()
        {
            if (m_Group == null)
            {
                m_Group = View.GetComponent<CanvasGroup>();
                if (m_Group == null)
                {
                    m_Group = View.gameObject.AddComponent<CanvasGroup>();
                    m_AddedGroup = true;
                }
                if (m_Group == null)
                {
                    return false;
                }
            }

            m_Overriding = true;
            m_GameAlpha = m_LastAlpha = m_Group.alpha;
            m_GameBlocks = m_LastBlocks = m_Group.blocksRaycasts;
            m_GameEnabled = m_Group.enabled;
            m_NextRaycasterScan = 0f;

            if (Id == PanelId.Party)
            {
                // Barks of off-screen characters hang below the portraits, as their children.
                foreach (UnitBarkPartView bark in View.GetComponentsInChildren<UnitBarkPartView>(true))
                {
                    var group = bark.GetComponent<CanvasGroup>();
                    if (group != null)
                    {
                        m_BarkGroups.Add(group);
                        m_BarkOriginals.Add(group.ignoreParentGroups);
                        group.ignoreParentGroups = true;
                    }
                }
            }
            m_Group.enabled = true;
            return true;
        }

        /// <summary>Hands the view back to the game exactly as the game last left it.</summary>
        internal void Release()
        {
            if (!m_Overriding)
            {
                return;
            }
            m_Overriding = false;
            if (m_Group != null)
            {
                if (m_Group.alpha == m_LastAlpha)
                {
                    m_Group.alpha = m_GameAlpha;
                }
                if (m_Group.blocksRaycasts == m_LastBlocks)
                {
                    m_Group.blocksRaycasts = m_GameBlocks;
                }
                m_Group.enabled = m_GameEnabled;
            }
            for (int i = 0; i < m_BarkGroups.Count; i++)
            {
                if (m_BarkGroups[i] != null)
                {
                    m_BarkGroups[i].ignoreParentGroups = m_BarkOriginals[i];
                }
            }
            m_BarkGroups.Clear();
            m_BarkOriginals.Clear();
            RestoreRaycasters();
        }

        /// <summary>
        /// blocksRaycasts alone is not enough: Graphic.Raycast stops looking at parent groups when
        /// it meets a canvas with overrideSorting, and the bars contain several. The scan repeats
        /// because the game creates and activates slots at any time.
        /// </summary>
        private void DisableRaycasters()
        {
            if (Time.unscaledTime < m_NextRaycasterScan)
            {
                return;
            }
            m_NextRaycasterScan = Time.unscaledTime + RescanSeconds;
            View.GetComponentsInChildren(true, m_Scan);
            for (int i = 0; i < m_Scan.Count; i++)
            {
                BaseRaycaster raycaster = m_Scan[i];
                if (raycaster.enabled)
                {
                    raycaster.enabled = false;
                    m_DisabledRaycasters.Add(raycaster);
                }
            }
            m_Scan.Clear();
        }

        private void RestoreRaycasters()
        {
            for (int i = 0; i < m_DisabledRaycasters.Count; i++)
            {
                if (m_DisabledRaycasters[i] != null)
                {
                    m_DisabledRaycasters[i].enabled = true;
                }
            }
            m_DisabledRaycasters.Clear();
            m_NextRaycasterScan = 0f;
        }

        // ---- hover zones ----

        /// <param name="canReveal">Whether a hidden panel reacts to the mouse at all.</param>
        internal bool IsHovered(Vector2 mouse, bool canReveal)
        {
            // Hysteresis: a panel that is showing holds on to a larger area than reveals it.
            return HasZones && (Weight > 0f ? KeepZone.Contains(mouse) : canReveal && RevealZone.Contains(mouse));
        }

        internal void UpdateZones(float margin)
        {
            if (Time.unscaledTime < m_NextZoneScan)
            {
                return;
            }
            m_NextZoneScan = Time.unscaledTime + RescanSeconds;
            HasZones = false;
            if (View == null || !View.gameObject.activeInHierarchy || m_Canvas == null)
            {
                return;
            }

            // A null camera means the canvas already works in screen pixels.
            Canvas root = m_Canvas.rootCanvas;
            Camera camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            if (!ArtBounds.Measure(View.transform, camera, out Rect art))
            {
                return;
            }

            if (Id == PanelId.ActionBar)
            {
                if (m_Bar == null || !ArtBounds.Measure(m_Bar, camera, out Rect bar))
                {
                    bar = art;
                }
                // Lower part of the bar only, so that walking near the bottom does not reveal it.
                bar.height = Mathf.Min(bar.height * 0.7f, Screen.height * 0.12f);
                RevealZone = bar;
                KeepZone = Grow(art, margin);
            }
            else
            {
                RevealZone = Grow(art, margin);
                KeepZone = Grow(art, margin * 2f);
            }
            HasZones = true;
        }

        private static Rect Grow(Rect r, float by)
        {
            // One extra pixel, because Rect.Contains excludes the far edges of the screen.
            return Rect.MinMaxRect(r.xMin - by - 1f, r.yMin - by - 1f, r.xMax + by + 1f, r.yMax + by + 1f);
        }
    }
}
