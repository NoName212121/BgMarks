using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BgMarks
{
    // Доступ к клиенту — только через отражение, без ссылки на Assembly-CSharp.
    //
    // Причина простая: плагин ставится как готовая DLL и живёт своей жизнью между патчами
    // Hearthstone. Если бы он был скомпилирован против конкретных сигнатур клиента, каждый
    // патч, который переставит класс или аргумент, ломал бы загрузку мода целиком. Здесь же
    // всё, что нужно, ищется по имени в рантайме: имя не нашлось — соответствующая функция
    // тихо выключается и пишет строку в лог, а остальное продолжает работать.
    //
    // Имена не выдуманы: они взяты из открытого кода HsTweaks (GameMgr.IsBattlegrounds,
    // GameState.Get().GetGameEntity(), Card.GetEntity(), тег начала боя).
    internal static class Game
    {
        private static readonly Dictionary<Type, MethodInfo> _tagMethod = new Dictionary<Type, MethodInfo>();
        private static readonly Dictionary<Type, MethodInfo> _idMethod = new Dictionary<Type, MethodInfo>();
        private static readonly Dictionary<Type, bool> _isCard = new Dictionary<Type, bool>();

        private static bool _mgrTried;
        private static MethodInfo _mgrGet;
        private static MethodInfo _mgrIsBg;

        private static bool _stateTried;
        private static MethodInfo _stateGet;
        private static MethodInfo _getGameEntity;

        // Тип ищется сначала в Assembly-CSharp — там живут игровые классы, — и только потом
        // по всем загруженным сборкам.
        internal static Type FindType(string name)
        {
            Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < all.Length; i++)
            {
                Assembly a = all[i];
                if (a == null || a.IsDynamic) continue;
                if (a.GetName().Name != "Assembly-CSharp") continue;
                Type t = SafeType(a, name);
                if (t != null) return t;
            }
            for (int i = 0; i < all.Length; i++)
            {
                Assembly a = all[i];
                if (a == null || a.IsDynamic) continue;
                Type t = SafeType(a, name);
                if (t != null) return t;
            }
            return null;
        }

        private static Type SafeType(Assembly a, string name)
        {
            try { return a.GetType(name, false); }
            catch { return null; }
        }

        // Идёт ли сейчас Battlegrounds. Единственное, что нужно знать, чтобы не рисовать
        // метки в конструкторе колоды и в обычных матчах.
        internal static bool InBattlegrounds()
        {
            if (!_mgrTried)
            {
                _mgrTried = true;
                Type t = FindType("GameMgr");
                if (t != null)
                {
                    _mgrGet = t.GetMethod("Get", BindingFlags.Public | BindingFlags.Static,
                        null, Type.EmptyTypes, null);
                    _mgrIsBg = t.GetMethod("IsBattlegrounds", BindingFlags.Public | BindingFlags.Instance,
                        null, Type.EmptyTypes, null);
                }
            }
            if (_mgrGet == null || _mgrIsBg == null) return false;

            object mgr = null;
            try { mgr = _mgrGet.Invoke(null, null); }
            catch { return false; }
            if (mgr == null) return false;

            try { return (bool)_mgrIsBg.Invoke(mgr, null); }
            catch { return false; }
        }

        // Текущий GameEntity матча. По его смене видно, что началась новая игра.
        internal static object CurrentGameEntity()
        {
            if (!_stateTried)
            {
                _stateTried = true;
                Type t = FindType("GameState");
                if (t != null)
                {
                    _stateGet = t.GetMethod("Get", BindingFlags.Public | BindingFlags.Static,
                        null, Type.EmptyTypes, null);
                    _getGameEntity = t.GetMethod("GetGameEntity", BindingFlags.Public | BindingFlags.Instance,
                        null, Type.EmptyTypes, null);
                }
            }
            if (_stateGet == null || _getGameEntity == null) return null;

            object gs = null;
            try { gs = _stateGet.Invoke(null, null); }
            catch { return null; }
            if (gs == null) return null;

            try { return _getGameEntity.Invoke(gs, null); }
            catch { return null; }
        }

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

        internal static bool IsCardType(Type type)
        {
            if (type == null) return false;
            bool known;
            if (_isCard.TryGetValue(type, out known)) return known;
            known = type.Name == "Card";
            _isCard[type] = known;
            return known;
        }

        // Номер сущности — то, чем клиент различает карты. Метка, привязанная к нему, едет
        // за существом при перестановке и покупке. Нет номера — метка живёт по объекту.
        internal static int EntityId(Component card)
        {
            if (card == null) return -1;

            MethodInfo getEntity = null;
            try { getEntity = card.GetType().GetMethod("GetEntity", Type.EmptyTypes); }
            catch { }
            if (getEntity == null) return -1;

            object entity = null;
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
    }
}
