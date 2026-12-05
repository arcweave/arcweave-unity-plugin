# Agent instructions

This repository is the Arcweave plugin for Unity (C#).

## Project map

- `Assets/Arcweave/Plugin/Runtime/` — runtime assembly `ArcweavePlugin`.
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
- `Assets/Arcweave/Demo/` — demo scene and sample `project.json`.
- Generated or local only, never read or edit: `Library/`, `Temp/`, `Logs/`, `UserSettings/`,
  `*.csproj`, `*.slnx`.

## Things that break easily

- Unity serializes by field name: renaming a serialized field loses saved data unless you add
  `[FormerlySerializedAs]`.
- Values that Unity can't serialize (`object Value`, parents) are stored as strings through
  `ISerializationCallbackReceiver` (see `Variable.cs`). Anything you add there must survive a
  save/load round trip.
- Doubles are written with `"G17"` and all numbers use `CultureInfo.InvariantCulture`.
- Imported JSON may have null values, missing ids or omitted lists: handle them instead of
  throwing.
- Runtime code must build without `UnityEditor`; editor-only code goes in `Editor/` or
  `#if UNITY_EDITOR`.

## Code style

Follow the Unity C# code style in [codestyle/unity-csharp.md](codestyle/unity-csharp.md) for
every C# file you write or change. In particular:

- Opening braces go on their own line, including for methods.
- A method nests at most three `if` / `for` / `foreach` / `while` / `switch` blocks inside one
  another. If you would need a fourth level, extract the inner part into a new method.
- Private fields use camelCase with no prefix (`defaultValue`, not `_defaultValue`).
- Never rename a serialized field without `[FormerlySerializedAs]`.

Brace placement and naming are also enforced by [.editorconfig](.editorconfig). The nesting limit
isn't, so check it yourself.

Apply the style to code you touch; don't reformat unrelated code.

## Pull requests

Title every pull request `type: topic` (for example `fix: handle omitted lists in project import`),
from a branch named `type/short-slug`. Types: `feat`, `fix`, `docs`, `chore`, `ci`, `refactor`,
`test`, `perf`. Full rules: [.claude/skills/pull-request/SKILL.md](.claude/skills/pull-request/SKILL.md).
