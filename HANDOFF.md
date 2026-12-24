# HANDOFF — BG Marks, 23.12.2026

Документ для передачи проекта другому ИИ-агенту (или себе через неделю).
Здесь всё: что сделано, где что лежит, как продолжить и что чинить.

---

## 0. TL;DR

- Проект: **BG Marks** — BepInEx-плагин для Hearthstone Battlegrounds (метки ✅ ❌ ❓ в соло, как в дуо).
- Репозиторий: https://github.com/NoName212121/BgMarks, рабочая ветка **1.0**, локально `F:\Projects\bg-marks`.
- Игра: `F:\Game\Hearthstone`.
- Сегодня: настроен ПК, очищен репозиторий, декомпилирован клиент, изучена механика дуо-пингов Blizzard, мод собирается и устанавливается в игру.
- Осталось: визуально привести метки к виду Blizzard (спрайты), заблокировать метки при открытой «книге существ», протестировать и выпустить релиз.

---

## 1. Проект

| Параметр | Значение |
|---|---|
| Название | BG Marks |
| Что делает | правой кнопкой по существу/карте/кнопке таверны — меню из трёх пузырей (❓ ✅ ❌); метка висит на карте и снимается при бое |
| Стек | C# 5, .NET Framework 4.8, BepInEx 5, только отражение (Assembly-CSharp не ссылается) |
| Ветка | `1.0` |
| Сборка | `Build.bat` → `build\BgMarks.dll`; `Build.bat -Install` → в игру |
| Релиз | `tools\make-release.ps1 -Version 1.0.0` |
| Конфиг | `BepInEx\config\com.egor.bgmarks.cfg` |
| Лог | `F:\Game\Hearthstone\BepInEx\LogOutput.log`, строки `[Info : BG Marks]` |

Ключевые файлы мода: `Plugin.cs` (точка входа), `Game.cs` (отражение, UI-оверлеи), `Targets.cs` (что под курсором), `Projection.cs` (экранные координаты), `Bubbles.cs` (пузыри), `Marks.cs` (хранение и отрисовка меток), `MarkMenu.cs` (меню).

---

## 2. Что сделано за сессию (23.12.2026)

### ПК
- Установлены: Git 2.56.1, .NET SDK 10.0.405, Python 3.12.10, ripgrep 16.0, VS Code 1.151.1, Node.js 26.15.1, Ollama 0.40.25, PowerShell 7.7.1, Windows Terminal 1.25.
- Инструменты: `ilspycmd` 11.3.0 (декомпилятор), `UnityPy` 1.25.4 (ассеты), `aider-chat` 0.86.2, `Freebuff` 0.2.39, `OpenCode` 2.6.7, `Antigravity CLI` 1.6.3.
- Настроена политика выполнения скриптов: `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`.
- Git identity: `NoName212121` / `NoName212121@users.noreply.github.com`.

### Репозиторий
- Коммит `57cbeb2` «chore: cleanup repo, add agent kit»: изменён 31 файл (+173/−1151), удалены старые `.md`, дубли скриптов, DLL и логи, добавлены `AGENTS.md`, `docs/AGENT_LOG.md`, `.gitignore`.
- `.gitignore` теперь: `research/`, `build/`, `dist/`, `lib/`, `*.dll`, `*.log`, `.freebuff/`, `bin/`, `obj/`, `.vs/`, `.aider*`.
- DLL и логи остались на диске, но не в git — сборка работает.
- Ветка `1.0` запушена.

### Агенты
- **Freebuff** — работает: `cd F:\Projects\bg-marks; freebuff`. Бесплатные часы (5:00), модель DeepSeek V4.1 Flash. Внимание: «May use data for AI training» — не скармливать декомпилированный код Blizzard.
- **OpenCode** — установлен (`opencode`), модель пока не подключена (`/connect` → бесплатные модели Zen или Ollama).
- **Antigravity CLI** — установлен, но Google блокирует по региону («not currently available in your location»). Не тратить время.

### Локальная модель
- Ollama + `qwen2.5-coder:14b` (9.0 ГБ) — скачана и работает.
- Проверка: `ollama list`, `ollama run qwen2.5-coder:14b "..."`.

