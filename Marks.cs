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
        internal float FadeAt;   // > 0 — метка снимается (fade-out)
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
                if (_marks[num].Kind == kind)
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
                // Метка, которая уже гасла, оживает, а не догорает.
                _marks[num].FadeAt = 0f;
            }
            else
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
            int index = IndexOf(key);
            // Гаснущая метка уже не считается поставленной: иначе 0.2 с после
            // снятия повторный ПКМ не открывает меню.
            return index >= 0 && _marks[index].FadeAt <= 0f;
        }

        internal static void Remove(string key, string reason)
        {
            int index = IndexOf(key);
            if (index >= 0)
            {
                FadeOut(index, reason);
            }
        }

        private static void FadeOut(int index, string reason)
        {
            if (index < 0 || index >= _marks.Count)
            {
                return;
            }
            PlacedMark placedMark = _marks[index];
            if (placedMark.FadeAt > 0f)
            {
                return;
            }
            placedMark.FadeAt = Time.realtimeSinceStartup;
            if (Plugin.Diagnostics.Value)
            {
                Plugin.Log.LogInfo(Describe("-", placedMark.Kind, placedMark.Target) + " reason=" + reason);
            }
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
            float now = Time.realtimeSinceStartup;
            for (int num = _marks.Count - 1; num >= 0; num--)
            {
                if (_marks[num].FadeAt > 0f && now - _marks[num].FadeAt >= 0.2f)
                {
                    _marks.RemoveAt(num);
                }
            }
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
            // Размер метки — доля ширины карты (0.52), как в эталоне.
            // Настройка Size работает множителем: 56 (по умолчанию) даёт ровно 0.52.
            float sizeScale = Plugin.MarkSize.Value / 56f;
            for (int i = 0; i < _marks.Count; i++)
            {
                MarkTarget target = _marks[i].Target;
                Rect rect;
                Camera camera;
                if (target != null && !(target.Anchor == null) && (!MarkMenu.IsOpen || !(MarkMenu.TargetKey == target.Key)) && Projection.TryScreenRect(target.Anchor, target.Body, target.Mesh, out rect, out camera))
                {
                    float size = Mathf.Clamp(rect.width * 0.52f * sizeScale, 20f * num, 180f * num);
                    // Метка садится на верхний правый угол портрета, с лёгким нахлёстом на рамку.
                    float centerX = Mathf.Clamp(rect.center.x + rect.width * 0.35f, size * 0.5f, (float)Screen.width - size * 0.5f);
                    float centerY = Mathf.Clamp(rect.center.y + rect.height * 0.42f, size * 0.55f, (float)Screen.height - size * 0.55f);
                    float alpha = 1f;
                    float num3 = Time.realtimeSinceStartup - _marks[i].Born;
                    if (num3 < 0.12f)
                    {
                        alpha = Mathf.Clamp01(num3 / 0.12f);
                    }
                    if (_marks[i].FadeAt > 0f)
                    {
                        alpha *= Mathf.Clamp01(1f - (Time.realtimeSinceStartup - _marks[i].FadeAt) / 0.2f);
                    }
                    // tailTilt = 0 — вариант с хвостом из левого нижнего угла влево-вниз,
                    // то есть хвост смотрит на карту, а не от неё.
                    DrawAt(centerX, centerY, size, _marks[i].Kind, alpha);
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
