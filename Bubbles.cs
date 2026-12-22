using System;
using System.Collections.Generic;
using UnityEngine;

// Пузырьки и значки, запечённые кодом (ни одного файла-ресурса).

namespace BgMarks
{
    internal enum MarkKind
    {
        None = 0,
        Yes = 1,
        No = 2,
        Question = 3
    }

    internal static class Bubbles
    {
        private const int Size = 128;

        private const float DegToRad = (float)Math.PI / 180f;

        private const int MaxTilt = 65;

        private static readonly Dictionary<int, Texture2D> _cache = new Dictionary<int, Texture2D>();

        private static readonly Color Outline = new Color(0.16f, 0.12f, 0.09f);

        private static readonly Color Paper = new Color(0.95f, 0.92f, 0.84f);

        internal static Texture2D For(MarkKind kind)
        {
            return For(kind, 0f);
        }

        internal static Texture2D For(MarkKind kind, float tailTilt)
        {
            int num = (int)Math.Round((double)tailTilt / 5.0) * 5;
            if (num > 65)
            {
                num = 65;
            }
            if (num < -65)
            {
                num = -65;
            }
            int key = (int)kind * 1000 + (num + 100);
            Texture2D value;
            if (_cache.TryGetValue(key, out value) && value != null)
            {
                return value;
            }
            value = Build(kind, num, 128);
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
            under = Over(under, Outline, Coverage(num + 0.06f, aa));
            under = Over(under, Paper, Coverage(num, aa));
            float num2 = IconShape(kind, x, y);
            under = Over(under, Outline, Coverage(num2 + 0.038f, aa));
            return Over(under, IconColor(kind), Coverage(num2, aa));
        }

        private static Color IconColor(MarkKind kind)
        {
            switch (kind)
            {
            case MarkKind.Yes:
                return new Color(0.2f, 0.7f, 0.1f);
            case MarkKind.No:
                return new Color(0.8f, 0.15f, 0.09f);
            case MarkKind.Question:
                return new Color(0.78f, 0.54f, 0.11f);
            default:
                return new Color(0.42f, 0.39f, 0.35f);
            }
        }

        private static float BubbleShape(float x, float y, float tilt)
        {
            float a = RoundBox(x, y - 0.12f, 0.74f, 0.55f, 0.26f);
            float b = TailShape(x, y, tilt);
            return Mathf.Min(a, b);
        }

        private static float TailShape(float x, float y, float tilt)
        {
            float f = tilt * ((float)Math.PI / 180f);
            float num = Mathf.Sin(f);
            float num2 = 0f - Mathf.Cos(f);
            float num3 = 0.4f * num;
            float num4 = -0.26f;
            float num5 = 0.17f;
            float num6 = (0f - num2) * num5;
            float num7 = num * num5;
            float num8 = 0.62f;
            return Triangle(x, y, num3 - num6, num4 - num7, num3 + num6, num4 + num7, num3 + num * num8, num4 + num2 * num8);
        }

        private static float IconShape(MarkKind kind, float px, float py)
        {
            float py2 = py - 0.12f;
            switch (kind)
            {
            case MarkKind.Yes:
                return Mathf.Min(Segment(px, py2, -0.26f, 0f, -0.05f, -0.23f) - 0.088f, Segment(px, py2, -0.05f, -0.23f, 0.29f, 0.27f) - 0.088f);
            case MarkKind.No:
                return Mathf.Min(Segment(px, py2, -0.24f, -0.24f, 0.24f, 0.24f) - 0.082f, Segment(px, py2, -0.24f, 0.24f, 0.24f, -0.24f) - 0.082f);
            case MarkKind.Question:
                return Mathf.Min(Arc(px, py2, 0f, 0.255f, 0.155f, 15f, 200f) - 0.058f, Mathf.Min(Segment(px, py2, 0.12f, 0.3f, 0.005f, 0.03f) - 0.058f, Circle(px, py2, 0.005f, -0.175f, 0.068f)));
            default:
                return Mathf.Min(Segment(px, py2, -0.15f, -0.15f, 0.15f, 0.15f) - 0.055f, Segment(px, py2, -0.15f, 0.15f, 0.15f, -0.15f) - 0.055f);
            }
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
            float num3 = Mathf.Atan2(num2, num) * 57.29578f;
            float num4 = Mathf.Repeat(to - from, 360f);
            float num5 = Mathf.Repeat(num3 - from, 360f);
            if (num5 <= num4)
            {
                return Mathf.Abs(Mathf.Sqrt(num * num + num2 * num2) - radius);
            }
            float f = from * ((float)Math.PI / 180f);
            float f2 = to * ((float)Math.PI / 180f);
            return Mathf.Min(Distance(px, py, cx + Mathf.Cos(f) * radius, cy + Mathf.Sin(f) * radius), Distance(px, py, cx + Mathf.Cos(f2) * radius, cy + Mathf.Sin(f2) * radius));
        }

        private static float Triangle(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float num = Mathf.Min(Segment(px, py, ax, ay, bx, by), Mathf.Min(Segment(px, py, bx, by, cx, cy), Segment(px, py, cx, cy, ax, ay)));
            return (!SameSide(px, py, ax, ay, bx, by, cx, cy) || !SameSide(px, py, bx, by, cx, cy, ax, ay) || !SameSide(px, py, cx, cy, ax, ay, bx, by)) ? num : (0f - num);
        }

        private static bool SameSide(float px, float py, float ax, float ay, float bx, float by, float rx, float ry)
        {
            float num = (bx - ax) * (py - ay) - (by - ay) * (px - ax);
            float num2 = (bx - ax) * (ry - ay) - (by - ay) * (rx - ax);
            return num * num2 >= 0f;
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
            return new Color((over.r * alpha + under.r * under.a * (1f - alpha)) / num, (over.g * alpha + under.g * under.a * (1f - alpha)) / num, (over.b * alpha + under.b * under.a * (1f - alpha)) / num, num);
        }
    }
}
