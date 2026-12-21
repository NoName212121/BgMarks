using System;
using System.Collections.Generic;
using UnityEngine;

namespace BgMarks
{
    internal sealed class PlacedMark
    {
        internal MarkKind Kind;
        internal MarkTarget Target;
    }

    // Сами метки: что где стоит и как это нарисовать.
    //
    // Метка не «приклеена» к пикселям экрана и не к объекту в сцене напрямую: у карт ключ —
    // номер сущности, поэтому метка переезжает вместе с существом (таверна → рука → стол),
    // а у кнопок — сам объект. Каждый кадр позиция пересчитывается из габаритов объекта.
    internal static class Marks
    {
        private static readonly List<PlacedMark> _marks = new List<PlacedMark>();

        internal static int Count { get { return _marks.Count; } }

        internal static void Apply(MarkKind kind, MarkTarget target)
        {
            if (target == null || string.IsNullOrEmpty(target.Key)) return;

            int index = IndexOf(target.Key);

            if (index >= 0)
            {
                // Повторный клик по тому же значку снимает метку — как в Дуэтах.
                if (kind == MarkKind.None || _marks[index].Kind == kind)
                {
                    _marks.RemoveAt(index);
                    return;
                }

                _marks[index].Kind = kind;
                _marks[index].Target = target;
                return;
            }

            if (kind == MarkKind.None) return;

            PlacedMark mark = new PlacedMark();
            mark.Kind = kind;
            mark.Target = target;
            _marks.Add(mark);

            if (Plugin.Diagnostics.Value)
                Plugin.Log.LogInfo("метка " + kind + " → " + target.Key + " (" + Targets.Path(target.Anchor) + ")");
        }

        private static int IndexOf(string key)
        {
            for (int i = 0; i < _marks.Count; i++)
            {
                MarkTarget target = _marks[i].Target;
                if (target != null && target.Key == key) return i;
            }
            return -1;
        }

        internal static void ClearAll(string reason)
        {
            if (_marks.Count == 0) return;

            if (Plugin.Diagnostics.Value)
                Plugin.Log.LogInfo("метки сброшены (" + reason + "), было " + _marks.Count.ToString());

            _marks.Clear();
        }

        // Раз в кадр: выкинуть метки с исчезнувшими объектами и с подменёнными сущностями
        // (реролл таверны переиспользует объекты карт под новые существа).
        internal static void Tick()
        {
            for (int i = _marks.Count - 1; i >= 0; i--)
            {
                MarkTarget target = _marks[i].Target;
                if (target == null || target.Anchor == null)
                {
                    _marks.RemoveAt(i);
                    continue;
                }

                if (!target.Card) continue;

                int id = Game.EntityId(target.Anchor);
                if (id > 0 && id != target.EntityId)
                    _marks.RemoveAt(i);
            }
        }

        internal static void Draw()
        {
            if (_marks.Count == 0) return;

            float unit = Screen.height / 1080f;
            float size = Mathf.Clamp(Plugin.MarkSize.Value * unit, 20f, 180f) * 0.92f;

            for (int i = 0; i < _marks.Count; i++)
            {
                MarkTarget target = _marks[i].Target;
                if (target == null || target.Anchor == null) continue;

                Rect rect;
                Camera camera;
                if (!Projection.TryScreenRect(target.Anchor, target.Body, target.Mesh, out rect, out camera))
                    continue;

                float cx = Mathf.Clamp(rect.center.x, size * 0.5f, Screen.width - size * 0.5f);
                float cy = Mathf.Clamp(rect.yMax + size * 0.52f, size * 0.55f, Screen.height - size * 0.55f);

                DrawAt(cx, cy, size, _marks[i].Kind, 1f);
            }
        }

        internal static void DrawAt(float centerX, float centerY, float size, MarkKind kind, float alpha)
        {
            Texture2D texture = Bubbles.For(kind);
            if (texture == null) return;

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            GUI.DrawTexture(new Rect(
                    centerX - size * 0.5f,
                    Screen.height - centerY - size * 0.5f,
                    size, size),
                texture, ScaleMode.StretchToFill, true);

            GUI.color = previous;
        }
    }
}