### Исследование клиента
- `Assembly-CSharp.dll` декомпилирован в `research/Assembly-CSharp/` (ilspycmd).
- Найдена механика дуо-пингов; подробная заметка — `research/notes/duo-pings.md`.
- Ключевые файлы скопированы в `research/notes/raw/`: `TEAMMATE_PING_TYPE.cs`, `TeammatePingOptions.cs`, `TeammatePingWheelManager.cs`, `TeammatePingSpell.cs`, `UpdateTeammatePingAction.cs`.

### Сборка
- `Build.bat -Install` успешно: `build\BgMarks.dll` → `F:\Game\Hearthstone\BepInEx\plugins\BgMarks\BgMarks.dll`.
- Предупреждения CS1684 при сборке — не влияют на работу мода.

---

## 3. Текущее состояние и что чинить

### Баг 1. Метки выглядят не как в дуо
Мод рисует пузыри процедурно в `Bubbles.cs` — поэтому они отличаются от Blizzard.
Blizzard рисует пинги **спрайтами**, загруженными из игры:

```csharp
AssetLoader.Get().LoadAsset<Sprite>("TeammatePing_Check.png:7abbfd09067553343ad25ddd3d954830");
AssetLoader.Get().LoadAsset<Sprite>("TeammatePing_X.png:85f9a6fc96185be4f9277afa1d296476");
AssetLoader.Get().LoadAsset<Sprite>("TeammatePing_Question.png:b83549f046fc1fe4a8538653d3e365fe");
```

Типы: `EXCLAMATION`, `CHECK`, `CROSS`, `WARP`, `QUESTION`.

