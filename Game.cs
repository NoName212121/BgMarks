using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Доступ к клиенту через отражение: GameMgr, GameState, Card, теги, фазы.

namespace BgMarks
{
    internal static class Game
    {
        private static readonly Dictionary<Type, MethodInfo> _tagMethod = new Dictionary<Type, MethodInfo>();

        private static readonly Dictionary<Type, MethodInfo> _idMethod = new Dictionary<Type, MethodInfo>();

        private static readonly Dictionary<Type, MethodInfo> _entityMethod = new Dictionary<Type, MethodInfo>();

        private static readonly Dictionary<Type, MethodInfo> _zoneMethod = new Dictionary<Type, MethodInfo>();
        private static readonly Dictionary<Type, MethodInfo> _cardIdMethod = new Dictionary<Type, MethodInfo>();

        private static readonly Dictionary<Type, MethodInfo> _combatMethod = new Dictionary<Type, MethodInfo>();

        private static readonly Dictionary<Type, MethodInfo[]> _heroMethods = new Dictionary<Type, MethodInfo[]>();

        private static readonly Dictionary<Type, bool> _isCard = new Dictionary<Type, bool>();

        private static Dictionary<string, Type> _gameTypes;

        private static Dictionary<string, Type> _otherTypes;

        private static bool _otherTypesBuilt;

        private static float _gameTypesBuiltAt = -999f;

        private static bool _mgrResolved;

        private static MethodInfo _mgrGet;

        private static MethodInfo _mgrIsBg;

        private static MethodInfo _mgrGameType;

        private static MethodInfo _mgrDuoMode;

        private static MethodInfo _stateGameType;

        private static MethodInfo _stateDuoMode;

        private static bool _modeResolved;

        private static bool _stateResolved;

        private static MethodInfo _stateGet;

        private static MethodInfo _getGameEntity;

        private static bool _inputResolved;

        private static MethodInfo _inputGet;

        private static MethodInfo _inputSetDialog;

        private static bool _inputBlocked;

        private static bool _inputWarned;

        private static readonly UiCheck[] UiChecks = new UiCheck[9]
        {
            new UiCheck("ChatMgr", "IsFriendListShowing"),
            new UiCheck("ChatMgr", "IsFriendsListShowing"),
            new UiCheck("DialogManager", "ShowingDialog"),
            new UiCheck("GameMenu", "IsShown"),
            new UiCheck("OptionsMenu", "IsShown"),
            new UiCheck("BaconGuide", "IsShown"),
            new UiCheck("BaconGuide", "IsOpen"),
            new UiCheck("BaconGuide", "IsShowing"),
            new UiCheck("BattlegroundsGuide", "IsShown")
        };

        private static float _overlayAt = -999f;

        private static bool _overlayOpen;

        private static bool _windowOpen;

        // Окно клиента, которое перекрывает доску. Методы ищутся по имени:
        // если патч их переименует, проверка просто не сработает, а не упадёт.
        private sealed class UiCheck
        {
            internal string TypeName;

            internal string MethodName;

            internal Type Type;

            internal MethodInfo Get;

            internal MethodInfo Predicate;

            internal bool Failed;

            internal int Retries;

            internal float NextTry;

            internal UiCheck(string typeName, string methodName)
            {
                TypeName = typeName;
                MethodName = methodName;
            }
        }

        internal static Type FindType(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            Type value;
            if (_gameTypes != null && _gameTypes.TryGetValue(name, out value))
            {
                return value;
            }
            if (_otherTypes != null && _otherTypes.TryGetValue(name, out value))
            {
                return value;
            }
            float realtimeSinceStartup = Time.realtimeSinceStartup;
            if (_gameTypes == null || (realtimeSinceStartup - _gameTypesBuiltAt > 2f && realtimeSinceStartup < 60f))
            {
                _gameTypes = BuildTypes(true);
                _gameTypesBuiltAt = realtimeSinceStartup;
                if (_gameTypes.TryGetValue(name, out value))
                {
                    return value;
                }
            }
            if (_otherTypesBuilt)
            {
                return null;
            }
            _otherTypesBuilt = true;
            _otherTypes = BuildTypes(false);
            if (_otherTypes.TryGetValue(name, out value))
            {
                return value;
            }
            return null;
        }

