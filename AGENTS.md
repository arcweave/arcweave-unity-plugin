# Agent instructions

Arcweave plugin for Unity (C#). This file is enough for most changes: go straight to the files for
your task and read them together, instead of exploring the repository first.

## Where to look

Paths are under `Assets/Arcweave/Plugin/` unless they start with `Assets/`.

| Topic | Files |
|---|---|
| Turning Arcweave JSON into the model (runs off the main thread) | `Runtime/Project/ProjectMaker.cs` |
| Importing from a file or the web API | `Runtime/ArcweaveProjectAsset.cs` |
| Variables, saving and loading | `Runtime/Project/Variable.cs`, `State.cs`, `Project.cs` |
| Options and paths between elements | `Runtime/Project/HelperClasses.cs` (`Options`, `Path`), `Connection.cs`, `Branch.cs`, `Jumper.cs` |
| Arcscript functions / operators / evaluation | `Runtime/Interpreter/ArcscriptFunctions.cs` / `ArcscriptExpression.cs` / `ArcscriptVisitor.cs` |
| Inspector, project viewer, media download | `Editor/` |
| Demo player, saves and UI | `Assets/Arcweave/Demo/` (its `project.json` is local only, gitignored) |
| Tests (EditMode) | `Assets/ArcweaveTests/Editor/`; short example with inline JSON: `OmittedListsTests.cs` |

- Never edit `Runtime/Full Serializer/` (third party) or `Runtime/Interpreter/Generated/` (ANTLR).
- Skip `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.slnx`.
- `Changelog.md` is long: read only the first 20 lines. User-visible changes go under `## Unreleased`.

## Things that break easily

- Renaming a serialized field loses saved data without `[FormerlySerializedAs("oldName")]`. A
  serialized auto-property needs `[field: FormerlySerializedAs("<OldName>k__BackingField")]` (see
  `Boards` in `Project.cs`); the plain old name silently drops the data.
- `object` values (`Variable.Value`, `DefaultValue`) are stored as strings through
  `ISerializationCallbackReceiver` and must survive a save/load round trip.
- Saved numbers use `CultureInfo.InvariantCulture`, and saved doubles `"G17"`. Never use `"G17"` for
  displayed text: it would show `0.30000000000000004`.
- Imported JSON may have null values, missing ids or omitted lists: handle them, don't throw.
- Wrap every file in `Plugin/Editor/` in `#if UNITY_EDITOR`: one `.asmdef` covers `Runtime/` and
  `Editor/`, so they are compiled into player builds too.

## Code style

These rules cover normal changes. Open [codestyle/unity-csharp.md](codestyle/unity-csharp.md) only for
a case they don't answer.

- Opening braces on their own line in all code you write, methods included, even if the surrounding
  code puts them on the same line. Always use braces, even for one statement.
- At most three nested `if`/`else`/loop/`switch`/`try` blocks per method; extract a method instead of a fourth.
- camelCase without prefix for private fields, parameters and locals; PascalCase for types, methods,
  properties, constant fields and `static readonly` fields.
- Never rename existing public members or serialized fields (e.g. `Project.name`,
  `Variable._typeName`) to fix naming warnings, and don't reformat code you aren't changing.
- No build reports style problems, so check them yourself.

Every behavior change needs an EditMode test. Use the `run-tests` skill to run tests and the
`pull-request` skill for branches and PRs (title: `type: topic`).
