using System;
using System.Collections.Generic;
using UnityEngine;

namespace BgMarks
{
    internal enum MarkKind
    {
        None = 0,
        Yes = 1,
        No = 2,
        Question = 3
    }

    // Пузырьки и значки рисуются кодом, а не берутся из файлов.
    //
    // Так у мода нет ни одного ресурса рядом с DLL: нечего потерять, нечего подменять, и
    // шрифт искать не нужно — в клиенте Hearthstone API системных шрифтов вырезан, поэтому
    // обычный текст здесь превратился бы в пустые квадраты.
    //
    // Каждая картинка — маленькая RGBA-текстура, запечённая один раз при первом показе.
    internal static class Bubbles
    {
        private const int Size = 128;

        private static readonly Dictionary<int, Texture2D> _cache = new Dictionary<int, Texture2D>();

        private static readonly Color Outline = new Color(0.16f, 0.12f, 0.09f);
        private static readonly Color Paper = new Color(0.95f, 0.92f, 0.84f);

        internal static Texture2D For(MarkKind kind)
        {
            int key = (int)kind;
            Texture2D texture;
            if (_cache.TryGetValue(key, out texture) && texture != null) return texture;

            texture = Build(kind, Size);
            _cache[key] = texture;
            return texture;
        }

        private static Texture2D Build(MarkKind kind, int size)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            float aa = 2.2f / size;

            for (int y = 0; y < size; y++)
            {
                float v = ((y + 0.5f) / size) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float u = ((x + 0.5f) / size) * 2f - 1f;
                    pixels[y * size + x] = Shade(u, v, kind, aa);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Color Shade(float x, float y, MarkKind kind, float aa)
        {
            Color color = new Color(0f, 0f, 0f, 0f);

            float body = BubbleShape(x, y);
            color = Over(color, Outline, Coverage(body + 0.06f, aa));
            color = Over(color, Paper, Coverage(body, aa));

            float icon = IconShape(kind, x, y);
            color = Over(color, Outline, Coverage(icon + 0.038f, aa));
            color = Over(color, IconColor(kind), Coverage(icon, aa));

            return color;
        }

        private static Color IconColor(MarkKind kind)
        {
            switch (kind)
            {
                case MarkKind.Yes: return new Color(0.20f, 0.70f, 0.10f);
                case MarkKind.No: return new Color(0.80f, 0.15f, 0.09f);
                case MarkKind.Question: return new Color(0.78f, 0.54f, 0.11f);
                default: return new Color(0.42f, 0.39f, 0.35f);
            }
        }

        // ---------- форма пузыря ----------

        private static float BubbleShape(float x, float y)
        {
            float body = RoundBox(x, y - 0.12f, 0.74f, 0.55f, 0.26f);
            float tail = Triangle(x, y,
                -0.40f, -0.30f,
                 0.02f, -0.30f,
                -0.50f, -0.88f);
            return Mathf.Min(body, tail);
        }

        // ---------- значки ----------

        private static float IconShape(MarkKind kind, float px, float py)
        {
            float x = px;
            float y = py - 0.12f;

            switch (kind)
            {
                case MarkKind.Yes:
                    return Mathf.Min(
                        Segment(x, y, -0.26f, 0.00f, -0.05f, -0.23f) - 0.088f,
                        Segment(x, y, -0.05f, -0.23f, 0.29f, 0.27f) - 0.088f);

                case MarkKind.No:
                    return Mathf.Min(
                        Segment(x, y, -0.24f, -0.24f, 0.24f, 0.24f) - 0.082f,
                        Segment(x, y, -0.24f, 0.24f, 0.24f, -0.24f) - 0.082f);

                case MarkKind.Question:
                    return Mathf.Min(
                        Arc(x, y, 0f, 0.255f, 0.155f, 15f, 200f) - 0.058f,
                        Mathf.Min(
                            Segment(x, y, 0.12f, 0.30f, 0.005f, 0.03f) - 0.058f,
                            Circle(x, y, 0.005f, -0.175f, 0.068f)));

                default:
                    return Mathf.Min(
                        Segment(x, y, -0.15f, -0.15f, 0.15f, 0.15f) - 0.055f,
                        Segment(x, y, -0.15f, 0.15f, 0.15f, -0.15f) - 0.055f);
            }
        }

        // ---------- геометрия (всё в координатах [-1..1]) ----------

        private static float RoundBox(float px, float py, float halfX, float halfY, float radius)
        {
            float qx = Mathf.Abs(px) - halfX + radius;
            float qy = Mathf.Abs(py) - halfY + radius;
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Min(Mathf.Max(qx, qy), 0f) + Mathf.Sqrt(ox * ox + oy * oy) - radius;
        }

        private static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay;
            float wx = px - ax, wy = py - ay;
            float lengthSq = vx * vx + vy * vy;
            float t = lengthSq > 0f ? Mathf.Clamp01((wx * vx + wy * vy) / lengthSq) : 0f;
            float dx = wx - vx * t, dy = wy - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float Distance(float px, float py, float cx, float cy)
        {
            float dx = px - cx, dy = py - cy;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float Circle(float px, float py, float cx, float cy, float radius)
        {
            float dx = px - cx, dy = py - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - radius;
        }

        private static float Arc(float px, float py, float cx, float cy, float radius, float from, float to)
        {
            float dx = px - cx, dy = py - cy;
            float angle = Mathf.Atan2(dy, dx) * 57.29577951308232f;

            float sweep = Mathf.Repeat(to - from, 360f);
            float relative = Mathf.Repeat(angle - from, 360f);

            if (relative <= sweep)
                return Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - radius);

            float a0 = from * 0.017453292519943295f;
            float a1 = to * 0.017453292519943295f;
            return Mathf.Min(
                Distance(px, py, cx + Mathf.Cos(a0) * radius, cy + Mathf.Sin(a0) * radius),
                Distance(px, py, cx + Mathf.Cos(a1) * radius, cy + Mathf.Sin(a1) * radius));
        }

        private static float Triangle(float px, float py,
            float ax, float ay, float bx, float by, float cx, float cy)
        {
            float edge = Mathf.Min(
                Segment(px, py, ax, ay, bx, by),
                Mathf.Min(
                    Segment(px, py, bx, by, cx, cy),
                    Segment(px, py, cx, cy, ax, ay)));

            bool inside =
                SameSide(px, py, ax, ay, bx, by, cx, cy) &&
                SameSide(px, py, bx, by, cx, cy, ax, ay) &&
                SameSide(px, py, cx, cy, ax, ay, bx, by);

            return inside ? -edge : edge;
        }

        private static bool SameSide(float px, float py, float ax, float ay, float bx, float by,
            float rx, float ry)
        {
            float first = (bx - ax) * (py - ay) - (by - ay) * (px - ax);
            float second = (bx - ax) * (ry - ay) - (by - ay) * (rx - ax);
            return first * second >= 0f;
        }

        // ---------- отрисовка пикселя ----------

        private static float Coverage(float distance, float aa)
        {
            return Mathf.Clamp01(0.5f - distance / aa);
        }

        private static Color Over(Color under, Color over, float alpha)
        {
            if (alpha <= 0f) return under;

            float resultAlpha = alpha + under.a * (1f - alpha);
            if (resultAlpha <= 0f) return new Color(0f, 0f, 0f, 0f);

            return new Color(
                (over.r * alpha + under.r * under.a * (1f - alpha)) / resultAlpha,
                (over.g * alpha + under.g * under.a * (1f - alpha)) / resultAlpha,
                (over.b * alpha + under.b * under.a * (1f - alpha)) / resultAlpha,
                resultAlpha);
        }
    }
}
