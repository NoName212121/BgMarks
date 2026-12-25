using System;
using System.Collections.Generic;
using UnityEngine;

// Пузырьки и значки в стиле «облака» из Дуэтов: плотный тёмный контур,
// нейтральный пергамент с градиентом и светлой фаской, мягкая тень
// и изогнутый хвост, повёрнутый к цели.
// Всё по-прежнему рисуется кодом: ни одного файла-ресурса.
//
// Хвост задаётся углом tailAngle (градусы, 0 — вниз, 90 — вправо,
// 180 — вверх, -90 — влево). Так пузырёк меню всегда показывает хвостом
// на центр кластера, а одиночная метка — на карту.

namespace BgMarks
{
    internal enum MarkKind
    {
        Yes = 1,
        No = 2,
        Question = 3,
        Pin = 4
    }

    internal static class Bubbles
    {
        private const int Size = 160;

        private const float DegToRad = (float)Math.PI / 180f;

        private const int MaxAngle = 180;

        // Геометрия пузыря в нормированных координатах (x, y в [-1, 1], y вверх).
        private const float CenterY = 0.18f;
        private const float HalfX = 0.62f;
        private const float HalfY = 0.52f;
        private const float Radius = 0.33f;

        private const float OutlineWidth = 0.070f;

        // Толщина обводки значка: ~2.5–3 px при размере метки на экране.
        private const float IconOutlineWidth = 0.060f;

        private static readonly Dictionary<int, Texture2D> _cache = new Dictionary<int, Texture2D>();

        // Палитра: тёмно-коричневый контур, нейтральный пергамент.
        private static readonly Color Outline = new Color(0.169f, 0.118f, 0.078f);       // #2B1E14

        private static readonly Color PaperTop = new Color(0.949f, 0.937f, 0.914f);     // #F2EFE9

        private static readonly Color PaperBottom = new Color(0.863f, 0.839f, 0.792f);  // #DCD6CA

        private static readonly Color Bevel = new Color(1f, 1f, 1f, 1f);

        private static readonly Color Shadow = new Color(0.10f, 0.07f, 0.04f, 0.26f);

        private static readonly Color IconOutline = new Color(0.118f, 0.078f, 0.047f);  // #1E140C

        internal static Texture2D For(MarkKind kind, float tailAngle)
        {
            int num = (int)Math.Round((double)tailAngle / 5.0) * 5;
            if (num > MaxAngle)
            {
                num = MaxAngle;
            }
            if (num < -MaxAngle)
            {
                num = -MaxAngle;
            }
            int key = (int)kind * 1000 + (num + 200);
            Texture2D value;
            if (_cache.TryGetValue(key, out value) && value != null)
            {
                return value;
            }
            value = Build(kind, num, Size);
            _cache[key] = value;
            return value;
        }

        private static Texture2D Build(MarkKind kind, int tilt, int size)
        {
            Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture2D.hideFlags = HideFlags.HideAndDontSave;
            texture2D.wrapMode = TextureWrapMode.Clamp;
            texture2D.filterMode = FilterMode.Bilinear;
            Color32[] array = new Color32[size * size];
            float aa = 2.2f / (float)size;
            for (int i = 0; i < size; i++)
            {
                float y = ((float)i + 0.5f) / (float)size * 2f - 1f;
                for (int j = 0; j < size; j++)
                {
                    float x = ((float)j + 0.5f) / (float)size * 2f - 1f;
                    array[i * size + j] = Shade(x, y, kind, tilt, aa);
                }
            }
            texture2D.SetPixels32(array);
            texture2D.Apply(false, false);
            return texture2D;
        }

        private static Color Shade(float x, float y, MarkKind kind, int tilt, float aa)
        {
            Color under = new Color(0f, 0f, 0f, 0f);
            float num = BubbleShape(x, y, tilt);

            // 1) Мягкая тень: та же форма, смещённая вниз-вправо.
            float sh = BubbleShape(x - 0.07f, y + 0.09f, tilt);
            under = Over(under, Shadow, Coverage(sh, 0.16f));

            // 2) Толстый тёмный контур.
            under = Over(under, Outline, Coverage(num - OutlineWidth, aa * 1.25f));

            // 3) Пергамент с вертикальным градиентом (сверху светлее).
            float t = Mathf.Clamp01((y - (CenterY - HalfY)) / (2f * HalfY));
            Color paper = Color.Lerp(PaperBottom, PaperTop, t);
            under = Over(under, paper, Coverage(num, aa));

            // 4) Тонкая светлая фаска по внутреннему краю — даёт объём.
            float bevel = Coverage(num + 0.050f, aa * 1.5f) - Coverage(num + 0.018f, aa * 1.5f);
            if (bevel > 0f)
            {
                under = Over(under, Bevel, 0.45f * bevel);
            }

            // 5) Значок с жирной обводкой.
            float icon = IconShape(kind, x, y);
            under = Over(under, IconOutline, Coverage(icon - IconOutlineWidth, aa * 1.25f));
            return Over(under, IconColor(kind), Coverage(icon, aa * 1.25f));
        }

        private static Color IconColor(MarkKind kind)
        {
            if (kind == MarkKind.Yes)
            {
                return new Color(0.22f, 0.63f, 0.10f);
            }
            if (kind == MarkKind.No)
            {
                return new Color(0.80f, 0.16f, 0.08f);
            }
            if (kind == MarkKind.Pin)
            {
                return new Color(0.13f, 0.45f, 0.80f);
            }
            return new Color(0.80f, 0.52f, 0.10f);
        }

        private static float BubbleShape(float x, float y, int tilt)
        {
            float a = RoundBox(x, y - CenterY, HalfX, HalfY, Radius);
            float b = TailShape(x, y, tilt);
            return Mathf.Min(a, b);
        }

