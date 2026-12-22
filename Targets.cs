using System;
using UnityEngine;

// Что под курсором: луч физики, при неудаче — перебор карт.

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
        internal string Zone;           // зона карты: PLAY, HAND и т.д.
        internal string Key;            // ключ метки: у карт по сущности, у прочего по объекту
    }

    internal static class Targets
    {
        // Стоп-лист: объекты, которые похожи на цель, но меткой быть не должны.
        // Проверено по живому логу 0.4.0: Бармен Боб и портрет героя в бою
        // оказываются Card в зоне PLAY, а кнопка конца хода ловится через
        // ExtraTargets=Button. Идентификаторы карт — как в cardId клиента.
        private static readonly string[] DenyCardIds = new string[1]
        {
            "TB_BaconShopBob"
        };

        private static readonly string[] DenyNames = new string[7]
        {
            "EndTurnButton",
            "BaconTimer",
            "DeckActionArea",
            "PassActionArea",
            "DragPlane",
            "ClickBlocker",
            "TL_ShopPhase_Clickables"
        };

        private static string _reject;

        internal static string Reject
        {
            get
            {
                return _reject;
            }
        }

        internal static MarkTarget Find(Vector2 screen)
        {
            _reject = null;
            MarkTarget markTarget = Ray(screen);
            if (markTarget != null)
            {
                return markTarget;
            }
            return Scan(screen);
        }

        private static MarkTarget Ray(Vector2 screen)
        {
            Camera[] allCameras = Camera.allCameras;
            if (allCameras == null)
            {
                return null;
            }
            try
            {
                foreach (Camera camera in allCameras)
                {
                    if (camera == null || !camera.isActiveAndEnabled || camera.targetTexture != null)
                    {
                        continue;
                    }
                    Ray ray = camera.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
                    RaycastHit[] array = Physics.RaycastAll(ray, 500f);
                    MarkTarget markTarget = null;
                    float num = float.MaxValue;
                    float num2 = 0f;
                    string text = null;
                    float num3 = float.MaxValue;
                    for (int j = 0; j < array.Length; j++)
                    {
                        if (array[j].distance >= num)
                        {
                            continue;
                        }
                        Component component = Markable(array[j].collider);
                        if (component == null)
                        {
                            if (array[j].distance < num3 && array[j].collider != null)
                            {
                                num3 = array[j].distance;
                                text = Path(array[j].collider.transform);
                            }
                        }
                        else
                        {
                            MarkTarget candidate = Make(component, array[j].collider);
                            if (Denied(candidate) || !ZoneAllowed(candidate) || !Visible(candidate))
                            {
                                if (_reject == null)
                                {
                                    _reject = "deny=" + Path(component) + " zone=" + (candidate.Zone ?? "?");
                                }
                            }
                            else
                            {
                                num = array[j].distance;
                                num2 = array[j].distance;
                                markTarget = candidate;
                            }
                        }
                    }
                    if (markTarget != null)
                    {
                        if (Plugin.Diagnostics.Value)
                        {
                            Plugin.Log.LogInfo("луч: " + Path(markTarget.Anchor) + " (hits=" + array.Length + ", dist=" + num2.ToString("0.00") + ", " + CameraName(camera) + ")");
                        }
                        return markTarget;
                    }
                    if (_reject == null && text != null)
                    {
                        _reject = "allowlist hit=" + text + " (" + CameraName(camera) + ")";
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("луч: " + ex.Message);
            }
            return null;
        }

        private static Component Markable(Collider collider)
        {
            if (collider == null)
            {
                return null;
            }
            Transform transform = collider.transform;
            int num = 0;
            while (transform != null && num < 10)
            {
                Component[] components = transform.GetComponents<Component>();
                for (int i = 0; i < components.Length; i++)
                {
                    if (components[i] != null && Game.IsCardType(components[i].GetType()))
                    {
                        return components[i];
                    }
                }
                num++;
                transform = transform.parent;
            }
            transform = collider.transform;
            int num2 = 0;
            while (transform != null && num2 < 3)
            {
                if (NameMatches(transform.name))
                {
                    return transform;
                }
                num2++;
                transform = transform.parent;
            }
            return null;
        }

        private static bool NameMatches(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            string value = Plugin.MarkableNames.Value;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }
            string[] array = value.Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < array.Length; i++)
            {
                string text = array[i].Trim();
                if (text.Length > 0 && name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static MarkTarget Scan(Vector2 screen)
        {
            MarkTarget markTarget = null;
            float num = float.MaxValue;
            try
            {
                MonoBehaviour[] array = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();
                foreach (MonoBehaviour monoBehaviour in array)
                {
                    if (monoBehaviour == null || !Game.IsCardType(monoBehaviour.GetType()))
                    {
                        continue;
                    }
                    MarkTarget markTarget2 = Make(monoBehaviour, null);
                    if (!Visible(markTarget2))
                    {
                        continue;
                    }
                    Rect rect;
                    Camera camera;
                    if (!ZoneAllowed(markTarget2) || Denied(markTarget2))
                    {
                        if (_reject == null)
                        {
                            _reject = "zone=" + (markTarget2.Zone ?? "?") + " hit=" + Path(monoBehaviour);
                        }
                    }
                    else if (Projection.TryScreenRect(monoBehaviour, markTarget2.Body, markTarget2.Mesh, out rect, out camera) && rect.Contains(screen))
                    {
                        // Цель должна быть реальным прямоугольником на экране,
                        // а не невидимым объектом за краем доски.
                        if (rect.width <= 1f || rect.height <= 1f || rect.center.x < 0f || rect.center.y < 0f || rect.center.x > (float)Screen.width || rect.center.y > (float)Screen.height)
                        {
                            continue;
                        }
                        float num2 = rect.width * rect.height;
                        if (num2 < num)
                        {
                            num = num2;
                            markTarget = markTarget2;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("перебор карт: " + ex.Message);
            }
            if (markTarget != null && Plugin.Diagnostics.Value)
            {
                Plugin.Log.LogInfo("перебор: " + Path(markTarget.Anchor));
            }
            if (markTarget == null && _reject == null)
            {
                _reject = "no-target";
            }
            return markTarget;
        }

        private static bool Visible(MarkTarget target)
        {
            if (target == null || target.Mesh == null)
            {
                return false;
            }
            return target.Mesh.enabled && target.Mesh.isVisible;
        }

        private static bool ZoneAllowed(MarkTarget target)
        {
            if (target == null || !target.Card)
            {
                return true;
            }
            string zone = target.Zone;
            if (string.IsNullOrEmpty(zone))
            {
                return true;
            }
            // SETASIDE — это предложение таверны (проверено по логу 0.4.0:
            // карты магазина лежат именно там), поэтому магазин остаётся целью.
            return zone == "PLAY" || zone == "HAND" || zone == "SETASIDE";
        }

        // true — метку на этот объект ставить нельзя.
        private static bool Denied(MarkTarget target)
        {
            if (target == null)
            {
                return true;
            }
            if (target.Anchor != null && !target.Anchor.gameObject.activeInHierarchy)
            {
                return true;
            }
            if (target.Card)
            {
                string cardId = Game.CardId(target.Anchor);
                if (string.IsNullOrEmpty(cardId))
                {
                    return false;
                }
                for (int i = 0; i < DenyCardIds.Length; i++)
                {
                    if (cardId.IndexOf(DenyCardIds[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
                // Портрет героя в игре: cardId вида BG37_HERO_300 в зоне PLAY.
                // Сила героя оканчивается на "p" (BG37_HERO_300p) — её оставляем.
                if (target.Zone == "PLAY" && cardId.IndexOf("_HERO_", StringComparison.OrdinalIgnoreCase) >= 0 && !cardId.EndsWith("p", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                return false;
            }
            string text = Path(target.Anchor);
            for (int j = 0; j < DenyNames.Length; j++)
            {
                if (text.IndexOf(DenyNames[j], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static MarkTarget Make(Component anchor, Collider body)
        {
            MarkTarget markTarget = new MarkTarget();
            markTarget.Anchor = anchor;
            markTarget.Body = body;
            markTarget.Mesh = anchor.GetComponentInChildren<Renderer>(true);
            markTarget.Card = Game.IsCardType(anchor.GetType());
            markTarget.EntityId = ((!markTarget.Card) ? (-1) : Game.EntityId(anchor));
            markTarget.Zone = ((!markTarget.Card) ? null : Game.ZoneOf(anchor));
            markTarget.Key = ((markTarget.EntityId <= 0) ? ("o" + anchor.gameObject.GetInstanceID()) : ("c" + markTarget.EntityId));
            return markTarget;
        }

        internal static string Path(Component component)
        {
            if (component == null)
            {
                return "null";
            }
            string text = component.name;
            Transform transform = component.transform;
            int num = 0;
            while (transform != null && num < 4)
            {
                text = transform.name + "/" + text;
                transform = transform.parent;
                num++;
            }
            return text + " [" + component.GetType().Name + "]";
        }

        private static string CameraName(Camera camera)
        {
            return (!(camera != null)) ? "?" : camera.name;
        }
    }
}
