using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BgMarks
{
    // Доступ к клиенту — через отражение, без ссылки на Assembly-CSharp.
    //
    // Имена здесь не выдуманы: они взяты из открытого кода HsTweaks — рабочего мода под этот же
    // клиент (GameMgr.Get()/IsBattlegrounds(), GameState.Get()/GetGameEntity(),
    // Card.GetEntity(), UniversalInputManager.Get()/SetGameDialogActive()).
    //
    // Тип ищется по короткому имени по всем загруженным сборкам: так мод не зависит от того,
    // в каком пространстве имён клиент держит класс, и переживает перенос типа между сборками.
    internal static class Game
    {
        private static readonly Dictionary<Type, MethodInfo> _tagMethod = new Dictionary<Type, MethodInfo>();
        private static readonly Dictionary<Type, MethodInfo> _idMethod = new Dictionary<Type, MethodInfo>();
        private static readonly Dictionary<Type, bool> _isCard = new Dictionary<Type, bool>();

        // Короткие имена типов: сначала только игровые сборки (их хватает почти всегда),
        // и только если имени там нет — полный проход по остальным.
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

        // ---------- поиск типов ----------

        internal static Type FindType(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            Type found;
            if (_gameTypes != null && _gameTypes.TryGetValue(name, out found)) return found;
            if (_otherTypes != null && _otherTypes.TryGetValue(name, out found)) return found;

            // Игровые сборки могут подгрузиться позже первого запроса: пересобираем их карту,
            // но не чаще двух раз в секунду и только в первую минуту работы игры.
            float now = Time.realtimeSinceStartup;
            if (_gameTypes == null || (now - _gameTypesBuiltAt > 2f && now < 60f))
            {
                _gameTypes = BuildTypes(true);
                _gameTypesBuiltAt = now;
                if (_gameTypes.TryGetValue(name, out found)) return found;
            }

            if (_otherTypesBuilt) return null;

            _otherTypesBuilt = true;
            _otherTypes = BuildTypes(false);
            if (_otherTypes.TryGetValue(name, out found)) return found;

            return null;
        }

        private static Dictionary<string, Type> BuildTypes(bool gameAssembliesOnly)
        {
            Dictionary<string, Type> map = new Dictionary<string, Type>(StringComparer.Ordinal);
            Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();

            for (int i = 0; i < all.Length; i++)
            {
                Assembly assembly = all[i];
                if (assembly == null || assembly.IsDynamic) continue;

                string assemblyName = null;
                try { assemblyName = assembly.GetName().Name; }
                catch { continue; }

                bool isGame = assemblyName == "Assembly-CSharp" ||
                              assemblyName == "Assembly-CSharp-firstpass";
                if (isGame != gameAssembliesOnly) continue;

                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                catch { continue; }

                if (types == null) continue;

                for (int t = 0; t < types.Length; t++)
                {
                    Type type = types[t];
                    if (type == null || string.IsNullOrEmpty(type.Name)) continue;
                    if (!map.ContainsKey(type.Name)) map[type.Name] = type;
                }
            }

            return map;
        }

        // ---------- GameMgr ----------

        internal static bool InBattlegrounds()
        {
            if (!_mgrResolved) ResolveManager();
            if (!_mgrResolved) return false;

            object manager;
            try { manager = _mgrGet.Invoke(null, null); }
            catch { return false; }
            if (manager == null) return false;

            try { return (bool)_mgrIsBg.Invoke(manager, null); }
            catch { return false; }
        }

        private static void ResolveManager()
        {
            Type type = FindType("GameMgr");
            if (type == null) return;

            _mgrGet = type.GetMethod("Get", BindingFlags.Public | BindingFlags.Static,
                null, Type.EmptyTypes, null);
            _mgrIsBg = type.GetMethod("IsBattlegrounds", BindingFlags.Public | BindingFlags.Instance,
                null, Type.EmptyTypes, null);
            _mgrResolved = _mgrGet != null && _mgrIsBg != null;
        }

        // ---------- GameState ----------

        internal static object CurrentGameEntity()
        {
            if (!_stateResolved) ResolveState();
            if (!_stateResolved) return null;

            object state;
            try { state = _stateGet.Invoke(null, null); }
            catch { return null; }
            if (state == null) return null;

            try { return _getGameEntity.Invoke(state, null); }
            catch { return null; }
        }

        private static void ResolveState()
        {
            Type type = FindType("GameState");
            if (type == null) return;

            _stateGet = type.GetMethod("Get", BindingFlags.Public | BindingFlags.Static,
                null, Type.EmptyTypes, null);
            _getGameEntity = type.GetMethod("GetGameEntity", BindingFlags.Public | BindingFlags.Instance,
                null, Type.EmptyTypes, null);
            _stateResolved = _stateGet != null && _getGameEntity != null;
        }

        // ---------- блокировка ввода игры ----------

        // Пока открыто меню метки, клики по пузырькам не должны проваливаться в доску и тащить
        // карты. SetGameDialogActive — штатный выключатель клиента «сейчас открыт модальный
        // диалог»; его же использует собственные окна игры.
        internal static void SetGameInputBlocked(bool blocked)
        {
            if (blocked == _inputBlocked) return;
            if (!_inputResolved && !ResolveInput()) return;

            try
            {
                object manager = _inputGet.Invoke(null, null);
                if (manager == null) return;

                _inputSetDialog.Invoke(manager, new object[] { blocked });
                _inputBlocked = blocked;
            }
            catch (Exception e)
            {
                if (Plugin.Log != null)
                    Plugin.Log.LogWarning("блокировка ввода: " + e.Message);
            }
        }

        private static bool ResolveInput()
        {
            Type type = FindType("UniversalInputManager");
            if (type == null) return false;

            _inputGet = type.GetMethod("Get", BindingFlags.Public | BindingFlags.Static,
                null, Type.EmptyTypes, null);
            _inputSetDialog = type.GetMethod("SetGameDialogActive", BindingFlags.Public | BindingFlags.Instance,
                null, new Type[] { typeof(bool) }, null);
            _inputResolved = _inputGet != null && _inputSetDialog != null;
            return _inputResolved;
        }

        // ---------- теги и сущности ----------

        // Значение числового тега сущности (GetTag(GAME_TAG)).
        internal static int TagValue(object entity, int tagId)
        {
            if (entity == null) return 0;

            Type type = entity.GetType();
            MethodInfo method;
            if (!_tagMethod.TryGetValue(type, out method))
            {
                method = null;
                MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo candidate = methods[i];
                    if (candidate.Name != "GetTag") continue;

                    ParameterInfo[] parameters = candidate.GetParameters();
                    if (parameters.Length != 1 || !parameters[0].ParameterType.IsEnum) continue;

                    method = candidate;
                    break;
                }
                _tagMethod[type] = method;
            }
            if (method == null) return 0;

            try
            {
                object tag = Enum.ToObject(method.GetParameters()[0].ParameterType, tagId);
                object value = method.Invoke(entity, new object[] { tag });
                return value is int ? (int)value : Convert.ToInt32(value);
            }
            catch { return 0; }
        }

        // Номер сущности — то, чем клиент различает карты. Метка, привязанная к нему, едет
        // за существом при перестановке и покупке. Нет номера — метка живёт по объекту.
        internal static int EntityId(Component card)
        {
            if (card == null) return -1;

            MethodInfo getEntity;
            try { getEntity = card.GetType().GetMethod("GetEntity", Type.EmptyTypes); }
            catch { return -1; }
            if (getEntity == null) return -1;

            object entity;
            try { entity = getEntity.Invoke(card, null); }
            catch { return -1; }
            if (entity == null) return -1;

            Type type = entity.GetType();
            MethodInfo getId;
            if (!_idMethod.TryGetValue(type, out getId))
            {
                getId = null;
                try { getId = type.GetMethod("GetEntityId", Type.EmptyTypes); }
                catch { }
                _idMethod[type] = getId;
            }
            if (getId == null) return -1;

            try
            {
                object value = getId.Invoke(entity, null);
                return value is int ? (int)value : -1;
            }
            catch { return -1; }
        }

        // Клиент может держать на объекте не сам Card, а его наследника (например, карточку
        // таверны или лидерборда), поэтому проверяется вся цепочка базовых типов.
        internal static bool IsCardType(Type type)
        {
            if (type == null) return false;

            bool known;
            if (_isCard.TryGetValue(type, out known)) return known;

            known = false;
            for (Type current = type; current != null; current = current.BaseType)
            {
                if (current.Name == "Card")
                {
                    known = true;
                    break;
                }
            }

            _isCard[type] = known;
            return known;
        }

        // Короткий отчёт для лога: по нему сразу видно, какой из входов в клиент не нашёлся.
        internal static string Report()
        {
            bool input = _inputResolved || ResolveInput();
            return "GameMgr " + (_mgrResolved ? "+" : "-")
                   + ", GameState " + (_stateResolved ? "+" : "-")
                   + ", Card " + (FindType("Card") != null ? "+" : "-")
                   + ", UniversalInputManager " + (input ? "+" : "-");
        }
    }
}