        // Изогнутый сужающийся хвост, повёрнутый на угол tilt:
        // 0 — вниз (пузырь над целью), 180 — вверх (пузырь под целью),
        // 90 — вправо (пузырь слева), -90 — влево (пузырь справа).
        private static float TailShape(float x, float y, int tilt)
        {
            float f = (float)tilt * DegToRad;
            float dx = Mathf.Sin(f);
            float dy = 0f - Mathf.Cos(f);
            float ax = dx * 0.28f;
            float ay = CenterY + dy * 0.28f;
            float bx = dx * 0.80f;
            float by = CenterY + dy * 0.80f;
            float bend = 0.10f;
            float cx = dx * 0.56f - dy * bend;
            float cy = CenterY + dy * 0.56f + dx * bend;
            float best = float.MaxValue;
            for (int i = 0; i <= 16; i++)
            {
                float t = (float)i / 16f;
                float mt = 1f - t;
                float px = mt * mt * ax + 2f * mt * t * cx + t * t * bx;
                float py = mt * mt * ay + 2f * mt * t * cy + t * t * by;
                float w = 0.20f + (0.03f - 0.20f) * t;
                float d = Distance(x, y, px, py) - w;
                if (d < best)
                {
                    best = d;
                }
            }
            return best;
        }

        private static float IconShape(MarkKind kind, float px, float py)
        {
            float cy = py - CenterY;
            if (kind == MarkKind.Yes)
            {
                return Mathf.Min(Segment(px, cy, -0.34f, 0.00f, -0.07f, -0.26f) - 0.115f,
                    Segment(px, cy, -0.07f, -0.26f, 0.38f, 0.34f) - 0.115f);
            }
            if (kind == MarkKind.No)
            {
                return Mathf.Min(Segment(px, cy, -0.33f, -0.33f, 0.33f, 0.33f) - 0.110f,
                    Segment(px, cy, -0.33f, 0.33f, 0.33f, -0.33f) - 0.110f);
            }
            if (kind == MarkKind.Pin)
            {
                // Булавка: круглая головка, перекладина и ножка.
                return Mathf.Min(Circle(px, cy, 0f, 0.24f, 0.155f),
                    Mathf.Min(RoundBox(px, cy - 0.06f, 0.20f, 0.045f, 0.03f),
                        Segment(px, cy, 0f, -0.08f, 0f, -0.40f) - 0.045f));
            }
            // Знак "?" уменьшен на ~12%, чтобы дуга не вылезала за край пузыря.
            return Mathf.Min(Arc(px, cy, 0f, 0.205f, 0.205f, 15f, 205f) - 0.072f,
                Mathf.Min(Segment(px, cy, 0.132f, 0.326f, 0.005f, 0.035f) - 0.072f,
                    Circle(px, cy, 0f, -0.238f, 0.075f)));
        }

        private static float RoundBox(float px, float py, float halfX, float halfY, float radius)
        {
            float a = Mathf.Abs(px) - halfX + radius;
            float num = Mathf.Abs(py) - halfY + radius;
            float num2 = Mathf.Max(a, 0f);
            float num3 = Mathf.Max(num, 0f);
            return Mathf.Min(Mathf.Max(a, num), 0f) + Mathf.Sqrt(num2 * num2 + num3 * num3) - radius;
        }

        private static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float num = bx - ax;
            float num2 = by - ay;
            float num3 = px - ax;
            float num4 = py - ay;
            float num5 = num * num + num2 * num2;
            float num6 = ((!(num5 > 0f)) ? 0f : Mathf.Clamp01((num3 * num + num4 * num2) / num5));
            float num7 = num3 - num * num6;
            float num8 = num4 - num2 * num6;
            return Mathf.Sqrt(num7 * num7 + num8 * num8);
        }

        private static float Distance(float px, float py, float cx, float cy)
        {
            float num = px - cx;
            float num2 = py - cy;
            return Mathf.Sqrt(num * num + num2 * num2);
        }

        private static float Circle(float px, float py, float cx, float cy, float radius)
        {
            float num = px - cx;
            float num2 = py - cy;
            return Mathf.Sqrt(num * num + num2 * num2) - radius;
        }

        private static float Arc(float px, float py, float cx, float cy, float radius, float from, float to)
        {
            float num = px - cx;
            float num2 = py - cy;
            float num3 = Mathf.Atan2(num2, num) * 57.29577951308232f;
            float num4 = Mathf.Repeat(to - from, 360f);
            float num5 = Mathf.Repeat(num3 - from, 360f);
            if (num5 <= num4)
            {
                return Mathf.Abs(Mathf.Sqrt(num * num + num2 * num2) - radius);
            }
            float f = from * 0.017453292519943295f;
            float f2 = to * 0.017453292519943295f;
            return Mathf.Min(Distance(px, py, cx + Mathf.Cos(f) * radius, cy + Mathf.Sin(f) * radius),
                Distance(px, py, cx + Mathf.Cos(f2) * radius, cy + Mathf.Sin(f2) * radius));
        }

        private static float Coverage(float distance, float aa)
        {
            return Mathf.Clamp01(0.5f - distance / aa);
        }

        private static Color Over(Color under, Color over, float alpha)
        {
            if (alpha <= 0f)
            {
                return under;
            }
            float num = alpha + under.a * (1f - alpha);
            if (num <= 0f)
            {
                return new Color(0f, 0f, 0f, 0f);
            }
            return new Color((over.r * alpha + under.r * under.a * (1f - alpha)) / num,
                (over.g * alpha + under.g * under.a * (1f - alpha)) / num,
                (over.b * alpha + under.b * under.a * (1f - alpha)) / num, num);
        }
    }
}
