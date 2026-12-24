using System;
using UnityEngine;

// Что под курсором: только луч физики.
// Перебора карт по экранным координатам здесь больше нет: при промахе луча он
// находил карту далеко от курсора и открывал меню со сдвинутым якорем.

namespace BgMarks
{
    // Объект, на который можно повесить метку.
    internal sealed class MarkTarget
    {
        internal Component Anchor;      // корневой Card — по нему считается позиция
        internal Collider Body;         // коллайдер, только если он на самом Anchor
        internal Renderer Mesh;         // габариты для проекции
        internal bool Card;             // это карта, а не объект из ExtraTargets
        internal int EntityId = -1;     // номер сущности у карт
        internal string Zone;           // зона карты: PLAY, HAND и т.д.
        internal string Key;            // ключ метки: у карт по сущности, у прочего по объекту
    }

    internal static class Targets
    {
        // Жёсткий белый список кнопок таверны. Точные cardId из лога беты 0.5.0:
        //   Обновить  — TB_BaconShop_8p_Reroll_Button
        //   Заморозить — TB_BaconShopLockAll_Button
        //   Улучшить  — TB_BaconShopTechUp0N_Button (N — уровень, на который идёт ап)
        // Всё остальное, что содержит "Button", меткой быть не может.
        private static readonly string[] TavernButtons = new string[9]
        {
            "TB_BaconShop_8p_Reroll_Button",
            "TB_BaconShopLockAll_Button",
            "TB_BaconShopTechUp01_Button",
            "TB_BaconShopTechUp02_Button",
            "TB_BaconShopTechUp03_Button",
            "TB_BaconShopTechUp04_Button",
            "TB_BaconShopTechUp05_Button",
            "TB_BaconShopTechUp06_Button",
            "TB_BaconShopTechUp07_Button"
        };

        // Стоп-лист по cardId: Бармен Боб — карта в зоне PLAY, но не существо.
        private static readonly string[] DenyCardIds = new string[1]
        {
            "TB_BaconShopBob"
        };

        // Стоп-лист по пути объекта. Проверяется у любой цели, в том числе у карт:
        // под открытой книгой знаний карты лежат внутри её пуков.
        private static readonly string[] DenyNames = new string[11]
        {
            "EndTurnButton",
            "BaconTimer",
            "DeckActionArea",
            "PassActionArea",
            "DragPlane",
            "ClickBlocker",
            "TL_ShopPhase_Clickables",
            "BattlegroundsGuidePuck",
            "ConfirmButton",
            "BnetBar",
            "FriendList"
        };

        // Пути интерфейса: если под курсором такой объект, клик уходит окну, а не доске.
        // Здесь только окна и книга знаний. Постоянные кнопки (меню, конец хода,
        // друзья в углу) сюда не входят: их и так отсекает белый список целей,
        // а лишний маркер мог бы глушить мод над всей доской.
        private static readonly string[] UiPaths = new string[8]
        {
            "FriendList",
            "Dialog",
            "OptionsMenu",
            "GameMenu",
            "BaconGuide",
            "BattlegroundsGuidePuck",
            "Pucks/",
            "ConfirmButton"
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
            MarkTarget target = Ray(screen);
            if (target != null)
            {
                return target;
            }
            if (_reject == null)
            {
                _reject = "no-target";
            }
            return null;
        }