        private static Dictionary<string, Type> BuildTypes(bool gameAssembliesOnly)
        {
            Dictionary<string, Type> dictionary = new Dictionary<string, Type>(StringComparer.Ordinal);
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (Assembly assembly in assemblies)
            {
                if (assembly == null || assembly.IsDynamic)
                {
                    continue;
                }
                string text = null;
                try
                {
                    text = assembly.GetName().Name;
                }
                catch
                {
                    continue;
                }
                bool flag = text == "Assembly-CSharp" || text == "Assembly-CSharp-firstpass";
                if (flag != gameAssembliesOnly)
                {
                    continue;
                }
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types;
                }
                catch
                {
                    continue;
                }
                if (types == null)
                {
                    continue;
                }
                foreach (Type type in types)
                {
                    if (!(type == null) && !string.IsNullOrEmpty(type.Name) && !dictionary.ContainsKey(type.Name))
                    {
                        dictionary[type.Name] = type;
                    }
                }
            }
            return dictionary;
        }

        internal static bool InBattlegrounds()
        {
            if (!_mgrResolved)
            {
                ResolveManager();
            }
            if (!_mgrResolved)
            {
                return false;
            }
            object obj;
            try
            {
                obj = _mgrGet.Invoke(null, null);
            }
            catch
            {
                return false;
            }
            if (obj == null)
            {
                return false;
            }
            try
            {
                return (bool)_mgrIsBg.Invoke(obj, null);
            }
            catch
            {
                return false;
            }
        }

