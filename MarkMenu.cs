using System;
using UnityEngine;

// Колесо из пузырьков вокруг цели.

namespace BgMarks
{
    internal static class MarkMenu
    {
        private static readonly MarkKind[] Kinds = new MarkKind[3]
        {
            MarkKind.Question,
            MarkKind.Yes,
            MarkKind.No
        };

        // ❓ — слева сверху, ✅ — справа сверху, ❌ — по центру сверху.
        private static readonly float[] Angle = new float[3] { -58f, 58f, 0f };

        private static readonly float[] Tail = new float[3] { 58f, -58f, 0f };

        private const float DegToRad = (float)Math.PI / 180f;

        private static readonly Rect[] Rects = new Rect[3];

        private static bool _open;

        private static float _openedAt;

        private static MarkTarget _target;

        private static Vector2 _anchor;

        private static Rect _rect;

        private static bool _rectValid;

        private static float _size;

        private static bool _inputBlocked;

        private static int _unblockFrame = -1;

        internal static bool IsOpen
        {
            get
            {
                return _open;
            }
        }

        internal static string TargetKey
        {
            get
            {
                return (_target == null) ? null : _target.Key;
            }
        }

        internal static void Handle()
        {
            // По клику проверяем окна заново: кэш 0.2 с не должен пропускать
            // ПКМ сразу после открытия списка друзей или диалога.
            if (Input.GetMouseButtonDown(1))
            {
                Game.InvalidateOverlay();
            }
            // Окно клиента поверх доски: ПКМ принадлежит ему, мод молчит.
            if (Game.IsUiOverlayOpen())
            {
                if (Input.GetMouseButtonDown(1) && Plugin.Diagnostics.Value)
                {
                    Plugin.Log.LogInfo("mark! blocked=ui-overlay");
                }
                Close();
                return;
            }
            if (_open && (_target == null || _target.Anchor == null))
            {
                Close();
            }
            if (Input.GetMouseButtonDown(1) && Plugin.ModifierHeld())
            {
                Vector2 vector = Input.mousePosition;
                MarkTarget markTarget = Targets.Find(vector);
                if (markTarget != null)
                {
                    if (Marks.Has(markTarget.Key))
                    {
                        // Повторный ПКМ по уже помеченному объекту снимает метку
                        // и не открывает меню.
                        Marks.Remove(markTarget.Key, "ПКМ по метке");
                        if (_open)
                        {
                            Close();
                        }
                    }
                    else
                    {
                        Open(markTarget, vector);
                    }
                }
                else
                {
                    if (Plugin.Diagnostics.Value)
                    {
                        Plugin.Log.LogInfo("mark! blocked=" + (Targets.Reject ?? "no-target"));
                    }
                    if (_open)
                    {
                        Close();
                    }
                }
            }
            Hotkeys();
            if (!_open)
            {
                return;
            }
            Game.SetGameInputBlocked(true);
            _inputBlocked = true;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            Layout();
            if (!Input.GetMouseButtonDown(0))
            {
                return;
            }
            Vector2 point = Input.mousePosition;
            for (int i = 0; i < Rects.Length; i++)
            {
                if (Rects[i].Contains(point))
                {
                    Marks.Apply(Kinds[i], _target);
                    Close();
                    return;
                }
            }
            Close();
        }

