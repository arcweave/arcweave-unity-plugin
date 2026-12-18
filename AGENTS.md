# Agent instructions

This repository is the Arcweave plugin for Unity (C#).

## Project map

- `Assets/Arcweave/Plugin/` — assembly `ArcweavePlugin`. Its one `.asmdef` covers both `Runtime/`
  and `Editor/`; there is no separate editor assembly.
- `Assets/Arcweave/Plugin/Runtime/` — runtime code.
  - `ArcweaveProjectAsset.cs` — the ScriptableObject users create; imports from a JSON file or
    from the web API and holds the imported `Project`.
  - `Project/` — the project model (`Project`, `Board`, `Element`, `Variable`, ...).
    `ProjectMaker.cs` turns the Arcweave JSON into that model; it runs off the main thread.
  - `Interpreter/` — the Arcscript interpreter. `Interpreter/Generated/` is ANTLR-generated:
    never edit it by hand.
  - `Full Serializer/` — third-party JSON library: don't modify.
- `Assets/Arcweave/Plugin/Editor/` — inspector, project viewer window, media downloader.
- `Assets/ArcweaveTests/Editor/` — EditMode tests, assembly `ArcweavePlugin.Editor.Tests`.
  Run them with the `run-tests` skill.
- `Assets/Arcweave/Demo/` — demo scene and sample `project.json` (local only: gitignored, not in the repository).
- Generated or local only, never read or edit: `Library/`, `Temp/`, `Logs/`, `UserSettings/`,
  `*.csproj`, `*.slnx`.

## Things that break easily

- Unity serializes by field name: renaming a serialized field loses saved data unless you add
  `[FormerlySerializedAs("oldName")]`. For a `[field: SerializeField]` or
  `[field: SerializeReference]` auto-property, Unity saves the backing field's name, so use
  `[field: FormerlySerializedAs("<OldName>k__BackingField")]` (see `Boards` in `Project.cs`). The
  plain old name silently drops the saved data.
- `object` values, which Unity can't serialize (`Variable.Value`, `Variable.DefaultValue`), are
  stored as strings through `ISerializationCallbackReceiver` (see `Variable.cs`). Anything you add
  there must survive a save/load round trip. `Variable.Parent` doesn't go through it: it uses
  `[field: SerializeReference]`.
- Serialized and saved doubles (`Variable.cs`, `State.cs`) are written with `"G17"`, and saved
  numbers are written and parsed with `CultureInfo.InvariantCulture`. Don't use `"G17"` for
  displayed Arcscript text: `ArcscriptExpression.ToString()` uses its own `NumberFormat`, and
  `"G17"` would show `0.30000000000000004` instead of `0.3`.
- Imported JSON may have null values, missing ids or omitted lists: handle them instead of
  throwing.
- Runtime code must build without `UnityEditor`. Wrap all editor-only code in `#if UNITY_EDITOR`,
  including every file in `Plugin/Editor/`: `ArcweavePlugin.asmdef` sits above that folder, so Unity
  ignores its special `Editor` name and compiles it into player builds.

## Code style

Follow the Unity C# code style in [codestyle/unity-csharp.md](codestyle/unity-csharp.md) for
every C# file you write or change. In particular:

- Opening braces go on their own line, including for methods.
- A method nests at most three `if` / `for` / `foreach` / `while` / `switch` blocks inside one
  another. If you would need a fourth level, extract the inner part into a new method.
- Private fields use camelCase with no prefix (`defaultValue`, not `_defaultValue`).
- Never rename a serialized field without `[FormerlySerializedAs("oldName")]`, or a serialized
  auto-property without `[field: FormerlySerializedAs("<OldName>k__BackingField")]`.

Brace placement and naming are also configured for IDE formatting/warnings in
[.editorconfig](.editorconfig), but neither Unity's compile nor `dotnet build` reports them. The
nesting limit isn't configured at all. Check all three yourself.

Apply the style to code you touch; don't reformat unrelated code.

Never rename existing public members (e.g. `Project.name`, `ArcweavePlayer.onElementEnter`) or
serialized fields (e.g. `Variable._typeName`, `Project._startingElementId`) just to clear naming
warnings.

## Pull requests

Title every pull request `type: topic` (for example `fix: handle omitted lists in project import`),
from a branch named `type/short-slug`. Types: `feat`, `fix`, `docs`, `chore`, `ci`, `refactor`,
`test`, `perf`. Full rules: [.claude/skills/pull-request/SKILL.md](.claude/skills/pull-request/SKILL.md).
