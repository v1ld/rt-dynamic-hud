using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Kingmaker;
using Kingmaker.Code.UI.MVVM;
using Kingmaker.Code.UI.MVVM.View.ActionBar.PC;
using Kingmaker.Code.UI.MVVM.View.IngameMenu.PC;
using Kingmaker.Code.UI.MVVM.View.NavigatorResource;
using Kingmaker.Code.UI.MVVM.View.Party.PC;
using Kingmaker.Code.UI.MVVM.View.Space.PC;
using Kingmaker.Code.UI.MVVM.View.Surface.PC;
using Kingmaker.Code.UI.MVVM.View.SurfaceCombat;
using Kingmaker.Code.UI.MVVM.View.SurfaceCombat.PC;
using Kingmaker.Code.UI.MVVM.View.SystemMap;
using Kingmaker.Code.UI.MVVM.View.UIVisibility;
using Kingmaker.Code.UI.MVVM.VM.UIVisibility;
using Kingmaker.GameInfo;
using Kingmaker.UI.Common.Animations;
using Kingmaker.UI.InputSystems;
using Kingmaker.UI.MVVM.View.CombatLog.PC;
using Kingmaker.UI.MVVM.View.SpaceCombat.PC;
using Kingmaker.UI.Workarounds;
using UnityEngine;
using UnityEngine.UI;

namespace RTHudDump
{
    /// <summary>Read-only: inspects the scene and writes what it finds to a text file.</summary>
    internal static class HudDumper
    {
        private const int TreeDepth = 3;
        private const int MaxChildrenPerNode = 40;
        private const BindingFlags AnyInstance =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // Lambdas, so that a type missing from another game build only loses its own section.
        private static readonly (string Name, Func<Type> Get)[] s_Views =
        {
            ("SurfaceStaticPartPCView", () => typeof(SurfaceStaticPartPCView)),
            ("SurfaceDynamicPartPCView", () => typeof(SurfaceDynamicPartPCView)),
            ("SurfaceHUDPCView", () => typeof(SurfaceHUDPCView)),
            ("IngameMenuNewPCView", () => typeof(IngameMenuNewPCView)),
            ("IngameMenuSettingsButtonPCView", () => typeof(IngameMenuSettingsButtonPCView)),
            ("SurfaceActionBarPCView", () => typeof(SurfaceActionBarPCView)),
            ("SurfaceCombatCurrentUnitView", () => typeof(SurfaceCombatCurrentUnitView)),
            ("PartyPCView", () => typeof(PartyPCView)),
            ("CombatLogPCView", () => typeof(CombatLogPCView)),
            ("InitiativeTrackerView", () => typeof(InitiativeTrackerView)),
            ("SpaceStaticPartPCView", () => typeof(SpaceStaticPartPCView)),
            ("SpaceCombatPCView", () => typeof(SpaceCombatPCView)),
            ("SectorMapBottomHudPCView", () => typeof(SectorMapBottomHudPCView)),
            ("ShipHealthAndRepairPCView", () => typeof(ShipHealthAndRepairPCView)),
            ("SystemMapSpaceResourcesPCView", () => typeof(SystemMapSpaceResourcesPCView)),
        };