        // 1/2/3 — поставить метку под курсором, 0 или Backspace — снять.
        private static void Hotkeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                ApplyHot(0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                ApplyHot(1);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                ApplyHot(2);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Backspace))
            {
                ApplyHot(-1);
            }
        }

        private static void ApplyHot(int index)
        {
            MarkTarget target = _target;
            if (!_open || target == null)
            {
                target = Targets.Find(Input.mousePosition);
            }
            if (target == null)
            {
                return;
            }
            if (index < 0)
            {
                Marks.Remove(target.Key, "горячая клавиша");
            }
            else
            {
                Marks.Apply(Kinds[index], target);
            }
            if (_open)
            {
                Close();
            }
        }

        private static void Open(MarkTarget target, Vector2 anchor)
        {
            _target = target;
            _anchor = anchor;
            _open = true;
            _openedAt = Time.realtimeSinceStartup;
            _rectValid = false;
            Rect rect;
            Camera camera;
            if (Projection.TryScreenRect(target.Anchor, target.Body, target.Mesh, out rect, out camera))
            {
                _rect = rect;
                _rectValid = true;
            }
            Game.SetGameInputBlocked(true);
            _inputBlocked = true;
            if (Plugin.Diagnostics.Value)
            {
                Plugin.Log.LogInfo("меню метки: " + Targets.Path(target.Anchor) + " ключ " + target.Key + ((!_rectValid) ? " (нет проекции, якорь по курсору)" : " (якорь по карте)"));
            }
        }

        // Разблокировка ввода отложена на 2 кадра после закрытия меню:
        // иначе клик по пузырю успевает дойти до игры и нажимает объект под ним.
        internal static void ReleaseInput()
        {
            if (_inputBlocked && !_open && Time.frameCount >= _unblockFrame)
            {
                Game.SetGameInputBlocked(false);
                _inputBlocked = false;
            }
        }

        internal static void Close()
        {
            if (_open)
            {
                _unblockFrame = Time.frameCount + 2;
            }
            _open = false;
            _target = null;
            _rectValid = false;
        }

        private static Rect CurrentRect()
        {
            Rect rect;
            Camera camera;
            if (_target != null && Projection.TryScreenRect(_target.Anchor, _target.Body, _target.Mesh, out rect, out camera))
            {
                _rect = rect;
                _rectValid = true;
            }
            if (_rectValid)
            {
                return _rect;
            }
            // Проекции нет — держим меню ровно на курсоре, без сдвига влево-вверх.
            return new Rect(_anchor.x - 45f, _anchor.y - 45f, 90f, 90f);
        }

        private static void Layout()
        {
            Rect rect = CurrentRect();
            float num = (float)Screen.height / 1080f;
            float value = Mathf.Clamp(Plugin.MarkSize.Value * num * 1.45f, 26f, 200f);
            float num2 = Mathf.Max(rect.width, 48f);
            float num3 = Mathf.Max(rect.height, 48f);
            value = (_size = Mathf.Clamp(value, num2 * 0.34f, num2 * 0.52f));
            float num4 = num2 * 0.6f;
            float num5 = num3 * 0.56f;
            float x = rect.center.x;
            float y = rect.center.y;
            for (int i = 0; i < Rects.Length; i++)
            {
                float f = Angle[i] * ((float)Math.PI / 180f);
                float num6 = x + Mathf.Sin(f) * num4;
                float num7 = y + Mathf.Cos(f) * num5;
                Rects[i] = new Rect(num6 - value * 0.5f, num7 - value * 0.5f, value, value);
            }
            ClampToScreen();
        }

        private static void ClampToScreen()
        {
            float num = float.MaxValue;
            float num2 = float.MaxValue;
            float num3 = float.MinValue;
            float num4 = float.MinValue;
            for (int i = 0; i < Rects.Length; i++)
            {
                Rect rect = Rects[i];
                if (rect.xMin < num)
                {
                    num = rect.xMin;
                }
                if (rect.yMin < num2)
                {
                    num2 = rect.yMin;
                }
                if (rect.xMax > num3)
                {
                    num3 = rect.xMax;
                }
                if (rect.yMax > num4)
                {
                    num4 = rect.yMax;
                }
            }
            float num5 = 0f;
            float num6 = 0f;
            float num7 = 4f;
            if (num < num7)
            {
                num5 = num7 - num;
            }
            else if (num3 > (float)Screen.width - num7)
            {
                num5 = (float)Screen.width - num7 - num3;
            }
            if (num2 < num7)
            {
                num6 = num7 - num2;
            }
            else if (num4 > (float)Screen.height - num7)
            {
                num6 = (float)Screen.height - num7 - num4;
            }
            if (num5 != 0f || num6 != 0f)
            {
                for (int j = 0; j < Rects.Length; j++)
                {
                    Rects[j] = new Rect(Rects[j].x + num5, Rects[j].y + num6, Rects[j].width, Rects[j].height);
                }
            }
        }

        internal static void Draw()
        {
            if (_open)
            {
                Layout();
                Vector2 point = Input.mousePosition;
                float num = Mathf.Clamp01((Time.realtimeSinceStartup - _openedAt) / 0.12f);
                float num2 = 1f - (1f - num) * (1f - num);
                float num3 = 0.7f + 0.3f * num2;
                for (int i = 0; i < Rects.Length; i++)
                {
                    Rect rect = Rects[i];
                    bool flag = rect.Contains(point);
                    float num4 = num3 * ((!flag) ? 1f : 1.08f);
                    Marks.DrawAt(rect.center.x, rect.center.y, _size * num4, Kinds[i], (!flag) ? 0.95f : 1f, Tail[i]);
                }
            }
        }
    }
}
