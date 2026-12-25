using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

// Точка входа: конфиг, фазы партии, сброс меток, Update/OnGUI, лог.

namespace BgMarks
{
    internal enum GamePhase
    {
        Outside,
        Lobby,
        Shop,
        Combat
    }

    [BepInPlugin("com.egor.bgmarks", "BG Marks", "1.0.3")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginId = "com.egor.bgmarks";

        public const string Version = "1.0.3";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> Enabled;

        internal static ConfigEntry<string> Modifier;

        internal static ConfigEntry<float> MarkSize;

        internal static ConfigEntry<string> ClearKey;

        internal static ConfigEntry<string> MarkableNames;

        internal static ConfigEntry<int> ResetTag;

        internal static ConfigEntry<bool> Diagnostics;

        internal static ConfigEntry<bool> SoloOnly;

        private static ConfigEntry<int> _sizeVersion;

        private GamePhase _candidate;

        private float _candidateSince;

        private float _phaseCheckAt = -999f;

        private bool _phaseReady;

        private string _lastError;

        private float _lastErrorTime;

        private bool _reported;

        private bool _wasHeroSelect;

        private bool _heroSelect;

        private float _heroSelectAt = -999f;

        private static bool _modeUnknownLogged;

        private static float _soloCheckAt = -999f;

        private static bool _soloAllowed;

        internal static GamePhase Phase { get; private set; }

        internal static GamePhase StablePhase { get; private set; }

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("Общее", "Enabled", true, "Показывать метки. Правая кнопка мыши по существу, карте таверны, заклинанию или кнопке открывает меню метки.");
            Modifier = Config.Bind("Общее", "Modifier", "Нет", new ConfigDescription("Клавиша, которую надо удерживать вместе с правой кнопкой, чтобы открыть меню меток.", new AcceptableValueList<string>("Нет", "Ctrl", "Alt", "Shift")));
            MarkSize = Config.Bind("Общее", "Size", 96f, new ConfigDescription("Высота метки в пикселях при 1080p: 96 — как в дуо. На других разрешениях масштабируется от высоты экрана и не зависит от размера карты.", new AcceptableValueRange<float>(48f, 160f)));
            ClearKey = Config.Bind("Общее", "ClearKey", "Delete", "Клавиша, сбрасывающая все метки. Имя клавиши Unity, например Delete или Backspace.");
            MarkableNames = Config.Bind("Общее", "ExtraTargets", "", "Точные имена объектов, которые тоже можно разрешить помечать (через точку с запятой). По умолчанию пусто: кнопки таверны и сила героя распознаются сами. Поиск по части имени больше не используется.");
            ResetTag = Config.Bind("Служебное", "CombatTag", 3533, "Тег клиента, который поднимается при начале боя. Запасной признак боя, если клиент переименует IsInBattlegroundsCombatPhase. Не менять без причины.");
            Diagnostics = Config.Bind("Служебное", "Diagnostics", false, "Писать в лог фазу партии, что найдено под курсором, какие метки ставятся и когда сбрасываются.");
            SoloOnly = Config.Bind("Общее", "SoloOnly", true, "Работать только в одиночных Battlegrounds. В дуо мод полностью отключается и не мешает родным пингам.");
            _sizeVersion = Config.Bind("Служебное", "SizeVersion", 0, "Служебное: версия смысла параметра Size. Не менять вручную.");
            if (_sizeVersion.Value < 2)
            {
                // В 1.0.0 Size был множителем, с 1.0.2 это высота метки в пикселях (1080p).
                MarkSize.Value = 96f;
                _sizeVersion.Value = 2;
            }
            Logger.LogInfo("BG Marks 1.0.3 загружен" + BuildStamp() + ": ПКМ по объекту — меню метки");
        }

