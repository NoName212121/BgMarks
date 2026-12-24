using UnityEngine;

// Экранные координаты объекта через камеру, которая его видит.

namespace BgMarks
{
    internal static class Projection
    {
        private static Camera[] _cameras = new Camera[0];

        internal static void BeginFrame()
        {
            Camera[] allCameras = Camera.allCameras;
            _cameras = ((allCameras == null) ? new Camera[0] : allCameras);
        }

        internal static bool BoundsOf(Component anchor, Collider body, Renderer mesh, out Bounds bounds)
        {
            bounds = default(Bounds);
            if (body != null)
            {
                bounds = body.bounds;
                return true;
            }
            if (mesh != null)
            {
                bounds = mesh.bounds;
                return true;
            }
            if (anchor == null)
            {
                return false;
            }
            bounds = new Bounds(anchor.transform.position, Vector3.zero);
            return true;
        }

        internal static bool ScreenRect(Camera camera, Bounds bounds, out Rect rect)
        {
            rect = default(Rect);
            if (camera == null)
            {
                return false;
            }
            Vector3 center = bounds.center;
            Vector3 extents = bounds.extents;
            float num = float.MaxValue;
            float num2 = float.MaxValue;
            float num3 = float.MinValue;
            float num4 = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 position = center + new Vector3((((uint)i & (true ? 1u : 0u)) != 0) ? extents.x : (0f - extents.x), (((uint)i & 2u) != 0) ? extents.y : (0f - extents.y), (((uint)i & 4u) != 0) ? extents.z : (0f - extents.z));
                Vector3 vector = camera.WorldToScreenPoint(position);
                if (vector.z <= 0.01f)
                {
                    return false;
                }
                if (vector.x < num)
                {
                    num = vector.x;
                }
                if (vector.x > num3)
                {
                    num3 = vector.x;
                }
                if (vector.y < num2)
                {
                    num2 = vector.y;
                }
                if (vector.y > num4)
                {
                    num4 = vector.y;
                }
            }
            rect = new Rect(num, num2, num3 - num, num4 - num2);
            return rect.width > 1f && rect.height > 1f;
        }

        internal static bool TryScreenRect(Component anchor, Collider body, Renderer mesh, out Rect rect, out Camera camera)
        {
            rect = default(Rect);
            camera = null;
            Bounds bounds;
            if (!BoundsOf(anchor, body, mesh, out bounds))
            {
                return false;
            }
            float screenW = Screen.width;
            float screenH = Screen.height;
            if (Pick(anchor, bounds, true, screenW, screenH, out rect, out camera))
            {
                return true;
            }
            return Pick(anchor, bounds, false, screenW, screenH, out rect, out camera);
        }

        private static bool Pick(Component anchor, Bounds bounds, bool requireLayer, float screenW, float screenH, out Rect rect, out Camera camera)
        {
            rect = default(Rect);
            camera = null;
            int num = ((anchor != null) ? anchor.gameObject.layer : 0);
            int num2 = 1 << num;
            Camera main = Camera.main;
            Camera camera2 = null;
            Rect rect2 = default(Rect);
            float num3 = -1f;
            for (int i = 0; i < _cameras.Length; i++)
            {
                Camera camera3 = _cameras[i];
                Rect rect3;
                if (camera3 == null || !camera3.isActiveAndEnabled || camera3.targetTexture != null || (requireLayer && (camera3.cullingMask & num2) == 0) || !ScreenRect(camera3, bounds, out rect3))
                {
                    continue;
                }
                float x = rect3.center.x;
                float y = rect3.center.y;
                if (!(x < 0f) && !(y < 0f) && !(x > screenW) && !(y > screenH) && !(rect3.width < 4f) && !(rect3.height < 4f) && !(rect3.width > screenW * 4f) && !(rect3.height > screenH * 4f))
                {
                    float num4 = rect3.width * rect3.height;
                    if (num4 > num3)
                    {
                        num3 = num4;
                        camera2 = camera3;
                        rect2 = rect3;
                    }
                }
            }
            if (camera2 == null)
            {
                return false;
            }
            if (main != null && camera2 != main && (!requireLayer || (main.cullingMask & num2) != 0))
            {
                for (int j = 0; j < _cameras.Length; j++)
                {
                    if (!(_cameras[j] != main))
                    {
                        Rect rect4;
                        if (!ScreenRect(main, bounds, out rect4) || rect4.width < 4f || rect4.height < 4f || rect4.center.x < 0f || rect4.center.y < 0f || rect4.center.x > screenW || rect4.center.y > screenH)
                        {
                            break;
                        }
                        float num5 = rect4.width * rect4.height;
                        if (num5 >= num3 * 0.5f)
                        {
                            rect = rect4;
                            camera = main;
                            return true;
                        }
                        break;
                    }
                }
            }
            rect = rect2;
            camera = camera2;
            return true;
        }
    }
}
