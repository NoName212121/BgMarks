using System;
using UnityEngine;

namespace BgMarks
{
    // Где объект на экране.
    //
    // Hearthstone рисует доску одной камерой, а интерфейс — другой, и «главная» камера не всегда
    // та, которой нужна метка. Поэтому камера не угадывается: берётся та, которая действительно
    // рендерит слой объекта, и только если такой нет — любая, увидевшая его на экране.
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

        // Первая камера, которая видит объект в пределах экрана.
        internal static bool TryScreenRect(Component anchor, Collider body, Renderer mesh,
            out Rect rect, out Camera camera)
        {
            rect = new Rect();
            camera = null;

            Bounds bounds;
            if (!BoundsOf(anchor, body, mesh, out bounds)) return false;

            float screenW = Screen.width;
            float screenH = Screen.height;

            // Сначала честная попытка: только камеры, у которых слой объекта включён в маску.
            // Иначе в дело вмешивается интерфейсная камера: она ортографическая, и её проекция
            // мировой точки даёт огромный прямоугольник, на который попадает любой клик.
            if (Pick(anchor, bounds, true, screenW, screenH, out rect, out camera)) return true;

            // Запасной вариант — старое поведение: любая камера, у которой центр объекта на экране.
            return Pick(anchor, bounds, false, screenW, screenH, out rect, out camera);
        }

        private static bool Pick(Component anchor, Bounds bounds, bool requireLayer,
            float screenW, float screenH, out Rect rect, out Camera camera)
        {
            rect = new Rect();
            camera = null;

            int layer = anchor != null ? anchor.gameObject.layer : 0;
            int mask = 1 << layer;
            Camera main = Camera.main;

            Camera best = null;
            Rect bestRect = new Rect();
            float bestArea = -1f;

            for (int i = 0; i < _cameras.Length; i++)
            {
                Camera candidate = _cameras[i];
                if (candidate == null || !candidate.isActiveAndEnabled) continue;
                if (candidate.targetTexture != null) continue;   // портреты и превью рисуются не на экран
                if (requireLayer && (candidate.cullingMask & mask) == 0) continue;

                Rect candidateRect;
                if (!ScreenRect(candidate, bounds, out candidateRect)) continue;

                // Центр должен попадать в экран: так отсекаются камеры портретов и превью.
                float cx = candidateRect.center.x;
                float cy = candidateRect.center.y;
                if (cx < 0f || cy < 0f || cx > screenW || cy > screenH) continue;

                // Слишком маленький или слишком большой прямоугольник — признак того, что камера
                // смотрит на объект вскользь и координаты для метки не годятся.
                if (candidateRect.width < 4f || candidateRect.height < 4f) continue;
                if (candidateRect.width > screenW * 4f || candidateRect.height > screenH * 4f) continue;

                float area = candidateRect.width * candidateRect.height;
                if (area > bestArea)
                {
                    bestArea = area;
                    best = candidate;
                    bestRect = candidateRect;
                }
            }

            if (best == null) return false;

            // Главная камера предпочтительнее остальных при равной площади.
            if (main != null && best != main && (!requireLayer || (main.cullingMask & mask) != 0))
            {
                for (int i = 0; i < _cameras.Length; i++)
                {
                    if (_cameras[i] != main) continue;

                    Rect mainRect;
                    if (!ScreenRect(main, bounds, out mainRect)) break;
                    if (mainRect.width < 4f || mainRect.height < 4f) break;
                    if (mainRect.center.x < 0f || mainRect.center.y < 0f ||
                        mainRect.center.x > screenW || mainRect.center.y > screenH) break;

                    float mainArea = mainRect.width * mainRect.height;
                    if (mainArea >= bestArea * 0.5f)
                    {
                        rect = mainRect;
                        camera = main;
                        return true;
                    }
                    break;
                }
            }

            rect = bestRect;
            camera = best;
            return true;
        }
    }
}
