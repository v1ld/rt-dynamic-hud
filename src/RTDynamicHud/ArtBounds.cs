using Kingmaker.Code.UI.MVVM.View.Party.PC;
using UnityEngine;
using UnityEngine.UI;

namespace RTDynamicHud
{
    /// <summary>
    /// Screen rectangle of what a panel draws. The views' own rectangles do not match their art:
    /// the action bar's covers the whole screen, the menu bar's is shorter than its background.
    /// </summary>
    internal static class ArtBounds
    {
        private static readonly Vector3[] s_Corners = new Vector3[4];

        private static Camera s_Camera;
        private static Vector2 s_Min;
        private static Vector2 s_Max;

        /// <summary>False when nothing is visible on the screen.</summary>
        internal static bool Measure(Transform root, Camera camera, out Rect bounds)
        {
            s_Camera = camera;
            s_Min = new Vector2(float.MaxValue, float.MaxValue);
            s_Max = new Vector2(float.MinValue, float.MinValue);
            Visit(root, true, new Rect(0f, 0f, Screen.width, Screen.height));
            s_Camera = null;
            bounds = Rect.MinMaxRect(s_Min.x, s_Min.y, s_Max.x, s_Max.y);
            return s_Max.x > s_Min.x && s_Max.y > s_Min.y;
        }

        private static void Visit(Transform t, bool isRoot, Rect clip)
        {
            if (!t.gameObject.activeSelf)
            {
                return;
            }
            // The game hides many parts with alpha only. The root is exempt from both checks: its
            // group may be 0 because of us.
            if (!isRoot)
            {
                if (t.TryGetComponent(out CanvasGroup group) && group.enabled && group.alpha < 0.05f)
                {
                    return;
                }
                if (t.TryGetComponent(out UnitBarkPartView _))
                {
                    return;
                }
            }

            if (t is RectTransform rt)
            {
                bool hasGraphic = t.TryGetComponent(out Graphic graphic) && graphic.enabled;
                bool masks = (t.TryGetComponent(out Mask mask) && mask.enabled)
                    || (t.TryGetComponent(out RectMask2D rectMask) && rectMask.enabled);
                if (hasGraphic || masks)
                {
                    Rect rect = Intersect(ScreenRect(rt), clip);
                    if (hasGraphic && graphic.color.a > 0.02f && !IsBackdrop(t, rect))
                    {
                        Add(rect);
                    }
                    if (masks)
                    {
                        clip = rect;
                    }
                }
            }

            if (clip.width <= 0f || clip.height <= 0f)
            {
                return;
            }
            for (int i = 0; i < t.childCount; i++)
            {
                Visit(t.GetChild(i), false, clip);
            }
        }

        /// <summary>Click catchers over the whole screen, and the soft glow around the portraits.</summary>
        private static bool IsBackdrop(Transform t, Rect rect)
        {
            // Width first: reading a name allocates a string.
            return rect.width > Screen.width * 0.1f
                && ((rect.width > Screen.width * 0.8f && rect.height > Screen.height * 0.8f) || t.name == "Glow");
        }

        private static void Add(Rect rect)
        {
            if (rect.width > 0f && rect.height > 0f)
            {
                s_Min = Vector2.Min(s_Min, rect.min);
                s_Max = Vector2.Max(s_Max, rect.max);
            }
        }

        private static Rect ScreenRect(RectTransform rt)
        {
            rt.GetWorldCorners(s_Corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(s_Camera, s_Corners[0]);
            Vector2 max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(s_Camera, s_Corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>Zero or negative size when the two do not overlap.</summary>
        private static Rect Intersect(Rect a, Rect b)
        {
            return Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
                Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
        }
    }
}
