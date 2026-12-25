using System.Collections.Generic;
using UnityEngine;

// Хранилище меток и их отрисовка.
//
// Метка живёт, пока её карта лежит на доске или в таверне (зона PLAY / SETASIDE).
// Как только карта уходит в руку (купили), в сброс или сгорает — метка снимается:
// за картой в руку она больше не переезжает.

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

        // Есть ли живая булавка: только ради неё метки рисуются в бою.
        internal static bool HasPins
        {
            get
            {
                for (int i = 0; i < _marks.Count; i++)
                {
                    if (_marks[i].Kind == MarkKind.Pin && _marks[i].FadeAt <= 0f)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        // Размер метки в пикселях: настройка Size задана для 1080p и
        // масштабируется от высоты экрана, от размера карты не зависит.
        internal static float SizePx()
        {
            float scale = (float)Screen.height / 1080f;
            float value = Mathf.Clamp(Plugin.MarkSize.Value, 32f, 200f) * scale;
            return Mathf.Clamp(value, 24f, (float)Screen.height * 0.22f);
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
                    Plugin.Log.LogInfo(Describe("+", kind, target) + " size=" + Mathf.RoundToInt(SizePx()) + " screen=" + Screen.width + "x" + Screen.height);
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

        // keepPins = true — при начале боя стираются все метки, кроме булавок.
        internal static void ClearAll(string reason, bool keepPins = false)
        {
            if (_marks.Count == 0)
            {
                return;
            }
            if (!keepPins)
            {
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
                return;
            }
            int removed = 0;
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                PlacedMark placedMark = _marks[i];
                if (placedMark.Kind != MarkKind.Pin)
                {
                    if (Plugin.Diagnostics.Value && placedMark.Target != null)
                    {
                        Plugin.Log.LogInfo(Describe("-", placedMark.Kind, placedMark.Target) + " reason=" + reason + ", pin=keep");
                    }
                    _marks.RemoveAt(i);
                    removed++;
                }
            }
            if (Plugin.Diagnostics.Value && removed > 0)
            {
                Plugin.Log.LogInfo("метки сброшены (" + reason + "), снято " + removed + ", пинов осталось " + _marks.Count);
            }
        }

        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                if (_marks[i].FadeAt > 0f && now - _marks[i].FadeAt >= 0.2f)
                {
                    _marks.RemoveAt(i);
                }
            }
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                MarkTarget target = _marks[i].Target;
                if (target == null || target.Anchor == null)
                {
                    RemoveAt(i, "object");
                }
                else if (target.Card)
                {
                    int num = Game.EntityId(target.Anchor);
                    if (num > 0 && num != target.EntityId)
                    {
                        RemoveAt(i, "entity " + target.EntityId + ">" + num);
                    }
                    else
                    {
                        // Карта ушла с доски: куплена в руку, сброшена или сгорела.
                        // За картой в руку метка не едет — снимаем.
                        string zone = Game.ZoneOf(target.Anchor);
                        if (ZoneGone(zone))
                        {
                            RemoveAt(i, "зона " + zone);
                        }
                    }
                }
            }
        }

        // Зоны, в которых метка жить не должна: рука, колода, сброс, «убрано из игры».
        // PLAY — доска и таверна, SETASIDE — карты, отложенные на время боя
        // (там живут булавки, переживающие бой).
        private static bool ZoneGone(string zone)
        {
            if (string.IsNullOrEmpty(zone))
            {
                return false;
            }
            return zone != "PLAY" && zone != "SETASIDE";
        }

        internal static void Draw()
        {
            if (_marks.Count == 0)
            {
                return;
            }
            for (int i = 0; i < _marks.Count; i++)
            {
                MarkTarget target = _marks[i].Target;
                if (target == null || target.Anchor == null || !target.Anchor.gameObject.activeInHierarchy)
                {
                    continue;
                }
                if (MarkMenu.IsOpen && MarkMenu.TargetKey == target.Key)
                {
                    continue;
                }
                // В бою рисуются только булавки.
                if (Plugin.Phase != GamePhase.Shop && _marks[i].Kind != MarkKind.Pin)
                {
                    continue;
                }
                Rect rect;
                Camera camera;
                if (!Projection.TryScreenRect(target.Anchor, target.Body, target.Mesh, out rect, out camera))
                {
                    continue;
                }
                float size = SizePx();
                // Метка садится на верхний правый угол портрета, с лёгким нахлёстом на рамку.
                float centerX = Mathf.Clamp(rect.center.x + rect.width * 0.35f, size * 0.5f, (float)Screen.width - size * 0.5f);
                float centerY = Mathf.Clamp(rect.center.y + rect.height * 0.42f, size * 0.55f, (float)Screen.height - size * 0.55f);
                float alpha = 1f;
                float age = Time.realtimeSinceStartup - _marks[i].Born;
                if (age < 0.12f)
                {
                    alpha = Mathf.Clamp01(age / 0.12f);
                }
                if (_marks[i].FadeAt > 0f)
                {
                    alpha *= Mathf.Clamp01(1f - (Time.realtimeSinceStartup - _marks[i].FadeAt) / 0.2f);
                }
                // Хвост смотрит на центр карты.
                float tailAngle = Mathf.Atan2(rect.center.x - centerX, centerY - rect.center.y) * 57.29577951308232f;
                DrawAt(centerX, centerY, size, _marks[i].Kind, alpha, tailAngle);
            }
        }

        internal static void DrawAt(float centerX, float centerY, float size, MarkKind kind, float alpha)
        {
            DrawAt(centerX, centerY, size, kind, alpha, 0f);
        }

        internal static void DrawAt(float centerX, float centerY, float size, MarkKind kind, float alpha, float tailAngle)
        {
            Texture2D texture2D = Bubbles.For(kind, tailAngle);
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