        public static string WriteDump(string directory)
        {
            DateTime now = DateTime.Now;
            var sb = new StringBuilder(256 * 1024);
            sb.AppendLine("RTHudDump " + typeof(HudDumper).Assembly.GetName().Version + "  "
                + now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("Rectangles are screen pixels, origin at the BOTTOM-LEFT, y up: x=left..right y=bottom..top (width x height) [same as % of screen].");
            sb.AppendLine("Trees: '+' active in hierarchy, '-' self active but an ancestor is not, 'x' self inactive.");

            Section(sb, "HEADER", () => Header(sb));
            foreach (var view in s_Views)
            {
                Section(sb, "VIEW " + view.Name, () => Views(sb, view.Get()));
            }
            Section(sb, "ALL CANVASES", () => Canvases(sb));
            Section(sb, "CANVAS SCALERS", () => Scalers(sb));
            Section(sb, "UIVisibilityView INSTANCES (Ctrl+F11 groups)", () => VisibilityViews(sb));
            Section(sb, "KEY BINDINGS", () => KeyBindings(sb));

            string file = Path.Combine(directory,
                "hud-dump-" + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".txt");
            File.WriteAllText(file, sb.ToString(), new UTF8Encoding(false));
            return file;
        }

        private static void Section(StringBuilder sb, string title, Action body)
        {
            sb.AppendLine();
            sb.AppendLine("==== " + title + " ====");
            try
            {
                body();
            }
            catch (Exception e)
            {
                sb.AppendLine().AppendLine("!! SECTION FAILED: " + e);
            }
        }

        private static void Line(StringBuilder sb, string label, Func<object> value)
        {
            string text;
            try
            {
                text = value()?.ToString() ?? "<null>";
            }
            catch (Exception e)
            {
                text = "!! " + e.GetType().Name + ": " + e.Message;
            }
            sb.AppendLine(label + ": " + text);
        }

        // ---- header ----

        /// <summary>Game.Instance creates a Game when there is none; a diagnostic must not trigger that.</summary>
        private static Game GetGame()
        {
            FieldInfo field = typeof(Game).GetField("s_Instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null)
            {
                throw new MissingFieldException("Game", "s_Instance");
            }
            return field.GetValue(null) as Game ?? throw new InvalidOperationException("no Game instance yet");
        }

        private static void Header(StringBuilder sb)
        {
            Line(sb, "Game version", () => GameVersion.GetVersion());
            Line(sb, "Unity version", () => Application.unityVersion);
            Line(sb, "Screen", () => Screen.width + " x " + Screen.height + ", " + Screen.fullScreenMode + ", dpi " + F(Screen.dpi));
            Line(sb, "Mouse position", () => F(Input.mousePosition.x) + ", " + F(Input.mousePosition.y));
            Line(sb, "Controller mode", () => GetGame().ControllerMode);
            Line(sb, "Game mode", () => GetGame().CurrentMode);
            Line(sb, "Turn-based combat active", () => GetGame().TurnController.TurnBasedModeActive);
            Line(sb, "Ctrl+F11 visibility preset", () => UIVisibilityState.VisibilityPresetIndex + " (" + UIVisibilityState.VisibilityPreset.Value + ")");
            Line(sb, "FullScreenUIType (Unknown = none open)", () => GetGame().RootUiContext.FullScreenUIType);
            Line(sb, "Service window", () => GetGame().RootUiContext.CurrentServiceWindow);
            Line(sb, "UI context", () =>
            {
                RootUIContext ui = GetGame().RootUiContext;
                return "mainMenu=" + ui.IsMainMenu + " surface=" + ui.IsSurface + " space=" + ui.IsSpace;
            });
            Line(sb, "Scale factors of active root canvases (details under CANVAS SCALERS)", () => string.Join(", ",
                FindInScene(typeof(Canvas)).Cast<Canvas>()
                    .Where(c => c.isActiveAndEnabled && c.isRootCanvas)
                    .GroupBy(c => F(c.scaleFactor))
                    .Select(g => g.Key + " (" + g.Count() + " canvases)")));
        }

        // ---- views ----

        /// <summary>Scene instances including inactive ones; prefabs and other assets are skipped.</summary>
        private static List<Component> FindInScene(Type type)
        {
            return Resources.FindObjectsOfTypeAll(type)
                .OfType<Component>()
                .Where(c => c != null && c.gameObject.scene.IsValid())
                .OrderByDescending(c => c.gameObject.activeInHierarchy)
                .ThenBy(c => PathOf(c.transform), StringComparer.Ordinal)
                .ToList();
        }

        private static void Views(StringBuilder sb, Type type)
        {
            List<Component> found = FindInScene(type);
            sb.AppendLine("Instances in scene: " + found.Count);
            for (int i = 0; i < found.Count; i++)
            {
                Component view = found[i];
                sb.AppendLine();
                sb.AppendLine("-- #" + (i + 1) + " " + view.GetType().FullName);
                try
                {
                    View(sb, view);
                }
                catch (Exception e)
                {
                    sb.AppendLine("!! INSTANCE FAILED: " + e);
                }
            }
        }

        private static void View(StringBuilder sb, Component view)
        {
            Transform t = view.transform;
            Canvas canvas = view.GetComponentInParent<Canvas>(true);
            Camera cam = CameraFor(canvas);

            sb.AppendLine("path: " + PathOf(t));
            sb.AppendLine("scene: " + view.gameObject.scene.name);
            sb.AppendLine("activeSelf: " + view.gameObject.activeSelf + "  activeInHierarchy: " + view.gameObject.activeInHierarchy);
            sb.AppendLine("rect: " + ScreenRect(t, cam));
            if (t is RectTransform rt)
            {
                sb.AppendLine("anchors: min " + V(rt.anchorMin) + " max " + V(rt.anchorMax) + " pivot " + V(rt.pivot)
                    + " anchoredPosition " + V(rt.anchoredPosition) + " size " + V(rt.rect.size) + " (canvas units)");
            }
            sb.AppendLine("canvas: " + (canvas == null ? "<none>" : PathOf(canvas.transform) + "  " + Describe(canvas)));
            if (canvas != null && canvas.rootCanvas != null && canvas.rootCanvas != canvas)
            {
                sb.AppendLine("root canvas: " + PathOf(canvas.rootCanvas.transform) + "  " + Describe(canvas.rootCanvas));
            }

            sb.AppendLine("canvas groups, this object first, then ancestors to the scene root:");
            float effective = 1f;
            bool ignoring = false;
            int groups = 0;
            for (Transform p = t; p != null; p = p.parent)
            {
                foreach (CanvasGroup g in p.GetComponents<CanvasGroup>())
                {
                    groups++;
                    sb.AppendLine("  " + PathOf(p) + "  " + Describe(g));
                    if (!ignoring && g.enabled)
                    {
                        effective *= g.alpha;
                        ignoring = g.ignoreParentGroups;
                    }
                }
            }
            sb.AppendLine(groups == 0 ? "  <none>" : "  effective alpha: " + F(effective));

            sb.AppendLine("animators on this object or its ancestors:");
            int animators = 0;
            for (Transform p = t; p != null; p = p.parent)
            {
                foreach (Component c in p.GetComponents<Component>())
                {
                    if (IsAnimator(c))
                    {
                        animators++;
                        sb.AppendLine("  " + PathOf(p) + "  " + DescribeAnimator(c));
                    }
                }
            }
            if (animators == 0)
            {
                sb.AppendLine("  <none>");
            }

            sb.AppendLine("object references held in the view's fields:");
            Fields(sb, view);

            sb.AppendLine("children (depth " + TreeDepth + "):");
            Tree(sb, t, cam, 0);
        }

        private static void Fields(StringBuilder sb, Component view)
        {
            for (Type type = view.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                foreach (FieldInfo field in type.GetFields(AnyInstance))
                {
                    Transform target;
                    object value;
                    try
                    {
                        value = field.GetValue(view);
                        target = value is Component c && c != null ? c.transform
                            : value is GameObject go && go != null ? go.transform
                            : null;
                    }
                    catch (Exception e)
                    {
                        sb.AppendLine("  " + field.Name + ": !! " + e.Message);
                        continue;
                    }
                    if (target == null)
                    {
                        continue;
                    }
                    string where = target == view.transform ? "(self)"
                        : target.IsChildOf(view.transform) ? "./" + PathOf(target, view.transform)
                        : PathOf(target);
                    sb.AppendLine("  " + field.Name + ": " + where + "  "
                        + (IsAnimator(value as Component) ? DescribeAnimator((Component)value) : value.GetType().Name));
                }
            }
        }

        private static void Tree(StringBuilder sb, Transform t, Camera cam, int depth)
        {
            GameObject go = t.gameObject;
            sb.Append(' ', 2 + depth * 2);
            sb.Append(go.activeInHierarchy ? "+ " : go.activeSelf ? "- " : "x ");
            sb.Append(go.name).Append("  [");
            sb.Append(string.Join(", ", go.GetComponents<Component>()
                .Where(c => !(c is Transform) && !(c is CanvasRenderer))
                .Select(ComponentLabel)));
            sb.Append("]  ").Append(ScreenRect(t, cam));
            Graphic graphic = go.GetComponent<Graphic>();
            if (graphic != null)
            {
                sb.Append(graphic.raycastTarget ? "  raycastTarget" : "  no-raycast");
            }
            sb.AppendLine();

            if (depth >= TreeDepth)
            {
                return;
            }
            int shown = Math.Min(t.childCount, MaxChildrenPerNode);
            for (int i = 0; i < shown; i++)
            {
                Tree(sb, t.GetChild(i), cam, depth + 1);
            }
            if (t.childCount > shown)
            {
                sb.Append(' ', 4 + depth * 2).AppendLine("... " + (t.childCount - shown) + " more children");
            }
        }

        private static string ComponentLabel(Component c)
        {
            if (c == null)
            {
                return "<missing script>";
            }
            string name = c.GetType().Name;
            if (c is CanvasGroup g)
            {
                name += " a=" + F(g.alpha);
            }
            return c is Behaviour b && !b.enabled ? name + " (disabled)" : name;
        }

        // ---- canvases and visibility groups ----

        private static void Canvases(StringBuilder sb)
        {
            foreach (Canvas canvas in FindInScene(typeof(Canvas)).Cast<Canvas>())
            {
                sb.AppendLine((canvas.gameObject.activeInHierarchy ? "+ " : "x ") + PathOf(canvas.transform) + "  " + Describe(canvas));
            }
        }

        private static void Scalers(StringBuilder sb)
        {
            foreach (CanvasScalerWorkaround s in FindInScene(typeof(CanvasScalerWorkaround)).Cast<CanvasScalerWorkaround>())
            {
                sb.AppendLine((s.isActiveAndEnabled ? "+ " : "x ") + PathOf(s.transform) + "  CanvasScalerWorkaround mode=" + s.uiScaleMode
                    + " scaleFactor=" + F(s.scaleFactor) + " reference=" + V(s.referenceResolution)
                    + " match=" + s.screenMatchMode + "/" + F(s.matchWidthOrHeight) + CanvasFactor(s));
            }
            foreach (CanvasScaler s in FindInScene(typeof(CanvasScaler)).Cast<CanvasScaler>())
            {
                sb.AppendLine((s.isActiveAndEnabled ? "+ " : "x ") + PathOf(s.transform) + "  CanvasScaler mode=" + s.uiScaleMode
                    + " scaleFactor=" + F(s.scaleFactor) + " reference=" + V(s.referenceResolution)
                    + " match=" + s.screenMatchMode + "/" + F(s.matchWidthOrHeight) + CanvasFactor(s));
            }
        }

        private static string CanvasFactor(Component scaler)
        {
            Canvas canvas = scaler.GetComponent<Canvas>();
            return canvas == null ? "" : " -> canvas.scaleFactor=" + F(canvas.scaleFactor);
        }

        private static void VisibilityViews(StringBuilder sb)
        {
            FieldInfo flag = typeof(UIVisibilityView).GetField("UIVisibilityFlag", AnyInstance);
            FieldInfo group = typeof(UIVisibilityView).GetField("m_CanvasGroup", AnyInstance);
            foreach (Component view in FindInScene(typeof(UIVisibilityView)))
            {
                var g = group?.GetValue(view) as CanvasGroup;
                sb.AppendLine((view.gameObject.activeInHierarchy ? "+ " : "x ") + PathOf(view.transform)
                    + "  flags=" + (flag?.GetValue(view) ?? "<field not found>")
                    + "  group: " + (g == null ? "<none>" : (g.transform == view.transform ? "(self)" : PathOf(g.transform)) + " " + Describe(g)));
            }
        }

        // ---- key bindings ----

        private static void KeyBindings(StringBuilder sb)
        {
            FieldInfo field = typeof(KeyboardAccess).GetField("m_Bindings", AnyInstance);
            if (field == null)
            {
                throw new MissingFieldException("KeyboardAccess", "m_Bindings");
            }
            var bindings = (IEnumerable<KeyboardAccess.Binding>)field.GetValue(GetGame().Keyboard);
            List<KeyboardAccess.Binding> all = bindings.ToList();

            var clashes = all.Where(b => b.Key == Main.HotkeyKey && b.IsCtrlDown && b.IsShiftDown && !b.IsAltDown)
                .Select(b => b.Name).Distinct().ToList();
            sb.AppendLine("Bindings that clash with this mod's " + Main.HotkeyText + ": "
                + (clashes.Count == 0 ? "none" : string.Join(", ", clashes)));
            sb.AppendLine("Format: keys | name | trigger | game modes");

            // The game registers each binding once per game mode.
            var lines = all
                .GroupBy(b => (Keys: KeysOf(b), b.Name, b.TriggerType))
                .OrderBy(g => g.First().Key.ToString(), StringComparer.Ordinal)
                .ThenBy(g => g.Key.Keys, StringComparer.Ordinal)
                .ThenBy(g => g.Key.Name, StringComparer.Ordinal);
            foreach (var g in lines)
            {
                sb.AppendLine(g.Key.Keys + " | " + g.Key.Name + " | " + g.Key.TriggerType + " | "
                    + string.Join(",", g.Select(b => b.GameMode?.ToString()).Distinct()));
            }
        }

        private static string KeysOf(KeyboardAccess.Binding b)
        {
            return (b.IsCtrlDown ? "Ctrl+" : "") + (b.IsAltDown ? "Alt+" : "") + (b.IsShiftDown ? "Shift+" : "") + b.Key
                + (b.Side == KeyboardAccess.ModificationSide.Any ? "" : " (" + b.Side + " modifiers)");
        }

        // ---- helpers ----

        private static bool IsAnimator(Component c)
        {
            return c != null && (c is IUIAnimator || c is Animator);
        }

        private static string DescribeAnimator(Component c)
        {
            string text = c.GetType().Name;
            if (c is MoveAnimator m)
            {
                text += " relative=" + m.Relatively;
                if (m.MoveByX && m.MovePartX != null)
                {
                    text += " x: shown=" + F(m.MovePartX.AppearPosition) + " hidden=" + F(m.MovePartX.DisappearPosition);
                }
                if (m.MoveByY && m.MovePartY != null)
                {
                    text += " y: shown=" + F(m.MovePartY.AppearPosition) + " hidden=" + F(m.MovePartY.DisappearPosition);
                }
            }
            return c is Behaviour b && !b.enabled ? text + " (disabled)" : text;
        }

        private static string Describe(CanvasGroup g)
        {
            return "alpha=" + F(g.alpha) + " blocksRaycasts=" + g.blocksRaycasts + " interactable=" + g.interactable
                + " ignoreParentGroups=" + g.ignoreParentGroups + (g.enabled ? "" : " (disabled)");
        }

        private static string Describe(Canvas c)
        {
            Camera cam = c.worldCamera;
            return "renderMode=" + c.renderMode + " sortingOrder=" + c.sortingOrder + " sortingLayer=" + c.sortingLayerName
                + " overrideSorting=" + c.overrideSorting + " enabled=" + c.enabled + " root=" + c.isRootCanvas
                + " scaleFactor=" + F(c.scaleFactor)
                + " camera=" + (cam == null ? "<none>" : cam.name + " " + cam.pixelWidth + "x" + cam.pixelHeight);
        }

        /// <summary>The camera to project with, or null when the canvas already works in screen pixels.</summary>
        private static Camera CameraFor(Canvas canvas)
        {
            if (canvas == null)
            {
                return null;
            }
            Canvas root = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
            switch (root.renderMode)
            {
                case RenderMode.ScreenSpaceOverlay:
                    return null;
                case RenderMode.WorldSpace:
                    return root.worldCamera != null ? root.worldCamera : Camera.main;
                default:
                    return root.worldCamera;
            }
        }

        private static string ScreenRect(Transform t, Camera cam)
        {
            if (!(t is RectTransform rt))
            {
                return "(no RectTransform)";
            }
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            float w = Mathf.Max(1, Screen.width) / 100f;
            float h = Mathf.Max(1, Screen.height) / 100f;
            return "x=" + P(min.x) + ".." + P(max.x) + " y=" + P(min.y) + ".." + P(max.y)
                + " (" + P(max.x - min.x) + " x " + P(max.y - min.y) + ")"
                + " [" + P(min.x / w) + ".." + P(max.x / w) + "%, " + P(min.y / h) + ".." + P(max.y / h) + "%]";
        }

        private static string PathOf(Transform t, Transform relativeTo = null)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null && p != relativeTo; p = p.parent)
            {
                path = p.name + "/" + path;
            }
            return path;
        }

        private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        private static string P(float v) => v.ToString("0", CultureInfo.InvariantCulture);

        private static string V(Vector2 v) => "(" + F(v.x) + ", " + F(v.y) + ")";
    }
}
