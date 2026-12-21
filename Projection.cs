using System;
using UnityEngine;

namespace BgMarks
{
    // Где объект на экране.
    //
    // Hearthstone рисует доску 3D-камерой, а интерфейс — отдельным слоем, и «главная» камера
    // не всегда та, которой нужна метке. Поэтому камера не угадывается: для каждого объекта
    // берётся первая, которая реально видит его на экране. Это же спасает при смене сцены.
    internal static class Projection
    {
        private static Camera[] _cameras = new Camera[0];

        // Один раз на кадр: Camera.allCameras сама по себе выделяет массив.
        internal static void BeginFrame()
        {
            Camera[] found = Camera.allCameras;
            _cameras = found != null ? found : new Camera[0];
        }

        internal static bool BoundsOf(Component anchor, Collider body, Renderer mesh, out Bounds bounds)
        {
            bounds = new Bounds();
            if (body != null) { bounds = body.bounds; return true; }
            if (mesh != null) { bounds = mesh.bounds; return true; }
            if (anchor == null) return false;
            bounds = new Bounds(anchor.transform.position, Vector3.zero);
            return true;
        }

        // Экранный прямоугольник объекта в координатах мыши: начало в левом нижнем углу.
        internal static bool ScreenRect(Camera camera, Bounds bounds, out Rect rect)
        {
            rect = new Rect();
            if (camera == null) return false;

            Vector3 center = bounds.center;
            Vector3 extent = bounds.extents;

            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = center + new Vector3(
                    (i & 1) == 0 ? -extent.x : extent.x,
                    (i & 2) == 0 ? -extent.y : extent.y,
                    (i & 4) == 0 ? -extent.z : extent.z);

                Vector3 point = camera.WorldToScreenPoint(corner);
                if (point.z <= 0.01f) return false;        // за камерой

                if (point.x < minX) minX = point.x;
                if (point.x > maxX) maxX = point.x;
                if (point.y < minY) minY = point.y;
                if (point.y > maxY) maxY = point.y;
            }

            rect = new Rect(minX, minY, maxX - minX, maxY - minY);
            return rect.width > 1f && rect.height > 1f;
        }

        // Первая камера, которая видит объект целиком в пределах экрана.
        internal static bool TryScreenRect(Component anchor, Collider body, Renderer mesh,
            out Rect rect, out Camera camera)
        {
            rect = new Rect();
            camera = null;

            Bounds bounds;
            if (!BoundsOf(anchor, body, mesh, out bounds)) return false;

            float screenW = Screen.width;
            float screenH = Screen.height;
            Camera best = null;
            Rect bestRect = new Rect();
            float bestArea = -1f;

            for (int i = 0; i < _cameras.Length; i++)
            {
                Camera candidate = _cameras[i];
                if (candidate == null || !candidate.isActiveAndEnabled) continue;
                if (candidate.targetTexture != null) continue;   // портреты и превью рисуются не на экран

                Rect candidateRect;
                if (!ScreenRect(candidate, bounds, out candidateRect)) continue;

                // Объект должен попадать в экран хотя бы центром: так отсекаются камеры
                // портретов и превью, которые смотрят в другую сторону.
                float cx = candidateRect.center.x;
                float cy = candidateRect.center.y;
                if (cx < 0f || cy < 0f || cx > screenW || cy > screenH) continue;

                float area = candidateRect.width * candidateRect.height;
                if (area > bestArea)
                {
                    bestArea = area;
                    best = candidate;
                    bestRect = candidateRect;
                }
            }

            if (best == null) return false;
            rect = bestRect;
            camera = best;
            return true;
        }
    }
}
