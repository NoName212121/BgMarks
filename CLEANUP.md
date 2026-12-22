# Что изменено в ветке `0.4-clean`

Дата: 22.12.2026. База: `origin/0.4` (`d3dc3cd`).
Ветка `0.4-clean` — потомок `0.4`, поэтому пушится fast-forward:
`git push origin 0.4-clean:0.4`.

## 1. Исходники

Старые 7 файлов из `main` (версия 1.0.0, без P0-3) заменены восстановленными
из `BgMarks.dll` 0.4.0. Структура файлов сохранена:

```
Plugin.cs  Game.cs  Targets.cs  Marks.cs  MarkMenu.cs  Bubbles.cs  Projection.cs
```

Мелкие типы возвращены в свои файлы: `GamePhase` → `Plugin.cs`,
`MarkTarget` → `Targets.cs`, `PlacedMark` → `Marks.cs`, `MarkKind` → `Bubbles.cs`.

## 2. Удалено из git

| Что | Почему |
|---|---|
| `BgMarks.dll` | бинарник; единственная копия 0.4.0 сохранена вне git и пойдёт в Release |
| `lib/*.dll` (6 файлов) | `tools/build.ps1` сам копирует ссылки из установленной игры |
| `LogOutput.log` | лог 0.1.0, не исходник; сохранён вне git как доказательство |
| корневой `build.ps1` | побайтовая копия `tools/build.ps1` |
| корневой `make-release.ps1` | старый, версия по умолчанию 0.1.0 |
| `P0-3-anchor-log.patch` | уже применён |
| `docs-and-version.patch` | уже применён |
| `README.txt` | устаревший индекс handoff |
| `AGENT_STATE.md`, `AGENT_STATE (1).md` | два противоречащих состояния |
| `AI_NOTES.md`, `PROGRESS.md` | знания сведены в `docs/CLIENT_NOTES.md` и `docs/AUDIT.md` |

`README.txt`, патчи и старые `AGENT_STATE` лежат в ветке `0.3` — она остаётся
архивом, ничего не потеряно.

## 3. Добавлено

| Файл | Зачем |
|---|---|
| `.gitignore` | `build/`, `dist/`, `lib/`, `*.dll`, логи, IDE |
| `docs/AUDIT.md` | что сделано/потеряно, анализ лога, противоречия |
| `docs/PLAN.md` | план P0–P7, приёмка, открытые вопросы |
| `docs/RECOVERY.md` | как восстановлен исходник 0.4.0, хеш, проверка сборки |
| `docs/STATE.md` | короткое состояние для следующего агента |
| `docs/CLIENT_NOTES.md` | проверенные имена клиента и ловушки |
| `docs/MOD_GUIDE.md` | контракт лаунчера (перенесён из 0.3) |
| `docs/CLEANUP.md` | этот отчёт |

## 4. Изменено

- `tools/make-release.ps1`: версия по умолчанию `1.0.0` → `0.4.0`.
- `README.md`: добавлен блок о восстановлении исходников и ссылки на `docs/`.
- `BgMarks.csproj`: без изменений (те же 7 файлов).

## 5. Что проверить перед пушем

1. `git status` — не должно быть `BgMarks.dll`, `lib/`, логов.
2. `git ls-files | grep -E '\.dll$|\.log$'` — пусто.
3. На Windows: `Build.bat -Install` из чистого клона.
4. `BepInEx\LogOutput.log`: `BG Marks 0.4.0 загружен`.
5. Только после этого — `git push origin 0.4-clean:0.4`.

## 6. Что осталось в старых ветках

- `0.3` — последний исходник 0.1.0 + P0-3, лог 0.1.0, патчи, `AI_NOTES`,
  `PROGRESS`, `AGENT_STATE`, `MOD_GUIDE`, `README.txt`.
- `0.4` — старый код 1.0.0 + README 0.4.0 + DLL 0.4.0 (историческая точка).
- `BgMarks0.1` — первая передача исходников.

Их не удаляем: это история и доказательства. После пуша `0.4` станет рабочей,
`0.4-clean` можно удалить.
