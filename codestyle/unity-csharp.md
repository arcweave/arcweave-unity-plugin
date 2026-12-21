# Unity C# code style

These rules apply to all C# in this repository: the runtime plugin, the editor scripts and the tests.

Apply them to code you write or change. Don't reformat untouched code in the same change, so
diffs stay small and reviewable.

## Braces and layout

- Put opening braces on their own line (Allman style) for namespaces, types, methods,
  properties, accessors, lambdas with a block body, and control statements.

  ```csharp
  public void ResetToDefaultValue()
  {
      if (Type == typeof(string))
      {
          Value = (string)DefaultValue;
      }
  }
  ```

- Always use braces for `if`, `else`, `for`, `foreach`, `while` and `do`, even when the body has
  a single statement.
- Expression-bodied members (`=>`) are fine for one-line properties and methods.
- Indent with 4 spaces, with no tabs. Use one statement per line.
- Use block-scoped `namespace Arcweave.X { ... }` (Unity's C# version doesn't support file-scoped
  namespaces). Namespaces don't follow the full folder path, so use the existing ones and don't
  create names like `Arcweave.Plugin.Runtime`. The table gives the namespace for new files; a few
  existing files differ (`Demo/Handlers/ArcweaveSaveHandler.cs` is in the global namespace, and
  `Runtime/INode.cs` and `Runtime/Interpreter/Nodes.cs` are legacy exceptions):

  | Folder | Namespace |
  |---|---|
  | `Assets/Arcweave/Plugin/Runtime/` (top level), `Assets/Arcweave/Plugin/Editor/`, `Assets/Arcweave/Demo/` | `Arcweave` |
  | `Assets/Arcweave/Plugin/Runtime/Project/` | `Arcweave.Project` |
  | `Assets/Arcweave/Plugin/Runtime/Interpreter/` | `Arcweave.Interpreter` |
  | `Assets/Arcweave/Plugin/Runtime/Interpreter/INodes/` | `Arcweave.Interpreter.INodes` |
  | `Assets/ArcweaveTests/Editor/` | `Arcweave.Tests` |

## Nesting and method complexity

- A method may nest **at most three** control structures inside one another. Count `if`, `else`,
  `for`, `foreach`, `while`, `do`, `switch` and `try`.
  - OK: `for` → `for` → `for`, or `if` → `if` → `for`
  - Not OK: `foreach` → `foreach` → `if` → `if` (four levels)
- An `else if` chain counts as one level, not one level per branch.
- The body of a lambda or local function counts toward the nesting of the method that contains it.
- When a fourth level would be needed, move the inner part into a separate, well-named private
  method. Early returns and guard clauses (`if (x == null) { return; }`) are the preferred way to
  avoid nesting in the first place.

  ```csharp
  // Not OK: four levels
  foreach (var board in boards)
  {
      foreach (var node in board.Nodes)
      {
          if (node is Element element)
          {
              if (element.HasContent())
              {
                  element.RunContentScript();
              }
          }
      }
  }

  // OK: the inner part is extracted
  foreach (var board in boards)
  {
      foreach (var node in board.Nodes)
      {
          RunContentScriptIfAny(node);
      }
  }

  private void RunContentScriptIfAny(INode node)
  {
      if (node is Element element)
      {
          if (element.HasContent())
          {
              element.RunContentScript();
          }
      }
  }
  ```

- Keep methods short and doing one thing. If a method needs a comment to separate its "steps",
  each step is probably its own method.

## Naming

| Element | Style | Example |
|---|---|---|
| Namespaces, types, methods, properties, events | PascalCase | `Variable`, `ResetToDefaultValue` |
| Interfaces | `I` + PascalCase | `IHasVariables` |
| Private fields (serialized or not) | camelCase, no prefix | `defaultValue`, `valueSerialized` |
| Public fields | camelCase | `projectAsset` |
| Parameters, locals (including local `const`) | camelCase | `variableName`, `sampleRate` |
| Constant fields and `static readonly` fields | PascalCase | `MaxRetries` |
| Booleans | Question-like | `isVisible`, `HasComponents` |

- Use names that say what something is, not abbreviations (`element`, not `el`).
- Use `nameof(...)` instead of string literals for member names.

## Unity specifics

- **Never rename a serialized field without `[FormerlySerializedAs("oldName")]`.** Unity stores
  data by field name, so renaming loses the saved values in existing assets and scenes.
- **Renaming a serialized auto-property needs the backing field's name.** With
  `[field: SerializeField]` or `[field: SerializeReference]`, Unity saves the data as
  `<OldName>k__BackingField`. `[FormerlySerializedAs("OldName")]` without `field:` doesn't
  compile on an auto-property (`CS0592`), and `[field: FormerlySerializedAs("OldName")]` compiles
  but doesn't match the backing field, so the saved data is lost without any error.

  ```csharp
  // Renamed from "boards" to "Boards"
  [field: FormerlySerializedAs("<boards>k__BackingField")]
  [field: SerializeReference]
  public List<Board> Boards { get; private set; }
  ```

- Prefer `[SerializeField] private` over `public` fields; expose state through properties.
- Use `[field: SerializeField]` for auto-properties that must be serialized.
- Don't use `?.`, `??` or `is null` on `UnityEngine.Object` types. Unity overrides `==` for
  destroyed objects, and those operators bypass it. Use `== null` / `!= null`.
- Cache `GetComponent` results; don't call it in `Update`.
- Avoid allocations in per-frame code (`Update`, `LateUpdate`, `FixedUpdate`): no LINQ, no string
  concatenation, no closures there.
- Wrap all editor-only code in `#if UNITY_EDITOR`, including every file in `Plugin/Editor/`.
  `ArcweavePlugin.asmdef` sits above that folder, so Unity ignores its special `Editor` name and
  compiles it into player builds.
- Format and parse numbers with `CultureInfo.InvariantCulture`.

## Comments and documentation

- Public API gets `/// <summary>` XML docs.
- Comments explain *why*, not *what*. Remove commented-out code instead of committing it.

## Tests

- Every behavior change comes with an EditMode test in `ArcweavePlugin.Editor.Tests`. That assembly
  is editor-only, so PlayMode tests can't live there: a test that needs the player loop needs a
  separate test assembly, which doesn't exist yet. Ask before adding one.
- Test names describe the behavior: `UpgradedAssetPreservesVariablesAndTheirScopes`.