        private static string BuildStamp()
        {
            try
            {
                string location = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(location) && File.Exists(location))
                {
                    return " (сборка от " + File.GetLastWriteTime(location).ToString("yyyy-MM-dd HH:mm") + ")";
                }
            }
            catch
            {
            }
            return "";
        }

        private void Update()
        {
            try
            {
                MarkMenu.ReleaseInput();
                if (Enabled.Value && SoloAllowed())
                {
                    Projection.BeginFrame();
                    TrackPhase();
                    if (Time.realtimeSinceStartup - _heroSelectAt > 0.25f)
                    {
                        _heroSelectAt = Time.realtimeSinceStartup;
                        _heroSelect = Game.IsHeroSelect();
                    }
                    bool heroSelect = _heroSelect;
                    if (_wasHeroSelect && !heroSelect)
                    {
                        // Выбор героя закончился: метки с экрана выбора не должны
                        // переезжать в матч (у портрета героя тот же entity id).
                        Marks.ClearAll("начало матча");
                    }
                    _wasHeroSelect = heroSelect;
                    if (Phase == GamePhase.Shop && StablePhase == GamePhase.Shop)
                    {
                        // Handle сам молчит, если поверх доски открыто окно клиента.
                        MarkMenu.Handle();
                        Marks.Tick();
                    }
                    else
                    {
                        MarkMenu.Close();
                    }
                    // Delete не должен стирать метки, пока открыт чат или окно игры.
                    if (!Game.IsWindowOpen() && KeyDown(ClearKey.Value) && Marks.Count > 0)
                    {
                        Marks.ClearAll("горячая клавиша");
                    }
                }
                else
                {
                    MarkMenu.Close();
                }
                if (!_reported && Time.realtimeSinceStartup > 4f)
                {
                    _reported = true;
                    string text = Game.Report();
                    Logger.LogInfo("клиент: " + text + "; фаза: " + Game.PhaseName(Phase));
                    if (text.Contains("-"))
                    {
                        Logger.LogWarning("часть клиента не найдена — включи Diagnostics и пришли LogOutput.log");
                    }
                }
            }
            catch (Exception e)
            {
                Report(e);
            }
        }

        private void TrackPhase()
        {
            // Фаза меняется не чаще раза в 0.1 с: рефлексия каждый кадр не нужна,
            // а гистерезис 0.4 с всё равно сглаживает переходы.
            float now = Time.realtimeSinceStartup;
            if (now - _phaseCheckAt < 0.1f)
            {
                return;
            }
            _phaseCheckAt = now;
            GamePhase current = (Phase = Game.CurrentPhase());
            if (!_phaseReady)
            {
                _phaseReady = true;
                StablePhase = current;
                _candidate = current;
                _candidateSince = now;
            }
            else if (current != _candidate)
            {
                _candidate = current;
                _candidateSince = now;
            }
            else if (_candidate != StablePhase && !(now - _candidateSince < 0.4f))
            {
                GamePhase stablePhase = StablePhase;
                StablePhase = _candidate;
                OnPhaseChanged(stablePhase, StablePhase);
            }
        }

        private void OnPhaseChanged(GamePhase from, GamePhase to)
        {
            MarkMenu.Close();
            switch (to)
            {
            case GamePhase.Combat:
                // В бой уходят только булавки.
                Marks.ClearAll("начался бой", true);
                break;
            case GamePhase.Shop:
                if (from != GamePhase.Combat)
                {
                    Marks.ClearAll("новая игра");
                }
                break;
            default:
                Marks.ClearAll((from != GamePhase.Outside) ? "выход из партии" : "выход из игры");
                break;
            }
            if (Diagnostics.Value)
            {
                Logger.LogInfo("фаза: " + Game.PhaseName(to) + " (было " + Game.PhaseName(from) + ")");
            }
        }

        private static bool KeyDown(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            KeyCode key;
            try
            {
                key = (KeyCode)Enum.Parse(typeof(KeyCode), name.Trim(), true);
            }
            catch
            {
                return false;
            }
            return Input.GetKeyDown(key);
        }

        // Мод работает только в одиночных Battlegrounds.
        // Неизвестный режим считаем запрещённым: мод молчит.
        // Проверка дорогая (рефлексия), поэтому кэшируется на 0.5 с.
        private static bool SoloAllowed()
        {
            float realtimeSinceStartup = Time.realtimeSinceStartup;
            if (realtimeSinceStartup - _soloCheckAt < 0.5f)
            {
                return _soloAllowed;
            }
            _soloCheckAt = realtimeSinceStartup;
            _soloAllowed = CheckSolo();
            return _soloAllowed;
        }

        private static bool CheckSolo()
        {
            if (!SoloOnly.Value)
            {
                return true;
            }
            if (!Game.InBattlegrounds())
            {
                return false;
            }
            bool known;
            bool duos = Game.IsDuos(out known);
            if (duos)
            {
                return false;
            }
            if (!known)
            {
                if (!_modeUnknownLogged)
                {
                    _modeUnknownLogged = true;
                    Log.LogWarning("BG Marks: режим (соло/дуо) не определён — мод отключён. Если это соло, выключи настройку SoloOnly.");
                }
                return false;
            }
            return true;
        }

        internal static bool ModifierHeld()
        {
            string value = Modifier.Value;
            if (string.Equals(value, "Ctrl", StringComparison.OrdinalIgnoreCase))
            {
                return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            }
            if (string.Equals(value, "Alt", StringComparison.OrdinalIgnoreCase))
            {
                return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            }
            if (string.Equals(value, "Shift", StringComparison.OrdinalIgnoreCase))
            {
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            }
            return true;
        }

        private void OnGUI()
        {
            // В бою рисуются только булавки; при открытом окне клиента
            // (друзья, настройки, книга существ) метки не рисуются вовсе.
            if (!Enabled.Value || !SoloAllowed() || Game.IsWindowOpen() || (Phase != GamePhase.Shop && (Phase != GamePhase.Combat || !Marks.HasPins)))
            {
                return;
            }
            try
            {
                GUI.depth = -1000;
                Marks.Draw();
                MarkMenu.Draw();
            }
            catch (Exception e)
            {
                Report(e);
            }
        }

        private void OnDestroy()
        {
            try
            {
                MarkMenu.Close();
                Game.SetGameInputBlocked(false);
            }
            catch
            {
            }
        }

        private void Report(Exception e)
        {
            string text = e.GetType().Name + ": " + e.Message;
            float realtimeSinceStartup = Time.realtimeSinceStartup;
            if (!(text == _lastError) || !(realtimeSinceStartup - _lastErrorTime < 10f))
            {
                _lastError = text;
                _lastErrorTime = realtimeSinceStartup;
                Log.LogError(text);
            }
        }
    }
}
