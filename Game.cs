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

        private static readonly Dictionary<Type, MethodInfo> _combatMethod = new Dictionary<Type, MethodInfo>();

        private static readonly Dictionary<Type, bool> _isCard = new Dictionary<Type, bool>();

        private static Dictionary<string, Type> _gameTypes;

        private static Dictionary<string, Type> _otherTypes;

        private static bool _otherTypesBuilt;

        private static float _gameTypesBuiltAt = -999f;

        private static bool _mgrResolved;

        private static MethodInfo _mgrGet;

        private static MethodInfo _mgrIsBg;

        private static bool _stateResolved;

        private static MethodInfo _stateGet;

        private static MethodInfo _getGameEntity;

        private static bool _inputResolved;

        private static MethodInfo _inputGet;

        private static MethodInfo _inputSetDialog;

        private static bool _inputBlocked;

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
                if (Plugin.Log != null)
                {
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