        private static MarkTarget Ray(Vector2 screen)
        {
            Camera[] cameras = Camera.allCameras;
            if (cameras == null)
            {
                return null;
            }
            try
            {
                foreach (Camera camera in cameras)
                {
                    if (camera == null || !camera.isActiveAndEnabled || camera.targetTexture != null)
                    {
                        continue;
                    }
                    Ray ray = camera.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
                    RaycastHit[] hits = Physics.RaycastAll(ray, 500f);
                    MarkTarget target = null;
                    float best = float.MaxValue;
                    float bestDistance = 0f;
                    string nearestOther = null;
                    float nearestOtherDistance = float.MaxValue;
                    string uiBlocker = null;
                    float uiBlockerDistance = float.MaxValue;
                    for (int i = 0; i < hits.Length; i++)
                    {
                        if (hits[i].distance >= best)
                        {
                            continue;
                        }
                        Component component = Markable(hits[i].collider);
                        if (component == null)
                        {
                            if (hits[i].distance < nearestOtherDistance && hits[i].collider != null)
                            {
                                nearestOtherDistance = hits[i].distance;
                                nearestOther = Path(hits[i].collider.transform);
                            }
                            // Окно интерфейса ближе карты: сквозь него метку не ставим.
                            if (hits[i].collider != null && hits[i].distance < uiBlockerDistance && IsUiPath(hits[i].collider.transform))
                            {
                                uiBlockerDistance = hits[i].distance;
                                uiBlocker = Path(hits[i].collider.transform);
                            }
                        }
                        else
                        {
                            MarkTarget candidate = Make(component, hits[i].collider);
                            if (Denied(candidate) || !ZoneAllowed(candidate) || !Visible(candidate))
                            {
                                if (_reject == null)
                                {
                                    _reject = "deny=" + Path(component) + " zone=" + (candidate.Zone ?? "?");
                                }
                            }
                            else
                            {
                                best = hits[i].distance;
                                bestDistance = hits[i].distance;
                                target = candidate;
                            }
                        }
                    }
                    if (target != null && uiBlockerDistance < bestDistance)
                    {
                        if (_reject == null)
                        {
                            _reject = "ui=" + uiBlocker;
                        }
                        target = null;
                    }
                    if (target != null)
                    {
                        if (Plugin.Diagnostics.Value)
                        {
                            Plugin.Log.LogInfo("луч: " + Path(target.Anchor) + " (hits=" + hits.Length + ", dist=" + bestDistance.ToString("0.00") + ", " + CameraName(camera) + ")");
                        }
                        return target;
                    }
                    if (_reject == null && nearestOther != null)
                    {
                        _reject = "allowlist hit=" + nearestOther + " (" + CameraName(camera) + ")";
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("луч: " + ex.Message);
            }
            return null;
        }

        // Цель — компонент Card, найденный подъёмом от коллайдера к корню.
        // Кнопки интерфейса (Transform с "Button" в имени) целью больше не считаются:
        // именно из-за них метки садились на ОК, на шестерёнку и на список друзей.
        private static Component Markable(Collider collider)
        {
            if (collider == null)
            {
                return null;
            }
            Transform transform = collider.transform;
            int depth = 0;
            while (transform != null && depth < 10)
            {
                Component[] components = transform.GetComponents<Component>();
                for (int i = 0; i < components.Length; i++)
                {
                    if (components[i] != null && Game.IsCardType(components[i].GetType()))
                    {
                        return components[i];
                    }
                }
                depth++;
                transform = transform.parent;
            }
            // Запасной путь: точное имя объекта из ExtraTargets (не подстрока).
            transform = collider.transform;
            depth = 0;
            while (transform != null && depth < 3)
            {
                if (NameAllowed(transform.name))
                {
                    return transform;
                }
                depth++;
                transform = transform.parent;
            }
            return null;
        }

        // Сравнение строгое: имя объекта целиком равно одному из значений настройки.
        private static bool NameAllowed(string name)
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
                if (text.Length > 0 && string.Equals(name, text, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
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
            string path = Path(target.Anchor);
            for (int i = 0; i < DenyNames.Length; i++)
            {
                if (path.IndexOf(DenyNames[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            if (!target.Card)
            {
                return false;
            }
            string cardId = Game.CardId(target.Anchor);
            if (string.IsNullOrEmpty(cardId))
            {
                return false;
            }
            for (int j = 0; j < DenyCardIds.Length; j++)
            {
                if (cardId.IndexOf(DenyCardIds[j], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            // Всё, что в клиенте называется кнопкой, пропускаем только из белого списка.
            if (cardId.IndexOf("Button", StringComparison.OrdinalIgnoreCase) >= 0 && !IsTavernButton(cardId))
            {
                return true;
            }
            // Портрет героя в игре: cardId вида BG37_HERO_300 в зоне PLAY.
            // Сила героя оканчивается на "p" (BG37_HERO_300p) — её оставляем.
            if (target.Zone == "PLAY" && cardId.IndexOf("_HERO_", StringComparison.OrdinalIgnoreCase) >= 0 && !cardId.EndsWith("p", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return false;
        }

        private static bool IsTavernButton(string cardId)
        {
            for (int i = 0; i < TavernButtons.Length; i++)
            {
                if (string.Equals(cardId, TavernButtons[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static MarkTarget Make(Component anchor, Collider body)
        {
            MarkTarget target = new MarkTarget();
            target.Anchor = anchor;
            // Якорь — только сам корневой Card. Коллайдер дочернего меша
            // (кнопки, рамки, портрета) даёт смещённый прямоугольник и «улетевший» ярлык.
            target.Body = (body != null && body.transform == anchor.transform) ? body : null;
            target.Mesh = anchor.GetComponentInChildren<Renderer>(true);
            target.Card = Game.IsCardType(anchor.GetType());
            target.EntityId = ((!target.Card) ? (-1) : Game.EntityId(anchor));
            target.Zone = ((!target.Card) ? null : Game.ZoneOf(anchor));
            target.Key = ((target.EntityId <= 0) ? ("o" + anchor.gameObject.GetInstanceID()) : ("c" + target.EntityId));
            return target;
        }

        // Путь объекта для стоп-листа: до 4 уровней вверх.
        internal static string Path(Component component)
        {
            if (component == null)
            {
                return "null";
            }
            return PathOf(component.transform, 4) + " [" + component.GetType().Name + "]";
        }

        private static string Path(Transform transform)
        {
            return PathOf(transform, 4);
        }

        private static string PathOf(Transform transform, int depth)
        {
            if (transform == null)
            {
                return "null";
            }
            string text = transform.name;
            for (int i = 0; i < depth && transform.parent != null; i++)
            {
                transform = transform.parent;
                text = transform.name + "/" + text;
            }
            return text;
        }

        // Объект интерфейса: по нему клик должен уходить окну, а не доске.
        internal static bool IsUiPath(Transform transform)
        {
            if (transform == null)
            {
                return false;
            }
            string path = PathOf(transform, 8);
            for (int i = 0; i < UiPaths.Length; i++)
            {
                if (path.IndexOf(UiPaths[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static string CameraName(Camera camera)
        {
            return (!(camera != null)) ? "?" : camera.name;
        }
    }
}