**План:** грузить эти спрайты в рантайме через отражение (C# 5, без ссылок на Assembly-CSharp) и рисовать их вместо процедурных пузырей. Спрайты берутся из установленной игры — не копируются в мод.

### Баг 2. Метки ставятся сквозь «книгу существ»
При открытом каталоге существ матча (`BattlegroundsMinionGalleryManager`) ПКМ проходит сквозь окно и ставит метки.

**План:** добавить проверку этого каталога в `Game.IsUiOverlayOpen()` — тогда мод будет молчать, как при открытых друзьях/настройках.

### Что уже работает правильно
- Привязка меток к entity id (а не к экранной позиции) — верный подход, как у Blizzard (пинг живёт на `Actor`).
- Сброс при бое — аналог `ClearAllPings()` у Blizzard.
- Блокировка при открытых окнах UI — есть, нужно расширить на каталог существ.

---

## 4. План следующих шагов

1. **Убрать декомпилированные файлы из публичной ветки `F`** (см. раздел 8).
2. Реализовать отрисовку спрайтами Blizzard (план через Freebuff, потом правки).
3. Добавить блокировку при открытом каталоге существ.
4. Пересобрать: `.\Build.bat -Install`.
5. Прогнать в игре с `Diagnostics = true` по чек-листу `PROJECT_STATE.md`:
   - таверна/кнопки/сила героя — метки ставятся;
   - ПКМ в пустое место не открывает меню;
   - открытые друзья/настройки/книга — мод молчит;
   - бой — метки сбрасываются;
   - сохранить `LogOutput.log`.
6. Починить найденное.
7. Релиз: `tools\make-release.ps1 -Version 1.0.0`.
8. Обновить `PROJECT_STATE.md` и дописать сессию в `docs/AGENT_LOG.md`.

---

## 5. Как продолжить новому агенту (чек-лист)

1. Прочитай `AGENTS.md` — правила проекта (C# 5, только отражение, не трогать игру).
2. Прочитай `PROJECT_STATE.md` — состояние и чек-лист.
3. Прочитай последние записи `docs/AGENT_LOG.md` — что уже сделано.
4. Посмотри `research/notes/duo-pings.md` — данные о дуо-пингах Blizzard.
5. Не коммить `research/` — там декомпилированный код Blizzard, только личное изучение.
6. Первые правки — в plan mode, с планом.
7. В конце сессии допиши запись в `docs/AGENT_LOG.md`.

Готовое задание для агента:

```
Прочитай AGENTS.md, PROJECT_STATE.md и последние записи docs/AGENT_LOG.md.
Потом прочитай research/notes/duo-pings.md — там данные о дуо-пингах Blizzard.
Задача: сделать метки визуально неотличимыми от дуо-пингов (спрайты через AssetLoader
в рантайме) и заблокировать мод при открытом каталоге существ
(BattlegroundsMinionGalleryManager). Сначала покажи план, ничего не меняй.
```

---

## 6. Инструменты и команды

| Задача | Команда |
|---|---|
| Сборка | `cd F:\Projects\bg-marks; .\Build.bat` |
| Сборка + установка в игру | `.\Build.bat -Install` |
| Релиз | `tools\make-release.ps1 -Version 1.0.0` |
| Декомпиляция клиента | `pwsh -ExecutionPolicy Bypass -File tools\research\decompile.ps1` |
| Извлечение текстур | `python tools\research\extract.py` |
| Хвост лога | `tools\research\read-log.ps1` |
| Поиск по коду | `rg -i "ping" research\Assembly-CSharp -l` |
| Freebuff | `cd F:\Projects\bg-marks; freebuff` |
| OpenCode | `opencode` → `/connect` |
| Локальная модель | `ollama run qwen2.5-coder:14b "..."` |
| Aider с локальной моделью | `aider --model ollama/qwen2.5-coder:14b` |

---

## 7. Локальная модель

- Установлена Ollama 0.40.25, модель `qwen2.5-coder:14b` (9.0 ГБ).
- Проверка: `ollama list` → должна быть строка `qwen2.5-coder:14b`.
- Запуск: `ollama run qwen2.5-coder:14b "текст"`.
- Aider: `aider --model ollama/qwen2.5-coder:14b` — но **aider не может добавлять файлы из `research/`** (они в `.gitignore`). Для анализа декомпилированного кода используй OpenCode с Ollama или копируй файлы во временную папку вне git.
- Ограничения: 14B хорош для рутины (переименовать, объяснить, мелкие правки), но плохо понимает Unity-внутренности. Всё, что она пишет про `Assembly-CSharp`, проверяй через `rg` по декомпилированному коду.
- Если `ollama pull` обрывается — он докачивает с места обрыва; при проблемах с Cloudflare R2 можно скачать GGUF с Hugging Face и импортировать через `ollama create`.

---

## 8. Файлы игры и research/

- Игра: `F:\Game\Hearthstone`. Мод установлен в `F:\Game\Hearthstone\BepInEx\plugins\BgMarks\BgMarks.dll`.
- Декомпилированный клиент: `F:\Projects\bg-marks\research\Assembly-CSharp\` (сотни `.cs`).
- Заметка: `research\notes\duo-pings.md`.
- Исходники пингов Blizzard: `research\notes\raw\` (5 файлов).
- **Всё в `research/` — только для личного изучения. Не коммитить, не публиковать.**
- ⚠️ В публичной ветке `F` сейчас лежат 5 декомпилированных файлов Blizzard — их нужно удалить:

```powershell
cd F:\Projects\bg-marks
git checkout F
git rm TEAMMATE_PING_TYPE.cs TeammatePingOptions.cs TeammatePingSpell.cs TeammatePingWheelManager.cs UpdateTeammatePingAction.cs
git commit -m "remove decompiled client code"
git push
git checkout 1.0
```

Если ветка `F` была только для передачи файлов — можно удалить её целиком: `git push origin --delete F`.

---

## 9. Правила безопасности

- Игру не патчить и не менять её файлы — только чтение.
- Не запускать агента от администратора.
- Декомпилированный код и ассеты Blizzard не распространять (личное изучение — ок, публичный репозиторий — нет).
- Не автоматизировать клики по игре — риск бана.
- `research/` и `build/` в `.gitignore`.

---

## 10. Что ещё не сделано

- [ ] Ветка `F` очищена от декомпилированных файлов.
- [ ] Спрайты Blizzard подключены в `Bubbles.cs` (вместо процедурных пузырей).
- [ ] Каталог существ добавлен в `Game.IsUiOverlayOpen()`.
- [ ] Прогон в игре с `Diagnostics = true`, лог сохранён.
- [ ] Релиз `tools\make-release.ps1 -Version 1.0.0`.
- [ ] `PROJECT_STATE.md` и `docs/AGENT_LOG.md` обновлены.

---

## 11. Контактный контекст

- Автор: NoName212121.
- Репозиторий: https://github.com/NoName212121/BgMarks (ветка `1.0`).
- Локальная папка: `F:\Projects\bg-marks`.
- Игра: `F:\Game\Hearthstone`.
- Документ составлен 23.12.2026 по итогам сессии.
