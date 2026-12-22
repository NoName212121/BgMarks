using System.Collections.Generic;
using UnityEngine;

// Хранилище меток и их отрисовка.

namespace BgMarks
{
    internal sealed class PlacedMark
    {
        internal MarkKind Kind;
        internal MarkTarget Target;
        internal float Born;
    }

    internal static class Marks
    {
        private static readonly List<PlacedMark> _marks = new List<PlacedMark>();

        internal static int Count
        {
            get
            {
                return _marks.Count;
            }
        }

        internal static void Apply(MarkKind kind, MarkTarget target)
        {
            if (target == null || string.IsNullOrEmpty(target.Key))
            {
                return;
            }
            int num = IndexOf(target.Key);
            if (num >= 0)
            {
                if (kind == MarkKind.None || _marks[num].Kind == kind)
                {
                    RemoveAt(num, "manual");
                    return;
                }
                if (Plugin.Diagnostics.Value)
                {
                    Plugin.Log.LogInfo(string.Concat(Describe("+", kind, target), " was=", _marks[num].Kind, " (замена)"));
                }
                _marks[num].Kind = kind;
                _marks[num].Target = target;
            }
            else if (kind != 0)
            {
                PlacedMark placedMark = new PlacedMark();
                placedMark.Kind = kind;
                placedMark.Target = target;
                placedMark.Born = Time.realtimeSinceStartup;
                _marks.Add(placedMark);
                if (Plugin.Diagnostics.Value)
                {
                    Plugin.Log.LogInfo(Describe("+", kind, target));
                }
            }
        }

        internal static bool Has(string key)
        {
            return !string.IsNullOrEmpty(key) && IndexOf(key) >= 0;
        }

        private static string Describe(string op, MarkKind kind, MarkTarget target)
        {
            if (target == null)
            {
                return string.Concat("mark", op, " kind=", kind, " key=-");
            }
            return string.Concat("mark", op, " kind=", kind, " key=", target.Key, " entity=", (target.EntityId <= 0) ? "-" : target.EntityId.ToString(), " type=", (!(target.Anchor != null)) ? "?" : target.Anchor.GetType().Name, " anchor=", Targets.Path(target.Anchor));
        }

        private static void RemoveAt(int index, string reason)
        {
            if (index >= 0 && index < _marks.Count)
            {
                PlacedMark placedMark = _marks[index];
                _marks.RemoveAt(index);
                if (Plugin.Diagnostics.Value)
                {
                    Plugin.Log.LogInfo(Describe("-", placedMark.Kind, placedMark.Target) + " reason=" + reason);
                }
            }
        }

        private static int IndexOf(string key)
        {
            for (int i = 0; i < _marks.Count; i++)
            {
                MarkTarget target = _marks[i].Target;
                if (target != null && target.Key == key)
                {
                    return i;
                }
            }
            return -1;
        }

        internal static void ClearAll(string reason)
        {
            if (_marks.Count == 0)
            {
                return;
            }
            if (Plugin.Diagnostics.Value)
            {
                for (int i = 0; i < _marks.Count; i++)
                {
                    PlacedMark placedMark = _marks[i];
                    if (placedMark != null && placedMark.Target != null)
                    {
                        Plugin.Log.LogInfo(Describe("-", placedMark.Kind, placedMark.Target) + " reason=" + reason);
                    }
                }
                Plugin.Log.LogInfo("метки сброшены (" + reason + "), было " + _marks.Count);
            }
            _marks.Clear();
        }

        internal static void Tick()
        {
            for (int num = _marks.Count - 1; num >= 0; num--)
            {
                MarkTarget target = _marks[num].Target;
                if (target == null || target.Anchor == null)
                {
                    RemoveAt(num, "object");
                }
                else if (target.Card)
                {
                    int num2 = Game.EntityId(target.Anchor);
                    if (num2 > 0 && num2 != target.EntityId)
                    {
                        RemoveAt(num, "entity " + target.EntityId + ">" + num2);
                    }
                }
            }
        }

        internal static void Draw()
        {
            if (_marks.Count == 0)
            {
                return;
            }
            float num = (float)Screen.height / 1080f;
            float num2 = Mathf.Clamp(Plugin.MarkSize.Value * num, 20f, 180f) * 0.92f;
            for (int i = 0; i < _marks.Count; i++)
            {
                MarkTarget target = _marks[i].Target;
                Rect rect;
                Camera camera;
                if (target != null && !(target.Anchor == null) && (!MarkMenu.IsOpen || !(MarkMenu.TargetKey == target.Key)) && Projection.TryScreenRect(target.Anchor, target.Body, target.Mesh, out rect, out camera))
                {
                    float centerX = Mathf.Clamp(rect.center.x, num2 * 0.5f, (float)Screen.width - num2 * 0.5f);
                    float centerY = Mathf.Clamp(rect.yMax + num2 * 0.52f, num2 * 0.55f, (float)Screen.height - num2 * 0.55f);
                    float alpha = 1f;
                    float num3 = Time.realtimeSinceStartup - _marks[i].Born;
                    if (num3 < 0.12f)
                    {
                        alpha = Mathf.Clamp01(num3 / 0.12f);
                    }
                    DrawAt(centerX, centerY, num2, _marks[i].Kind, alpha);
                }
            }
        }

        internal static void DrawAt(float centerX, float centerY, float size, MarkKind kind, float alpha)
        {
            DrawAt(centerX, centerY, size, kind, alpha, 0f);
        }

        internal static void DrawAt(float centerX, float centerY, float size, MarkKind kind, float alpha, float tailTilt)
        {
            Texture2D texture2D = Bubbles.For(kind, tailTilt);
            if (!(texture2D == null))
            {
                Color color = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(centerX - size * 0.5f, (float)Screen.height - centerY - size * 0.5f, size, size), texture2D, ScaleMode.StretchToFill, true);
                GUI.color = color;
            }
        }
    }
}
