using System;
using UnityEngine;

namespace BgMarks
{
    // Меню метки: четыре пузырька над курсором — ✅ ❌ ❓ и «убрать».
    //
    // Открывается правой кнопкой по существу, карте таверны, заклинанию или кнопке. Мышь
    // при этом остаётся над доской, поэтому случайный клик по пузырьку попадает в пустое
    // место, а не в карту.
    internal static class MarkMenu
    {
        private static readonly MarkKind[] Kinds =
        {
            MarkKind.Yes,
            MarkKind.No,
            MarkKind.Question,
            MarkKind.None
        };

        private static readonly Rect[] Rects = new Rect[4];

        private static bool _open;
        private static Vector2 _anchor;
        private static MarkTarget _target;
        private static float _size;

        internal static bool IsOpen { get { return _open; } }

        internal static void Handle()
        {
            if (_open && _target != null && _target.Anchor == null) Close();

            if (Input.GetMouseButtonDown(1) && Plugin.ModifierHeld())
            {
                Vector2 mouse = Input.mousePosition;
                MarkTarget target = Targets.Find(mouse);

                if (target != null)
                {
                    Open(target, mouse);
                }
                else
                {
                    // Пустое место или объект, который метке не подходит: строка в логе
                    // показывает, что именно не пропустил allowlist (P0-3).
                    if (Plugin.Diagnostics.Value)
                        Plugin.Log.LogInfo("mark! blocked=" + (Targets.Reject ?? "no-target"));

                    if (_open) Close();
                }
            }

            if (!_open) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }

            Layout();

            if (Input.GetMouseButtonDown(0))
            {
                Vector2 mouse = Input.mousePosition;

                for (int i = 0; i < Rects.Length; i++)
                {
                    if (!Rects[i].Contains(mouse)) continue;

                    Marks.Apply(Kinds[i], _target);
                    Close();
                    return;
                }

                Close();
            }
        }

        private static void Open(MarkTarget target, Vector2 anchor)
        {
            _target = target;
            _anchor = anchor;
            _open = true;

            // Пока меню открыто, игра не должна слышать левую кнопку: иначе клик по пузырьку
            // одновременно тянет карту, на которую наведён курсор.
            Game.SetGameInputBlocked(true);

            if (Plugin.Diagnostics.Value)
                Plugin.Log.LogInfo("меню метки: " + Targets.Path(target.Anchor) + " ключ " + target.Key);
        }

        internal static void Close()
        {
            if (_open) Game.SetGameInputBlocked(false);

            _open = false;
            _target = null;
        }

        private static void Layout()
        {
            float unit = Screen.height / 1080f;
            _size = Mathf.Clamp(Plugin.MarkSize.Value * unit, 20f, 180f) * 1.15f;

            float gap = _size * 0.14f;
            float total = Rects.Length * _size + (Rects.Length - 1) * gap;

            float x = Mathf.Clamp(_anchor.x - total * 0.5f, _size * 0.1f,
                Mathf.Max(_size * 0.1f, Screen.width - total - _size * 0.1f));
            float y = Mathf.Clamp(_anchor.y + _size * 0.55f, _size * 0.15f,
                Mathf.Max(_size * 0.15f, Screen.height - _size * 1.1f));

            for (int i = 0; i < Rects.Length; i++)
                Rects[i] = new Rect(x + i * (_size + gap), y, _size, _size);
        }

        internal static void Draw()
        {
            if (!_open) return;

            Layout();

            Vector2 mouse = Input.mousePosition;

            for (int i = 0; i < Rects.Length; i++)
            {
                Rect rect = Rects[i];
                bool hovered = rect.Contains(mouse);
                float size = hovered ? _size * 1.08f : _size;

                Marks.DrawAt(
                    rect.center.x,
                    rect.center.y,
                    size,
                    Kinds[i],
                    hovered ? 1f : 0.94f);
            }
        }
    }
}
