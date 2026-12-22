# Как восстановлен исходник 0.4.0

## Почему

Исходники 0.4.0 не были загружены на GitHub. Ветка `0.4` содержит старый код
0.1.0 (`[BepInPlugin(..., "1.0.0")]`), а `README.md` и `BgMarks.dll` в ней —
от 0.4.0. Собирать из этой ветки нельзя: получится 1.0.0 без фаз и колеса.

Единственный носитель поведения 0.4.0 — сам DLL. Он не обфусцирован, метаданные
целые, поэтому исходник восстанавливается декомпиляцией.

## Что сохранено

Оригинальный файл: `BgMarks.dll`, 32 768 байт.

```
SHA-256  78e82b2713d18e5bf2cb64e04cb8219543e1c479105fc8bf3624a40bf4f6d9e4
```

Копия хранится вне git (в handoff-архиве и в `work/0.4.0-dll/`). В репозиторий
бинарник не кладём: он должен уйти в GitHub Release как артефакт.

## Инструменты

- ILSpyCmd 8.2.0.7535 (ICSharpCode.Decompiler 8.2), запуск через .NET 8 Runtime.
- Roslyn csc 4.14.0 (Microsoft.Net.Compilers.Toolset) для проверки сборки.
- Reference assemblies .NET Framework 4.8 (Microsoft.NETFramework.ReferenceAssemblies.net48).
- Ссылки мода: `BepInEx.dll`, `UnityEngine.dll`, `UnityEngine.CoreModule.dll`,
  `UnityEngine.IMGUIModule.dll`, `UnityEngine.PhysicsModule.dll`,
  `UnityEngine.InputLegacyModule.dll`.

## Команда декомпиляции

```text
ilspycmd -p -lv CSharp5 -r <папка с BepInEx и UnityEngine> \
         -o <выходная папка> BgMarks.dll
```

`-p` создаёт проект и по файлу на тип, `-lv CSharp5` — синтаксис под
`LangVersion 5`, `-r` — чтобы ILSpy подтянул реальные типы Unity и не писал
костыли вида `((Object)(object)transform)`.

## Что получилось

| Файл | Строк | Что внутри |
|---|---:|---|
| `Plugin.cs` | 262 | вход, конфиг, фазы, сбросы, `OnGUI` |
| `Game.cs` | 538 | отражение, `GameMgr`, `GameState`, теги, зоны, фазы |
| `Targets.cs` | 278 | луч, перебор, `MarkTarget`, allowlist-диагностика |
| `Marks.cs` | 188 | хранилище, `PlacedMark`, отрисовка |
| `MarkMenu.cs` | 253 | колесо, углы, хвосты, clamp |
| `Bubbles.cs` | 227 | `MarkKind`, текстуры, поворот хвоста |
| `Projection.cs` | 160 | камеры и экранный прямоугольник |

Четыре мелких типа (`GamePhase`, `MarkTarget`, `MarkKind`, `PlacedMark`) были
отдельными файлами после декомпиляции; они возвращены в те файлы, где жили
в 0.3, чтобы структура проекта не менялась.

## Что потеряно

- **Комментарии.** В DLL их нет. Заголовки файлов восстановлены по 0.3;
  построчные комментарии 0.4.0 утеряны.
- **Имена локальных переменных.** Вместо `hits`/`bestDistance` — `num`, `num2`;
  на поведение не влияет.
- **Форматирование.** Табы заменены на 4 пробела, добавлены заголовки.
- **PDB.** Сборка была без отладочной информации; исходные имена файлов
  и строк не восстановить.

## Проверка сборки

Собран Roslyn-компилятором с `-langversion:5` против reference assemblies
.NET Framework 4.8 и DLL из `lib/`:

```text
csc -nologo -target:library -langversion:5 -optimize+ -debug- \
    -out:BgMarks.dll -r:mscorlib.dll -r:System.dll -r:System.Core.dll \
    -r:BepInEx.dll -r:UnityEngine*.dll *.cs
```

Результат: **0 ошибок**, одно ожидаемое предупреждение `CS0618`
(`Object.FindObjectsOfType` устарел, но работает). Размер собранного DLL —
30 208 байт; оригинал 32 768 байт, разница ожидаема из-за версии компилятора
и отсутствия PDB.

Это доказывает, что исходник синтаксически и семантически полон. **Не** доказывает,
что поведение совпадает с оригиналом на 100%: для этого нужен прогон в игре (P3).

## Как перепроверить

1. Взять оригинальный DLL 0.4.0, сверить SHA-256.
2. Повторить команду декомпиляции.
3. Сравнить список типов и методов:
   `ilspycmd -l c BgMarks.dll` и `-l m` (или открыть в ILSpy GUI).
4. Собрать восстановленный исходник и сравнить поведение в игре.
