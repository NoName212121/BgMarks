# Журнал агента

Одна запись = одна сессия. Новые записи добавляются **в конец** файла.
Перед началом работы агент читает последние 2–3 записи.

## Формат записи

```markdown
## ГГГГ-ММ-ДД — сессия N

**Кто:** Freebuff / OpenCode (агент)
**Задача:** что просил пользователь

**Сделано:**
- ...

**Изменённые файлы:**
- `Game.cs` — что изменено

**Команды и результат:**
- `Build.bat` — собралось / ошибка ...

**Что дальше:**
- ...

**Блокеры / заметки:**
- ...
```

## Записи

_Пока пусто — первую запись сделает агент после первой сессии._

## 2026-12-23 — сессия 1

**Кто:** Freebuff / OpenCode (агент)
**Задача:** прочитать `AGENTS.md`, `PROJECT_STATE.md` и журнал; составить план уборки репозитория без удалений и коммитов

**Сделано:**
- Прочитаны `AGENTS.md` (появился в сессии), `PROJECT_STATE.md`, `docs/AGENT_LOG.md`.
- Сверены `git ls-files`, `.gitignore`, `Build.bat`, `tools/build.ps1`, `tools/make-release.ps1` и корневые дубли с claims `PROJECT_STATE.md` (§7, §8).
- Составлен план уборки: 26 отслеживаемых файлов-артефактов и дублей к удалению из git, исправление `.gitignore` и рассинхрон `tools/make-release.ps1`.

**Изменённые файлы:**
- `docs/AGENT_LOG.md` — эта запись (обязательная по `AGENTS.md`); больше ничего не менялось.

**Команды и результат:**
- `git ls-files` — 44 отслеживаемых файла.
- `git status --short` — в индексе добавлены `.gitignore`, `AGENTS.md`, `docs/AGENT_LOG.md`, коммита нет.
- `git diff --no-index build.ps1 tools/build.ps1` — идентичны; `git diff --no-index make-release.ps1 tools/make-release.ps1` — корневая копия содержит сверку `-Version` с `Plugin.cs`, отсутствующую в `tools/make-release.ps1`.
- `Build.bat`, сборка и коммиты не запускались.

**Что дальше:**
- Согласовать план, перенести сверку версии в `tools/make-release.ps1`, дописать `.gitignore`, затем убрать 26 файлов из git и сверить `git ls-files`.

**Блокеры / заметки:**
- `PROJECT_STATE.md` (§7/§8) утверждает, что дубли, DLL, логи и 8 старых `.md` убраны из ветки, но они до сих пор отслеживаются git; `.gitignore` не содержит `lib/` и `*.dll`; `tools/make-release.ps1` не делает сверку версии, заявленную в §7/§8.

## 2026-12-23 — сессия 2

**Кто:** Buffy (агент)
**Задача:** создать ветку `backup/pre-cleanup`; проверить, копирует ли `tools/build.ps1` DLL из игры в `lib/` и соберётся ли проект после чистого клонирования без DLL в git

**Сделано:**
- Создана ветка `backup/pre-cleanup` от текущего состояния ветки `1.0`.
- Прочитаны `tools/build.ps1`, `Build.bat`, `.gitignore`, `PROJECT_STATE.md`.
- Подтверждено: `tools/build.ps1` удаляет `lib/`, создаёт заново и копирует туда `BepInEx.dll` из `<Игра>\BepInEx\core` и модули `UnityEngine*.dll` из `<Игра>\Hearthstone_Data\Managed`.
- Подтверждено: DLL сейчас отслеживаются git (`lib/*.dll`, корневые `*.dll`, `BepInEx.dll`, `BgMarks.dll`); `.gitignore` не содержит `lib/` и `*.dll`.

**Изменённые файлы:**
- `docs/AGENT_LOG.md` — эта запись.

**Команды и результат:**
- `git branch backup/pre-cleanup` — ветка создана.
- `git ls-files '*.dll'`, `git ls-files lib build` — 6 файлов в `lib/` и 7 корневых DLL в git.
- Сборка (`Build.bat`) не запускалась.

**Что дальше:**
- Дописать в `.gitignore` `lib/`, `*.dll`, `BepInEx.dll`, `BgMarks.dll`, затем `git rm --cached` для DLL.

**Блокеры / заметки:**
- Чистое клонирование без DLL соберётся только при установленной игре с BepInEx 5 x64; путь ищется автоматически или задаётся `-HsDir`.

## 2026-12-23 — сессия 3

**Кто:** Buffy (агент)
**Задача:** уборка репозитория по согласованному порядку: `.gitignore`, сверка версии в `tools/make-release.ps1`, удаление артефактов и дублей из git, правка `PROJECT_STATE.md`

**Сделано:**
- `.gitignore`: добавлены `lib/`, `*.dll`, `dist/`.
- `tools/make-release.ps1`: перенесена проверка версии `-Version` против `Plugin.cs` из корневого `make-release.ps1`.
- `git rm`: 8 старых `.md` (`AUDIT`, `CLEANUP`, `PATCH_NOTES`, `PLAN`, `RECOVERY`, `STATE`, `TZ-0.5.0`, `WORKLOG`), корневые `build.ps1`, `make-release.ps1`, `preview_bubbles.png`.
- `git rm --cached`: 7 корневых DLL и 2 лога, 6 DLL в `lib/`; файлы на диске оставлены.
- `PROJECT_STATE.md`: «девять `.md`» → «восемь `.md`»; в таблицу файлов добавлены `AGENTS.md` и `docs/AGENT_LOG.md`.

**Изменённые файлы:**
- `.gitignore`, `tools/make-release.ps1`, `PROJECT_STATE.md`, `docs/AGENT_LOG.md`; из индекса убраны 26 файлов.

**Команды и результат:**
- `git rm` / `git rm --cached` — OK.
- `git ls-files | grep -E '\.dll$|\.log$'` — пусто.
- `git status --short` — изменения в индексе и рабочем дереве, коммита нет.
- Сборка и `tools/make-release.ps1` не запускались.

**Что дальше:**
- Проверить статус и сделать коммит по команде владельца.
