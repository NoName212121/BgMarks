using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace BgMarks
{
    // Метки ✅ ❌ ❓ поверх существ и кнопок в соло Battlegrounds — как пинги в Дуэтах, но
    // только на своём экране.
    //
    // Ни одного сетевого вызова: мод не знает про Network и не трогает состояние игры.
    // Ни одного патча: всё читается опросом, поэтому выключение тумблера в лаунчере
    // возвращает игру в исходное состояние без остатка.
    [BepInPlugin(PluginId, "BG Marks", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginId = "com.egor.bgmarks";

        // Версия в одном месте: атрибут, строка лога и имя релизного архива должны
        // совпадать, иначе лаунчер предлагает «обновление» на ту же сборку.
        public const string Version = "0.1.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<string> Modifier;
        internal static ConfigEntry<float> MarkSize;
        internal static ConfigEntry<string> ClearKey;
        internal static ConfigEntry<string> MarkableNames;
        internal static ConfigEntry<int> ResetTag;
        internal static ConfigEntry<bool> Diagnostics;

        private bool _inBattlegrounds;
        private object _gameEntity;
        private bool _combat;
        private int _lastTag;

        private string _lastError;
        private float _lastErrorTime;
        private int _errors;

        private bool _reported;

        private void Awake()
        {
            Log = Logger;

            Enabled = Config.Bind("Общее", "Enabled", true,
                "Показывать метки. Правая кнопка мыши по существу, карте таверны, заклинанию или кнопке открывает меню метки.");

            Modifier = Config.Bind("Общее", "Modifier", "Нет",
                new ConfigDescription(
                    "Клавиша, которую надо удерживать вместе с правой кнопкой, чтобы открыть меню меток.",
                    new AcceptableValueList<string>("Нет", "Ctrl", "Alt", "Shift")));

            MarkSize = Config.Bind("Общее", "Size", 56f,
                new ConfigDescription(
                    "Размер метки в пикселях при высоте экрана 1080. На других разрешениях масштабируется сам.",
                    new AcceptableValueRange<float>(28f, 96f)));

            ClearKey = Config.Bind("Общее", "ClearKey", "Delete",
                "Клавиша, сбрасывающая все метки. Имя клавиши Unity, например Delete или Backspace.");

            MarkableNames = Config.Bind("Общее", "ExtraTargets", "Button",
                "Части имён объектов, которые тоже можно помечать (через точку с запятой). Нужно для кнопок таверны и силы героя.");

            ResetTag = Config.Bind("Служебное", "CombatTag", 3533,
                "Тег клиента, который поднимается при начале боя. На нём метки сбрасываются. Не менять без причины.");

            Diagnostics = Config.Bind("Служебное", "Diagnostics", false,
                "Писать в лог, что найдено под курсором, какие метки ставятся и когда сбрасываются.");

            Logger.LogInfo("BG Marks " + Version + " загружен" + BuildStamp() + ": ПКМ по объекту — меню метки");
        }

        // Дата сборки берётся из самого файла DLL: по этой строке в логе видно, что игра
        // загрузила свежую сборку, а не старую копию из plugins.
        private static string BuildStamp()
        {
            try
            {
                string path = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    return " (сборка от " + File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm") + ")";
            }
            catch { }
            return "";
        }

        private void Update()
        {
            try
            {
                Projection.BeginFrame();

                if (Enabled.Value)
                {
                    TrackState();
                    MarkMenu.Handle();
                    Marks.Tick();
                }
                else
                {
                    MarkMenu.Close();
                }

                // Один раз через несколько секунд после запуска: какие входы в клиент нашлись.
                // Если мод «молчит», эта строка сразу говорит, что именно не нашлось.
                if (!_reported && Time.realtimeSinceStartup > 4f)
                {
                    _reported = true;
                    string report = Game.Report();
                    Logger.LogInfo("клиент: " + report);
                    if (report.Contains("-"))
                        Logger.LogWarning("часть клиента не найдена — включи Diagnostics и пришли LogOutput.log");
                }
            }
            catch (Exception e)
            {
                Report(e);
            }
        }

        // Метки живут ровно один ход: поднялся тег начала боя — доска чистая. Новый матч,
        // выход из Battlegrounds и горячая клавиша сбрасывают так же.
        private void TrackState()
        {
            bool inBattlegrounds = Game.InBattlegrounds();
            if (inBattlegrounds != _inBattlegrounds)
            {
                _inBattlegrounds = inBattlegrounds;
                _gameEntity = null;
                _combat = false;
                Marks.ClearAll(inBattlegrounds ? "вход в Battlegrounds" : "выход из Battlegrounds");
            }
            if (!inBattlegrounds) return;

            object entity = Game.CurrentGameEntity();
            if (entity == null) return;

            if (!ReferenceEquals(entity, _gameEntity))
            {
                _gameEntity = entity;
                _combat = Game.TagValue(entity, ResetTag.Value) != 0;
                Marks.ClearAll("новая игра");
            }

            int tag = Game.TagValue(entity, ResetTag.Value);
            bool combat = tag != 0;
            if (combat && !_combat) Marks.ClearAll("начался бой");
            if (Diagnostics.Value && tag != _lastTag)
                Logger.LogInfo("тег " + ResetTag.Value.ToString() + " = " + tag.ToString());
            _lastTag = tag;
            _combat = combat;

            if (KeyDown(ClearKey.Value) && Marks.Count > 0) Marks.ClearAll("горячая клавиша");
        }

        private static bool KeyDown(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;

            KeyCode code;
            try { code = (KeyCode)Enum.Parse(typeof(KeyCode), name.Trim(), true); }
            catch { return false; }

            return Input.GetKeyDown(code);
        }

        internal static bool ModifierHeld()
        {
            string modifier = Modifier.Value;

            if (string.Equals(modifier, "Ctrl", StringComparison.OrdinalIgnoreCase))
                return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

            if (string.Equals(modifier, "Alt", StringComparison.OrdinalIgnoreCase))
                return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

            if (string.Equals(modifier, "Shift", StringComparison.OrdinalIgnoreCase))
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            return true;
        }

        private void OnGUI()
        {
            if (!Enabled.Value) return;

            try
            {
                // Поверх всего интерфейса: без этого меню может оказаться под панелями игры.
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
            catch { }
        }

        // Ошибка в отрисовке повторяется каждый кадр — в лог она попадает один раз в десять
        // секунд, чтобы не залить LogOutput.log.
        private void Report(Exception e)
        {
            string message = e.GetType().Name + ": " + e.Message;
            float now = Time.realtimeSinceStartup;

            if (message == _lastError && now - _lastErrorTime < 10f) return;

            _lastError = message;
            _lastErrorTime = now;
            _errors++;
            Log.LogError(message);
        }
    }
}
