using System;
using UnityEngine;

namespace BgMarks
{
    // Объект, на который можно повесить метку.
    internal sealed class MarkTarget
    {
        internal Component Anchor;      // сам Card (или кнопка) — по нему считается позиция
        internal Collider Body;         // коллайдер под курсором, если он был
        internal Renderer Mesh;         // запасной источник габаритов
        internal bool Card;             // это карта, а не кнопка
        internal int EntityId = -1;     // номер сущности у карт
        internal string Key;            // ключ метки: у карт по сущности, у прочего по объекту
    }

    // Что находится под курсором.
    //
    // Сначала честный луч физики: клиент держит на картах и кнопках коллайдеры, и это самый
    // точный способ. Если физика не ответила (например, у объекта нет коллайдера), включается
    // перебор карт и сравнение их экранных прямоугольников — медленнее, но работает всегда.
    internal static class Targets
    {
        // Что было под курсором, но не подошло под метку. Нужен только для диагностики:
        // по нему в логе видно, что именно не пропустил allowlist (P0-3).
        private static string _reject;

        internal static string Reject { get { return _reject; } }

        internal static MarkTarget Find(Vector2 screen)
        {
            _reject = null;

            MarkTarget byPhysics = Ray(screen);
            if (byPhysics != null) return byPhysics;

            return Scan(screen);
        }

        private static MarkTarget Ray(Vector2 screen)
        {
            Camera[] cameras = Camera.allCameras;
            if (cameras == null) return null;

            try
            {
                for (int i = 0; i < cameras.Length; i++)
                {
                    Camera camera = cameras[i];
                    if (camera == null || !camera.isActiveAndEnabled) continue;
                    if (camera.targetTexture != null) continue;

                    Ray ray = camera.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
                    RaycastHit[] hits = Physics.RaycastAll(ray, 500f);

                    MarkTarget best = null;
                    float bestDistance = float.MaxValue;
                    float chosenDistance = 0f;

                    // Ближайший коллайдер, который есть, но который метке не подходит.
                    string rejected = null;
                    float rejectedDistance = float.MaxValue;

                    for (int h = 0; h < hits.Length; h++)
                    {
                        if (hits[h].distance >= bestDistance) continue;

                        Component anchor = Markable(hits[h].collider);
                        if (anchor == null)
                        {
                            if (hits[h].distance < rejectedDistance && hits[h].collider != null)
                            {
                                rejectedDistance = hits[h].distance;
                                rejected = Path(hits[h].collider.transform);
                            }
                            continue;
                        }

                        bestDistance = hits[h].distance;
                        chosenDistance = hits[h].distance;
                        best = Make(anchor, hits[h].collider);
                    }

                    if (best != null)
                    {
                        if (Plugin.Diagnostics.Value)
                            Plugin.Log.LogInfo("луч: " + Path(best.Anchor)
                                + " (hits=" + hits.Length.ToString()
                                + ", dist=" + chosenDistance.ToString("0.00")
                                + ", " + CameraName(camera) + ")");
                        return best;
                    }

                    // Коллайдер под курсором был, но это не карта и не кнопка из ExtraTargets.
                    if (_reject == null && rejected != null)
                        _reject = "allowlist hit=" + rejected + " (" + CameraName(camera) + ")";
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("луч: " + e.Message);
            }
            return null;
        }

        // Ближайший к курсору объект, который клиент считает картой или кнопкой.
        private static Component Markable(Collider collider)
        {
            if (collider == null) return null;

            Transform current = collider.transform;

            for (int depth = 0; current != null && depth < 10; depth++, current = current.parent)
            {
                Component[] parts = current.GetComponents<Component>();
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i] != null && Game.IsCardType(parts[i].GetType()))
                        return parts[i];
                }
            }

            current = collider.transform;
            for (int depth = 0; current != null && depth < 3; depth++, current = current.parent)
            {
                if (NameMatches(current.name)) return current;
            }
            return null;
        }

        private static bool NameMatches(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;

            string list = Plugin.MarkableNames.Value;
            if (string.IsNullOrEmpty(list)) return false;

            string[] parts = list.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length > 0 && name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static MarkTarget Scan(Vector2 screen)
        {
            MarkTarget best = null;
            float bestArea = float.MaxValue;

            try
            {
                MonoBehaviour[] all = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();
                for (int i = 0; i < all.Length; i++)
                {
                    MonoBehaviour behaviour = all[i];
                    if (behaviour == null) continue;
                    if (!Game.IsCardType(behaviour.GetType())) continue;

                    Collider body = null;
                    Renderer mesh = null;
                    MarkTarget probe = Make(behaviour, null);
                    body = probe.Body;
                    mesh = probe.Mesh;

                    Rect rect;
                    Camera camera;
                    if (!Projection.TryScreenRect(behaviour, body, mesh, out rect, out camera)) continue;
                    if (!rect.Contains(screen)) continue;

                    float area = rect.width * rect.height;
                    if (area < bestArea)
                    {
                        bestArea = area;
                        best = probe;
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("перебор карт: " + e.Message);
            }

            if (best != null && Plugin.Diagnostics.Value)
                Plugin.Log.LogInfo("перебор: " + Path(best.Anchor));

            if (best == null && _reject == null)
                _reject = "no-target";

            return best;
        }

        private static MarkTarget Make(Component anchor, Collider body)
        {
            MarkTarget target = new MarkTarget();
            target.Anchor = anchor;
            target.Body = body;
            target.Mesh = anchor.GetComponentInChildren<Renderer>(true);

            target.Card = Game.IsCardType(anchor.GetType());
            target.EntityId = target.Card ? Game.EntityId(anchor) : -1;

            target.Key = target.EntityId > 0
                ? "c" + target.EntityId.ToString()
                : "o" + anchor.gameObject.GetInstanceID().ToString();

            return target;
        }

        internal static string Path(Component component)
        {
            if (component == null) return "null";
            string path = component.name;
            Transform current = component.transform;
            for (int depth = 0; current != null && depth < 4; depth++)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }
            return path + " [" + component.GetType().Name + "]";
        }

        private static string CameraName(Camera camera)
        {
            return camera != null ? camera.name : "?";
        }
    }
}