        private static void ResolveMode()
        {
            if (_modeResolved)
            {
                return;
            }
            Type type = FindType("GameMgr");
            if (!(type == null))
            {
                _mgrGameType = type.GetMethod("GetGameType", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                _mgrDuoMode = type.GetMethod("IsBattlegroundDuoMode", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            }
            Type type2 = FindType("GameState");
            if (!(type2 == null))
            {
                _stateGameType = type2.GetMethod("GetGameType", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                _stateDuoMode = type2.GetMethod("IsBattlegroundDuoMode", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            }
            // Флаг ставим, только если что-то нашли: иначе один неудачный кадр
            // навсегда оставлял мод без режима.
            _modeResolved = _mgrGameType != null || _mgrDuoMode != null || _stateGameType != null || _stateDuoMode != null;
        }

        private static object MgrInstance()
        {
            if (!_mgrResolved)
            {
                ResolveManager();
            }
            if (_mgrGet == null)
            {
                return null;
            }
            try
            {
                return _mgrGet.Invoke(null, null);
            }
            catch
            {
                return null;
            }
        }

        private static object StateInstance()
        {
            if (!_stateResolved)
            {
                ResolveState();
            }
            if (_stateGet == null)
            {
                return null;
            }
            try
            {
                return _stateGet.Invoke(null, null);
            }
            catch
            {
                return null;
            }
        }

        private static bool BoolMethod(object obj, MethodInfo method)
        {
            if (obj == null || method == null)
            {
                return false;
            }
            try
            {
                object obj2 = method.Invoke(obj, null);
                return obj2 is bool && (bool)obj2;
            }
            catch
            {
                return false;
            }
        }

        private static bool TypeLooksDuos(object obj, MethodInfo method)
        {
            if (obj == null || method == null)
            {
                return false;
            }
            try
            {
                object obj2 = method.Invoke(obj, null);
                if (obj2 == null)
                {
                    return false;
                }
                return obj2.ToString().IndexOf("DUO", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch
            {
                return false;
            }
        }

        // true — режим Дуо; known — удалось ли определить режим вообще.
        // Если ни IsBattlegroundDuoMode, ни GetGameType не нашлись — known = false.
        internal static bool IsDuos(out bool known)
        {
            known = false;
            ResolveMode();
            object obj = MgrInstance();
            object obj2 = StateInstance();
            if (_mgrDuoMode != null || _stateDuoMode != null)
            {
                if (BoolMethod(obj, _mgrDuoMode) || BoolMethod(obj2, _stateDuoMode))
                {
                    known = true;
                    return true;
                }
                known = obj != null || obj2 != null;
                return false;
            }
            if (_mgrGameType != null || _stateGameType != null)
            {
                known = obj != null || obj2 != null;
                return TypeLooksDuos(obj, _mgrGameType) || TypeLooksDuos(obj2, _stateGameType);
            }
            return false;
        }

        private static readonly string[] HeroSelectMethods = new string[5]
        {
            "IsMulliganManagerActive",
            "IsMulliganActive",
            "IsHeroSelectActive",
            "IsChoosingHero",
            "IsBaconHeroSelectActive"
        };

        // Экран выбора героя: перебираем несколько имён методов, чтобы пережить патч.
        internal static bool IsHeroSelect()
        {
            object[] array = new object[3];
            array[0] = StateInstance();
            array[1] = CurrentGameEntity();
            array[2] = MgrInstance();
            for (int i = 0; i < array.Length; i++)
            {
                object obj = array[i];
                if (obj == null)
                {
                    continue;
                }
                MethodInfo[] methods = HeroMethodsFor(obj.GetType());
                for (int j = 0; j < methods.Length; j++)
                {
                    if (BoolMethod(obj, methods[j]))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        // Методы экрана выбора героя ищем один раз на тип, а не каждые 0.25 с.
        private static MethodInfo[] HeroMethodsFor(Type type)
        {
            MethodInfo[] value;
            if (_heroMethods.TryGetValue(type, out value))
            {
                return value;
            }
            value = new MethodInfo[HeroSelectMethods.Length];
            for (int i = 0; i < value.Length; i++)
            {
                try
                {
                    value[i] = type.GetMethod(HeroSelectMethods[i], BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                }
                catch
                {
                    value[i] = null;
                }
            }
            _heroMethods[type] = value;
            return value;
        }

        private static void ResolveManager()
        {
            Type type = FindType("GameMgr");
            if (!(type == null))
            {
                _mgrGet = type.GetMethod("Get", BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null);
                _mgrIsBg = type.GetMethod("IsBattlegrounds", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                _mgrResolved = _mgrGet != null && _mgrIsBg != null;
            }
        }

        internal static object CurrentGameEntity()
        {
            if (!_stateResolved)
            {
                ResolveState();
            }
            if (!_stateResolved)
            {
                return null;
            }
            object obj;
            try
            {
                obj = _stateGet.Invoke(null, null);
            }
            catch
            {
                return null;
            }
            if (obj == null)
            {
                return null;
            }
            try
            {
                return _getGameEntity.Invoke(obj, null);
            }
            catch
            {
                return null;
            }
        }

        private static void ResolveState()
        {
            Type type = FindType("GameState");
            if (!(type == null))
            {
                _stateGet = type.GetMethod("Get", BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null);
                _getGameEntity = type.GetMethod("GetGameEntity", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                _stateResolved = _stateGet != null && _getGameEntity != null;
            }
        }

        private static MethodInfo CombatMethod(Type type)
        {
            if (type == null)
            {
                return null;
            }
            MethodInfo value;
            if (_combatMethod.TryGetValue(type, out value))
            {
                return value;
            }
            value = null;
            try
            {
                value = type.GetMethod("IsInBattlegroundsCombatPhase", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            }
            catch
            {
            }
            _combatMethod[type] = value;
            return value;
        }

        internal static bool InCombat(object entity)
        {
            if (entity == null)
            {
                return false;
            }
            MethodInfo methodInfo = CombatMethod(entity.GetType());
            if (methodInfo != null && methodInfo.ReturnType == typeof(bool))
            {
                try
                {
                    return (bool)methodInfo.Invoke(entity, null);
                }
                catch
                {
                }
            }
            return TagValue(entity, Plugin.ResetTag.Value) != 0;
        }

        internal static GamePhase CurrentPhase()
        {
            if (!InBattlegrounds())
            {
                return GamePhase.Outside;
            }
            object obj = CurrentGameEntity();
            if (obj == null)
            {
                return GamePhase.Lobby;
            }
            return (!InCombat(obj)) ? GamePhase.Shop : GamePhase.Combat;
        }

        internal static string PhaseName(GamePhase phase)
        {
            switch (phase)
            {
            case GamePhase.Outside:
                return "вне Battlegrounds";
            case GamePhase.Lobby:
                return "лобби";
            case GamePhase.Shop:
                return "магазин";
            case GamePhase.Combat:
                return "бой";
            default:
                return "?";
            }
        }

        internal static void SetGameInputBlocked(bool blocked)
        {
            if (blocked == _inputBlocked || (!_inputResolved && !ResolveInput()))
            {
                return;
            }
            try
            {
                object obj = _inputGet.Invoke(null, null);
                if (obj == null)
                {
                    if (!blocked)
                    {
                        _inputBlocked = false;
                    }
                }
                else
                {
                    _inputSetDialog.Invoke(obj, new object[1] { blocked });
                    _inputBlocked = blocked;
                }
            }
            catch (Exception ex)
            {
                // Не долбим отражение каждый кадр и не спамим лог: если сигнатура
                // не сошлась, повтор всё равно не поможет.
                _inputBlocked = blocked;
                if (!_inputWarned && Plugin.Log != null)
                {
                    _inputWarned = true;
                    Plugin.Log.LogWarning("блокировка ввода: " + ex.Message);
                }
            }
        }

        private static bool ResolveInput()
        {
            Type type = FindType("UniversalInputManager");
            if (type == null)
            {
                return false;
            }
            _inputGet = type.GetMethod("Get", BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null);
            _inputSetDialog = type.GetMethod("SetGameDialogActive", BindingFlags.Instance | BindingFlags.Public, null, new Type[1] { typeof(bool) }, null);
            _inputResolved = _inputGet != null && _inputSetDialog != null;
            return _inputResolved;
        }

        // Перекрытие доски окном клиента: список друзей, подтверждение, пауза,
        // настройки, книга знаний таверны. Результат кэшируется на 0.2 с:
        // отражение и физический луч каждый кадр слишком дороги.
        internal static bool IsUiOverlayOpen()
        {
            RefreshOverlay();
            return _overlayOpen;
        }

        // Только окна, без проверки курсора: по этому признаку прячем отрисовку.
        internal static bool IsWindowOpen()
        {
            RefreshOverlay();
            return _windowOpen;
        }

        // Следующая проверка будет не из кэша: нужно перед кликом.
        internal static void InvalidateOverlay()
        {
            _overlayAt = -999f;
        }

        private static void RefreshOverlay()
        {
            float now = Time.realtimeSinceStartup;
            if (now - _overlayAt < 0.2f)
            {
                return;
            }
            _overlayAt = now;
            string reason;
            bool windows = WindowsOpen(out reason);
            if (windows && !_windowOpen && Plugin.Diagnostics.Value && Plugin.Log != null)
            {
                Plugin.Log.LogInfo("окно клиента: " + reason + " — мод молчит");
            }
            _windowOpen = windows;
            _overlayOpen = windows || PointerOverUi();
        }

        private static bool WindowsOpen(out string reason)
        {
            reason = null;
            for (int i = 0; i < UiChecks.Length; i++)
            {
                if (UiCheckOn(UiChecks[i]))
                {
                    reason = UiChecks[i].TypeName + "." + UiChecks[i].MethodName;
                    return true;
                }
            }
            return false;
        }

        private static bool UiCheckOn(UiCheck check)
        {
            if (check.Failed)
            {
                return false;
            }
            if (check.Predicate == null)
            {
                if (check.Type == null)
                {
                    // Поиск типа дорогой (пересборка карты имён), поэтому не чаще
                    // одной попытки в 1.5 с и не больше трёх: к началу матча
                    // Assembly-CSharp уже загружена, дальше ждать нечего.
                    float now = Time.realtimeSinceStartup;
                    if (check.Retries >= 3 || now < check.NextTry)
                    {
                        return false;
                    }
                    check.Retries++;
                    check.NextTry = now + 1.5f;
                    check.Type = FindType(check.TypeName);
                    if (check.Type == null)
                    {
                        return false;
                    }
                }
                MethodInfo get;
                MethodInfo predicate;
                try
                {
                    get = check.Type.GetMethod("Get", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy, null, Type.EmptyTypes, null);
                    predicate = check.Type.GetMethod(check.MethodName, BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                }
                catch
                {
                    check.Failed = true;
                    return false;
                }
                if (get == null || predicate == null || predicate.ReturnType != typeof(bool))
                {
                    check.Failed = true;
                    return false;
                }
                check.Get = get;
                check.Predicate = predicate;
            }
            object instance;
            try
            {
                instance = check.Get.Invoke(null, null);
            }
            catch
            {
                return false;
            }
            return BoolMethod(instance, check.Predicate);
        }

        // Курсор над интерфейсом: камера окон (BnetCamera и подобные) видит под
        // курсором активный коллайдер UI-слоя. Сквозь такое окно доска ПКМ не получает.
        private static bool PointerOverUi()
        {
            Vector2 mouse = Input.mousePosition;
            Camera main = Camera.main;
            Camera[] cameras = Camera.allCameras;
            if (cameras == null)
            {
                return false;
            }
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera == null || !camera.isActiveAndEnabled || camera.targetTexture != null || camera == main)
                {
                    continue;
                }
                Ray ray = camera.ScreenPointToRay(new Vector3(mouse.x, mouse.y, 0f));
                RaycastHit[] hits = Physics.RaycastAll(ray, 500f);
                if (hits == null || hits.Length == 0)
                {
                    continue;
                }
                float nearest = float.MaxValue;
                Collider blocker = null;
                for (int j = 0; j < hits.Length; j++)
                {
                    if (hits[j].collider == null || hits[j].distance >= nearest)
                    {
                        continue;
                    }
                    nearest = hits[j].distance;
                    blocker = hits[j].collider;
                }
                if (blocker == null)
                {
                    continue;
                }
                // Камера должна рисовать слой этого коллайдера, иначе это не UI-слой.
                if ((camera.cullingMask & (1 << blocker.gameObject.layer)) == 0)
                {
                    continue;
                }
                if (Targets.IsUiPath(blocker.transform))
                {
                    return true;
                }
            }
            return false;
        }

        internal static int TagValue(object entity, int tagId)
        {
            if (entity == null)
            {
                return 0;
            }
            Type type = entity.GetType();
            MethodInfo value;
            if (!_tagMethod.TryGetValue(type, out value))
            {
                value = null;
                MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public);
                foreach (MethodInfo methodInfo in methods)
                {
                    if (!(methodInfo.Name != "GetTag"))
                    {
                        ParameterInfo[] parameters = methodInfo.GetParameters();
                        if (parameters.Length == 1 && parameters[0].ParameterType.IsEnum)
                        {
                            value = methodInfo;
                            break;
                        }
                    }
                }
                _tagMethod[type] = value;
            }
            if (value == null)
            {
                return 0;
            }
            try
            {
                object obj = Enum.ToObject(value.GetParameters()[0].ParameterType, tagId);
                object obj2 = value.Invoke(entity, new object[1] { obj });
                return (!(obj2 is int)) ? Convert.ToInt32(obj2) : ((int)obj2);
            }
            catch
            {
                return 0;
            }
        }

        private static object EntityOf(Component card)
        {
            if (card == null)
            {
                return null;
            }
            Type type = card.GetType();
            MethodInfo value;
            if (!_entityMethod.TryGetValue(type, out value))
            {
                try
                {
                    value = type.GetMethod("GetEntity", Type.EmptyTypes);
                }
                catch
                {
                    value = null;
                }
                _entityMethod[type] = value;
            }
            if (value == null)
            {
                return null;
            }
            try
            {
                return value.Invoke(card, null);
            }
            catch
            {
                return null;
            }
        }

        internal static int EntityId(Component card)
        {
            object obj = EntityOf(card);
            if (obj == null)
            {
                return -1;
            }
            Type type = obj.GetType();
            MethodInfo value;
            if (!_idMethod.TryGetValue(type, out value))
            {
                value = null;
                try
                {
                    value = type.GetMethod("GetEntityId", Type.EmptyTypes);
                }
                catch
                {
                }
                _idMethod[type] = value;
            }
            if (value == null)
            {
                return -1;
            }
            try
            {
                object obj3 = value.Invoke(obj, null);
                return (!(obj3 is int)) ? (-1) : ((int)obj3);
            }
            catch
            {
                return -1;
            }
        }

        // CardId сущности (например, BG37_HERO_300) — по нему отсекаем Бармена Боба
        // и портрет героя. Если отражение не нашло GetCardId, пробуем вытащить
        // идентификатор из имени объекта: клиент называет карты вида
        // "Имя [id=.. cardId=BG21_HERO_020 zone=HAND ...]".
        internal static string CardId(Component card)
        {
            object obj = EntityOf(card);
            if (obj != null)
            {
                Type type = obj.GetType();
                MethodInfo value;
                if (!_cardIdMethod.TryGetValue(type, out value))
                {
                    value = null;
                    try
                    {
                        value = type.GetMethod("GetCardId", Type.EmptyTypes);
                    }
                    catch
                    {
                    }
                    _cardIdMethod[type] = value;
                }
                if (value != null)
                {
                    try
                    {
                        object obj2 = value.Invoke(obj, null);
                        if (obj2 is string && ((string)obj2).Length > 0)
                        {
                            return (string)obj2;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            string text = ((!(card != null)) ? null : card.name);
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            int num = text.IndexOf("cardId=", StringComparison.Ordinal);
            if (num < 0)
            {
                return null;
            }
            num += 7;
            int num2 = num;
            while (num2 < text.Length && text[num2] != ' ' && text[num2] != ']')
            {
                num2++;
            }
            return text.Substring(num, num2 - num);
        }

        internal static string ZoneOf(Component card)
        {
            object obj = EntityOf(card);
            if (obj == null)
            {
                return null;
            }
            Type type = obj.GetType();
            MethodInfo value;
            if (!_zoneMethod.TryGetValue(type, out value))
            {
                value = null;
                try
                {
                    value = type.GetMethod("GetZone", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                }
                catch
                {
                }
                _zoneMethod[type] = value;
            }
            if (value == null)
            {
                return null;
            }
            try
            {
                object obj3 = value.Invoke(obj, null);
                return (obj3 == null) ? null : obj3.ToString();
            }
            catch
            {
                return null;
            }
        }

        internal static bool IsCardType(Type type)
        {
            if (type == null)
            {
                return false;
            }
            bool value;
            if (_isCard.TryGetValue(type, out value))
            {
                return value;
            }
            value = false;
            Type type2 = type;
            while (type2 != null)
            {
                if (type2.Name == "Card")
                {
                    value = true;
                    break;
                }
                type2 = type2.BaseType;
            }
            _isCard[type] = value;
            return value;
        }

        internal static string Report()
        {
            if (!_mgrResolved)
            {
                ResolveManager();
            }
            if (!_stateResolved)
            {
                ResolveState();
            }
            bool flag = _inputResolved || ResolveInput();
            Type type = FindType("GameEntity");
            bool flag2 = type != null && CombatMethod(type) != null;
            return "GameMgr " + ((!_mgrResolved) ? "-" : "+") + ", GameState " + ((!_stateResolved) ? "-" : "+") + ", GameEntity " + ((!flag2) ? "-" : "+бой") + ", Card " + ((!(FindType("Card") != null)) ? "-" : "+") + ", UniversalInputManager " + ((!flag) ? "-" : "+");
        }
    }
}
