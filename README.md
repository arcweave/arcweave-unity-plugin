# Arcweave Plugin for Unity
![Language](https://img.shields.io/badge/language-C%23-4EAF1A?style=flat-square&logo=csharp&logoColor=FFFFFF&labelColor=4EAF1A)
![Open Issues](https://img.shields.io/github/issues-raw/arcweave/arcweave-unity-plugin?color=FF0000&style=flat-square&label=open%20issues)
![License](https://img.shields.io/badge/license-MIT-brightgreen.svg?style=flat-square)

This plugin imports [Arcweave](https://arcweave.com/) projects into Unity. It supports data exported from **Arcweave Project > Export > Engine > Export for Unity** (available to all users) or fetched via Arcweave's web API (available to Team workspaces only).

---

## Table of Contents

- [Installation](#installation)
  - [Upgrading from 3.x](#upgrading-from-3x)
- [Getting Data from Arcweave](#getting-data-from-arcweave)
- [Creating an ArcweaveProjectAsset](#creating-an-arcweaveprojectasset)
- [Using the Demo Scene](#using-the-demo-scene)
- [How the Demo Works](#how-the-demo-works)
- [Plugin Documentation](#plugin-documentation)
- [Important Notes](#important-notes)
- [Troubleshooting](#troubleshooting)

---

## Installation

Choose one of the following methods:

### Prerequisite: Unity UI

The bundled demo uses the Unity UI package. If your project does not already include it, install **Unity UI** (`com.unity.ugui`, version `2.0.0` or a compatible production release) from **Window > Package Manager** before importing the plugin. New Unity 6000.5 projects do not include this package by default, and the demo scripts cannot compile without it.

### Method 1: Unity Package from GitHub - Recommended

1. Download [`ArcweaveForUnity.unitypackage`](https://github.com/arcweave/arcweave-unity-plugin/releases/latest/download/ArcweaveForUnity.unitypackage) from the latest [GitHub release](https://github.com/arcweave/arcweave-unity-plugin/releases/latest)
2. In Unity, go to **Assets > Import Package > Custom Package** and select the downloaded file
3. Click **Import**. You can untick the `Demo` folder if you don't need the demo scene

Alternatively, download [`ArcweaveForUnity.zip`](https://github.com/arcweave/arcweave-unity-plugin/releases/latest/download/ArcweaveForUnity.zip), extract it, and copy the `Arcweave` folder into your Unity project's `Assets` folder.

### Method 2: Unity Asset Store

1. Get the asset from the [Unity Asset Store](https://assetstore.unity.com/packages/tools/integration/arcweave-for-unity-148326)
2. Open Unity and go to **Window > Package Manager**
3. Select **My Assets** from the dropdown
4. Find **Arcweave for Unity** and click **Download**, then **Import**

**Note:** This repository is not structured as a UPM (Unity Package Manager) package and cannot be installed via Git URL.

### Upgrading from 3.x

Version 4.0 has breaking changes. Check these after upgrading (the [changelog](Changelog.md) has the full list):

1. **Your UI runs each element's script twice.** `ArcweavePlayer` now calls `RunContentScript()` itself, before raising `onElementEnter`. If your `onElementEnter` handler still calls `e.RunContentScript()`, as the 3.x demo UI and README did, remove that call and only read `e.RuntimeContent`. Otherwise every script runs twice, for example `gold = gold + 10` adds 20. Nothing fails to compile, so search your code for `RunContentScript`.
2. **Saving needs a save handler.** Add an `ArcweaveSaveHandler` component to your scene and assign it to the **Save Handler** field of your `ArcweavePlayer`, as the demo scene does. Without one, saving and loading only log a warning. Replace the obsolete `Save()`, `Load()` and `ArcweavePlayer.SAVE_KEY` with `RequestSave()`, `RequestLoad()` and the player's `SaveKey`.
3. **Saves from 3.x can't be loaded.** The new saves also store visit counts, so older saves are not recognized and players start a new playthrough.
4. **The API key is no longer saved in the project asset.** If you import from the web:
   - Each developer enters their own key in the project asset's inspector, which saves it in their copy of the project, or sets the `ARCWEAVE_API_KEY` environment variable. See [Where the API Key Is Saved](#where-the-api-key-is-saved).
   - Assets that still contain a key keep importing, with a warning. Select each one and click **Move Key to User Settings** to remove the key from it. If the asset was ever committed or built, revoke the key in Arcweave and create a new one.
   - On a build server, pass the key from your secrets manager to `ImportProjectAsync(apiKey)`.
   - A game that imports from the web while it runs must pass the key to `ImportProjectAsync(apiKey)`, since builds no longer find it in the asset once it is moved out.
5. **Subclasses that override `FetchProjectJson()`** must add its new `string apiKey` parameter.
6. **Downloaded media is renamed after its Arcweave assets.** If you enabled **Download Media** in 3.1, the next import renames the files from their asset ids to their asset names, for example `monsignor.jpeg`. They keep their GUIDs, so scenes, prefabs and materials that use them keep working. Code or tools that find these files by path must use the new names. See [Media Downloaded from Web](#media-downloaded-from-web).

---

## Getting Data from Arcweave

### Option 1: Export for Unity

In Arcweave:

1. Open your project
2. Click the **Export** icon in the top bar
3. Go to the **Engine** tab
4. Click **Export for Unity**
5. Check **Include Assets** if your project uses images or audio

Without **Include Assets**, you will get a single `project.json` file with all data of your Arcweave project.

With **Include Assets**, you will get a `.zip` file containing:

- `project.json`: all data of your Arcweave project
- `assets/`: the project's asset files, in the same folder structure as the project's asset library
- `cover/`: the project cover image, if the project has one

**File placement:**
- Place `project.json` anywhere in your Unity project's `Assets` folder.
- **For this demo project, images must go in a `Resources` folder** (create one if it doesn't exist) or they won't load at runtime.

### Option 2: Use Arcweave's Web API

Available to **Team workspaces**.

You will need:
- Your Team workspace **API key** (found in your Workspace's API section).
- Your **project hash** (found in Project Properties).

Importing from web can also download the images and audio your project uses (see [Media Downloaded from Web](#media-downloaded-from-web)), so you don't need to copy them into a `Resources` folder.

See the [Arcweave API Documentation](https://docs.arcweave.com/integrations/web-api) for details.

---

## Creating an ArcweaveProjectAsset

To import your data into Unity:

1. Right-click in the Unity Project Window.
2. Navigate to **Create > Arcweave > Project Asset**.
3. Name the new `.asset` file as you prefer.
4. Select it to open the Inspector.

### Import Settings

Choose your import source:

- **From Json**: Drag your `project.json` file into the "Project Json File" field.
- **From Web**: Enter your **API Key** and **Project Hash**. Optionally enable **Download Media** to download the project's images and audio.

If you show the text with TextMeshPro or UI Toolkit, set **Rich Text Target** to **TextMeshPro / UI Toolkit** to keep underline and strikethrough. See [Rich Text Target](#rich-text-target).

### Where the API Key Is Saved

The API key is not saved in the project asset, so it isn't committed to version control or included in your builds. The **API Key** field saves it in `UserSettings/ArcweaveSettings.json` in your Unity project folder, as plain text. It belongs to that copy of the project: each developer enters their own key in their own copy, and every project asset in the Unity project uses it. Anyone who can read your project folder can read the key, so keep the folder private on shared machines. Unity's `.gitignore` template already excludes the `UserSettings` folder. If your project doesn't use it, add `/UserSettings/` to your `.gitignore` (or your version control's ignore list).

When no key is passed to the import, a web import looks for one in this order:

1. The key in `UserSettings/ArcweaveSettings.json` (the **API Key** field).
2. The `ARCWEAVE_API_KEY` environment variable, for example on a build server. The inspector tells you when it is used.
3. A key saved in the project asset by an older version of the plugin. The import logs a warning.

The first two are only available in the Unity Editor. In a build, an import uses the key passed to it (see below), or a key still saved in the asset.

#### Upgrading from an older version

Older versions saved the API key in the project asset. When an asset still contains one, its inspector shows a warning, whatever its import source, with a **Move Key to User Settings** button. The button moves the key to your user settings and removes it from the asset. If you already have a key in your user settings or in `ARCWEAVE_API_KEY`, the button is **Remove Key from Asset** and keeps your key instead. Undo can't bring the removed key back. Builds also log a warning for every project asset that still contains a key. If the asset was ever committed or built with the key, revoke it in Arcweave and create a new one: removing it from the asset doesn't remove it from your version control history or from builds you already shipped.

Click the **Import Project** button to begin the import.

### Media Downloaded from Web

**Download Media** is disabled by default, so your project only relies on media downloaded from Arcweave if you choose to. When it is enabled, importing from web in the Unity Editor downloads every image used as an element or component cover and every audio file attached to an element through Arcweave's web API. The first import saves the files in a `<Project Asset Name> Media` folder next to the project asset and links them to the imported project, so they are included in builds without a `Resources` folder.

Each file is named after its Arcweave asset, directly in the media folder. Arcweave's asset folders aren't recreated. For example, The Castle template's `monsignor.jpeg` is saved as `<Project Asset Name> Media/monsignor.jpeg`.

- Each import refreshes the media: changed files are updated in place and files the project no longer uses are deleted. The importer only overwrites, renames or deletes files it downloaded for that project asset. A duplicated project asset downloads its own copy of the media.
- A file's name is set when it is first downloaded. Renaming or moving the asset in Arcweave, or the file in Unity, doesn't move the file. Later imports keep updating it wherever it is, so its GUID and every scene, prefab and asset that references it keep working. If the asset's extension changes (for example, from `.png` to `.jpg`), a new file named after the asset's current name replaces it.
- Characters that aren't allowed in file names on every platform (`< > : " / \ | ? *` and control characters) become `_`. Trailing dots and spaces are removed. Names that Windows reserves (such as `CON` or `NUL.png`), or that Unity would hide because they start with `.`, get a `_`. Names longer than 100 characters (or 200 bytes in UTF-8, which matters for non-Latin scripts) before the extension are shortened. If the name is taken by a file the importer doesn't own, or by another asset with the same name (ignoring case and how accented letters are encoded), a number is added (for example, `Cover 1.png`).
- Projects imported with version 3.1.0 have files named after their Arcweave asset ids. The next import renames each of them once to its asset's name, keeping its GUID and every reference to it. Files you already renamed or moved keep their names.
- If a file fails to download, the import continues, keeps any previously downloaded copy of that file, and logs a warning.
- Unity cannot import some formats Arcweave accepts (`.webp` images and `.webm` audio). These are skipped with a warning.
- Media downloads count towards your workspace's API rate limit. When the limit is reached, the importer waits up to a minute and tries each media download again, up to five attempts in total, so importing projects with lots of media can take a while. Click **Cancel** on the progress bar to stop downloading; media that was not downloaded keeps its previous copy.
- Media is only downloaded in the Unity Editor, including when `ArcweavePlayer` imports the project on Play. Reimporting in a built player keeps the media downloaded in the editor for the assets the project still uses.

Leave **Download Media** disabled to provide images and audio yourself in a `Resources` folder, as described below. Disabling it later doesn't delete downloaded files, but the next import no longer uses them.

### Rich Text Target

Arcweave's rich text is converted to Unity rich text tags. **Rich Text Target** sets which text component the project's text is shown in, since they support different tags:

| Rich Text Target | For | Bold & italic | Underline & strikethrough |
|------------------|-----|---------------|---------------------------|
| **Legacy Text (uGUI Text, IMGUI)** (default) | uGUI `Text`, as in the demo, and IMGUI | `<b>`, `<i>` | Shown as plain text |
| **TextMeshPro / UI Toolkit** | TextMeshPro and UI Toolkit | `<b>`, `<i>` | `<u>`, `<s>` |

It applies to `Element.RuntimeContent`, `Connection.RuntimeLabel`, `Path.text` and rich text `Attribute.data`. You don't need to import the project again after changing it; already-evaluated `RuntimeContent` and `RuntimeLabel` update the next time `RunContentScript()` or `RunLabelScript()` runs, and rich text `Attribute.data` updates on its next read. From code, set `aw.RichTextTarget = RichTextTarget.TextMeshPro` (in `Arcweave.Interpreter`). The Project Viewer always uses legacy text.

With **TextMeshPro / UI Toolkit**, a `<` typed in Arcweave is wrapped in `<noparse>` so it is shown as text, eg. a writer typing `<u>` sees `<u>`, not underlined text. Legacy Text has no way to escape `<`, so text the writer types that looks like a supported tag, such as `<b>`, is still applied.

After successful import, the Inspector displays:
- The project name
- All global variables and their values
- An **"Open Project Viewer"** button for viewing the project flowchart

If you press Play before importing, `ArcweavePlayer` imports the project automatically. You can also import from code with `await aw.ImportProjectAsync()`, or `await aw.EnsureImportedAsync()` to import only when the asset has no playable project yet.

To import from web with an API key that isn't saved in the asset, pass it to the import: `await aw.ImportProjectAsync(apiKey)` or `await aw.EnsureImportedAsync(apiKey)`. The key is used to download the project and its media and is never saved, so it can come from wherever you keep secrets, such as an environment variable or a secrets manager on a build server. The key is trimmed, and a `null`, empty or blank key uses the stored one, as described in [Where the API Key Is Saved](#where-the-api-key-is-saved). If an import is already running, the call joins it and that import keeps the key it started with.

Importing from code changes the project asset in memory only. In an editor script, for example one a build server runs before building, save the asset after the import so the build and the next editor session use the new project:

```csharp
// Editor script, eg. run with -executeMethod before building
await aw.ImportProjectAsync(System.Environment.GetEnvironmentVariable("ARCWEAVE_API_KEY"));
UnityEditor.EditorUtility.SetDirty(aw);
UnityEditor.AssetDatabase.SaveAssetIfDirty(aw);
```

> **Tip:** Treat **From Web** as a development workflow and import the project in the editor before building, so your game doesn't need an API key or a network connection to start. Don't embed your API key in your game to import from web at runtime: anyone with the build can read it.


---

## Using the Demo Scene

The plugin includes a `Demo` folder with a complete example scene.

### Running the Demo

1. Open **ArcweaveDemoScene** from the Demo folder.
2. Select the **ArcweavePlayer** GameObject in the hierarchy.
3. Assign your imported project asset to the `AW` field.
4. Press **Play**.

### Unity 6+ Input System Fix

**If you're using Unity 6 or newer**, you need to update the Input System module:

1. In the Hierarchy, select the **EventSystem** GameObject
2. In the Inspector, find the **Standalone Input Module** component
3. Click the **Replace with InputSystemUIInputModule** button
4. This upgrades the legacy Input Manager to the new Input System

Without this step, UI interactions (buttons, clicks) will not work in Unity 6+.

### Adding Image Assets

Images are downloaded when importing from web with **Download Media** enabled. Otherwise:

1. Create a `Resources` folder in your Unity project (if it doesn't exist).
2. Copy your image files into the `Resources` folder.
3. Ensure image filenames match those in Arcweave (without extension).
4. Set each image's **Texture Type** to **Default** in Import Settings.

The plugin loads images dynamically using `Resources.Load()`.

### Adding Audio Assets

Audio is downloaded when importing from web with **Download Media** enabled. Otherwise:

1. Create a `Resources` folder in your Unity project (if it doesn't exist).
2. Copy your audio files into the `Resources` folder.
3. Ensure audio filenames match those in Arcweave (including extension, e.g. `sfx.mp3`).

The plugin resolves audio clips dynamically using `AudioAsset.TryGetAudioClip()`, which calls `Resources.Load<AudioClip>()` with the filename (without extension).

---

## How the Demo Works

The demo consists of two main components that work together:

### Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                      ArcweavePlayer                              │
│  (Handles narrative logic, traversal, and state management)      │
├─────────────────────────────────────────────────────────────────┤
│  Events:                                                         │
│  ├── onProjectStart    → Fired when narrative begins             │
│  ├── onElementEnter    → Fired when entering any element         │
│  ├── onElementOptions  → Fired when multiple choices available   │
│  ├── onWaitInputNext   → Fired when single path (continue)       │
│  └── onProjectFinish   → Fired when narrative ends               │
└─────────────────────────────────────────────────────────────────┘
                              │
                              │ subscribes to events
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                     ArcweavePlayerUI                             │
│  (Handles all visual display and user interaction)               │
├─────────────────────────────────────────────────────────────────┤
│  Responsibilities:                                               │
│  ├── Display dialogue text (RuntimeContent)                      │
│  ├── Display cover images and character portraits                │
│  ├── Create choice buttons dynamically                           │
│  ├── Handle button clicks → invoke callbacks                     │
│  └── Manage Save/Load UI                                         │
└─────────────────────────────────────────────────────────────────┘
```

### Event Flow Diagram

```
         PlayProject()
              │
              ▼
    ┌─────────────────┐
    │   Initialize    │ ← Resets variables and visits, restores the save (if any)
    │     Project     │
    └────────┬────────┘
              │
              ▼
    ┌─────────────────┐
    │ onProjectStart  │ ← UI can show "Game Started" message
    └────────┬────────┘
              │
              ▼
    ┌─────────────────┐
    │  Enter Element  │ ← Visits++, then RunContentScript()
    │                 │
    └────────┬────────┘
              │
              ▼
    ┌─────────────────┐
    │ onElementEnter  │ ← UI displays content and images
    └────────┬────────┘
              │
              ▼
    ┌─────────────────┐
    │  GetOptions()   │ ← Evaluates all branch conditions
    └────────┬────────┘
              │
      ┌───────┴───────┐
      │               │
      ▼               ▼
┌───────────┐   ┌───────────┐   ┌───────────┐
│ Multiple  │   │  Single   │   │ No Paths  │
│  Paths    │   │   Path    │   │  (End)    │
└─────┬─────┘   └─────┬─────┘   └─────┬─────┘
      │               │               │
      ▼               ▼               ▼
┌───────────┐   ┌───────────┐   ┌───────────┐
│onElement- │   │onWaitInput│   │onProject- │
│  Options  │   │   Next    │   │  Finish   │
└─────┬─────┘   └─────┬─────┘   └───────────┘
      │               │
      │  callback(i)  │  callback()
      │               │
      └───────┬───────┘
              │
              ▼
    ┌─────────────────┐
    │ Execute Path    │ ← Runs Arcscript in connection labels
    │ Connection      │
    │ Labels          │
    └────────┬────────┘
              │
              ▼
         Enter Next
          Element
           (loop)
```

### Key Methods Used in Demo

| Method | Class | Purpose |
|--------|-------|---------|
| `Project.Initialize()` | Project | Reset variables and visits before starting |
| `element.Visits++` | Element | Track how many times element was visited |
| `element.GetOptions()` | Element | Get available paths from current element |
| `element.RuntimeContent` | Element | Get evaluated dialogue text |
| `element.RunContentScript()` | Element | Execute Arcscript and update RuntimeContent (`ArcweavePlayer` already calls it before `onElementEnter`) |
| `element.GetCoverOrFirstComponentImage()` | Element | Get element's cover or first component image |
| `element.GetAudioAssets()` | Element | Get audio assets attached to the element |
| `path.ExecuteAppendedConnectionLabels()` | Path | Run Arcscript in connection labels |
| `path.text` | Path | Get label text or target element title |
| `options.Paths` | Options | List of valid paths to choose from |
| `options.hasPaths` | Options | Check if any paths exist |
| `options.hasOptions` | Options | Check if multiple choices available |

---

## Plugin Documentation

### Project

The root container for an imported Arcweave project. Access via `ArcweaveProjectAsset.Project`.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `name` | string | Project name |
| `boards` | List\<Board\> | All boards in the project |
| `components` / `Components` | List\<Component\> | All components (characters/entities) |
| `GlobalVariables` | List\<Variable\> | All global/project-scoped variables |
| `Variables` | List\<Variable\> | Deprecated alias for `GlobalVariables` |
| `StartingElement` | Element | Entry point for the narrative |
| `RichTextTarget` | RichTextTarget | Text component runtime text is converted for. Set by the project asset's **Rich Text Target** |

#### Methods

| Method                                                      | Description |
|-------------------------------------------------------------|-------------|
| `void Initialize()`                                         | **Must call before use.** Resets all variables and visit counts. |
| `Board BoardWithID(string id)`                              | Get board by ID |
| `Board BoardWithName(string name)`                          | Get board by name |
| `Element ElementWithId(string id)`                          | Get element by ID |
| `T GetNodeWithID<T>(string id)`                             | Get any node by ID and type |
| `Variable GetVariable(string name, string scope = null)`    | Get a variable by name. Pass a board or component `CustomId` for scoped variables |
| `IEnumerable<Variable> GetAllVariables()`                   | Enumerate global, board-scoped, and component-scoped variables |
| `bool SetVariable(string name, object value)`               | Set a global/project-scoped variable by name |
| `bool SetVariable(string name, string scope, object value)` | Set a scoped variable by name and owner `CustomId` |
| `void ResetVariablesToDefaultValues()`                      | Reset all variables to defaults |
| `string SaveVariables()`                                    | Serialize current global and scoped variable state to JSON |
| `void LoadVariables(string json)`                           | Restore current global and scoped variable state from JSON |
| `string SaveVisits()`                                       | Serialize visit counts to JSON |
| `void LoadVisits(string visitsSave)`                        | Restore visit counts from JSON |
| `void CaptureState(StateSnapshot snapshot)`                 | Copy current variable values and visit counts into a reusable in-memory snapshot, without serializing |
| `string SaveVariables(StateSnapshot snapshot)`              | Serialize the variable values held by a snapshot to JSON |
| `string SaveVisits(StateSnapshot snapshot)`                 | Serialize the visit counts held by a snapshot to JSON |
| `int Visits(string elementId)`                              | Get visit count for an element |
| `void ResetVisits()`                                        | Reset all visit counts to 0 |

---

### Scoped Variables

Boards and components can define scoped variables in addition to project/global variables. In current exports, scoped variables are backed by boolean, integer, float, or plain-string attributes with a custom ID.

- `Project.GlobalVariables` contains only project/global variables.
- `Board.Variables` and `Component.Variables` contain their scoped variables.
- `Project.GetAllVariables()` enumerates variables from all three scopes.
- Scoped variables use the attribute's `CustomId` as their name and the owning container's `CustomId` as their scope.
- The attribute ID remains the variable ID used by runtime changes and save data.
- In Arcscript, scoped variables use `containerCustomId.variableName`.

```csharp
Variable globalHealth = project.GetVariable("health");
Variable boardHealth = project.GetVariable("health", "intro_board");
Variable componentHealth = project.GetVariable("health", "hero");

project.SetVariable("health", 10);
project.SetVariable("health", 2, "intro_board");
project.SetVariable("health", 5, "hero");
```

Both the source attribute and its board/component must have a `CustomId` for the attribute to become a scoped variable. Plain-string attributes with null data import as an empty string.

#### Upgrading from `Project.Variables`

Use `Project.GlobalVariables` when accessing the global-variable list. Existing `Project.Variables` code continues to work through a deprecated alias to the same list. `IProject.Variables` remains available so existing interpreter callers and custom implementations remain compatible.

Previously imported Unity assets retain their global variables automatically; no reimport is required. The Arcweave JSON export format and variable save-state format are unchanged.

---

### Board

Container for narrative nodes.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Unique identifier |
| `CustomId` | string | Optional Arcweave custom id used as the board-variable scope |
| `Name` | string | Board name |
| `Nodes` | List\<INode\> | All nodes (Elements, Branches, Jumpers) |
| `Notes` | List\<Note\> | Annotation notes |
| `Attributes` | List\<Attribute\> | Board attributes |
| `Variables` | List\<Variable\> | Variables scoped to this board |

#### Methods

| Method | Description |
|--------|-------------|
| `T NodeWithID<T>(string id)` | Get node by ID and type |
| `Element ElementWithID(string id)` | Get element by ID |

---

### Element

A narrative node containing dialogue content.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Unique identifier |
| `Title` | string | Element title (may contain Arcscript) |
| `RawContent` | string | Original content with Arcscript markup |
| `RuntimeContent` | string | Evaluated content (**call RunContentScript() first!**) |
| `Visits` | int | Visit counter (get/set) |
| `Components` | List\<Component\> | Attached characters/entities |
| `Attributes` | List\<Attribute\> | Custom metadata |
| `Outputs` | List\<Connection\> | Outgoing connections |
| `Inputs` | IReadOnlyList\<Connection\> | Incoming connections, from elements and branch conditions (see below) |
| `cover` | Cover | Cover image reference |
| `AudioAssets` | AudioAsset[] | Audio assets attached to this element |

#### Methods

| Method | Description |
|--------|-------------|
| `void RunContentScript()` | Evaluate Arcscript in content → updates RuntimeContent and applies the variable changes. `ArcweavePlayer` calls it for you before `onElementEnter` |
| `Options GetOptions()` | Get available paths (evaluates branch conditions) |
| `bool HasContent()` | Check if element has content |
| `bool HasComponent(string name)` | Check if element has component by name |
| `bool TryGetComponent(string name, out Component c)` | Try to get component by name |
| `Texture2D GetCoverImage()` | Get the downloaded cover image or load it from Resources |
| `Texture2D GetFirstComponentCoverImage()` | Get first component's cover image |
| `Texture2D GetCoverOrFirstComponentImage()` | Get cover or fallback to component image |
| `AudioAsset[] GetAudioAssets()` | Get all audio assets attached to this element |

#### Code Example

```csharp
// WRONG - RuntimeContent will be empty/outdated
string text = element.RuntimeContent;  // ❌ Don't do this!

// CORRECT - Always call RunContentScript() first
element.RunContentScript();            // ✅ Evaluates Arcscript
string text = element.RuntimeContent;  // ✅ Now it's updated

// Get available choices
Options options = element.GetOptions();
if (options.hasPaths) {
    foreach (Path path in options.Paths) {
        Debug.Log("Choice: " + path.text);
    }
}

// Find the elements that lead to this one
foreach (Connection input in element.Inputs) {
    if (input.Source is Element previous) {
        Debug.Log("Comes from: " + previous.Title);
    }
}
```

`Inputs` holds the connections that end at the element, ordered by board and then by their source's outputs. They are the same `Connection` objects as in their source's `Outputs`. An input's `Source` is the element it starts from, or the branch `Condition` when it comes out of a branch. A connection that ends at a jumper is an input of the jumper, not of the element the jumper leads to: to include those, also look at the `Inputs` of the jumpers whose `Target` is the element. Branches and jumpers have `Inputs` too. Inputs are linked when the project is imported and when it is initialized, so they don't add anything to the project asset. If your code changes an element's `Outputs` or a connection's target, call `project.LinkInputs()` so `Inputs` match.

---

### Connection

Link between nodes with optional label.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Unique identifier |
| `RawLabel` | string | Original label with Arcscript |
| `RuntimeLabel` | string | Evaluated label (**call RunLabelScript() first!**) |
| `Source` | INode | Source node |
| `Target` | INode | Target node |
| `isValid` | bool | True if connection has valid ID |

#### Methods

| Method | Description |
|--------|-------------|
| `void RunLabelScript()` | Evaluate Arcscript → updates RuntimeLabel |

---

### Branch

Conditional branching node with if/elseif/else logic.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Unique identifier |
| `Conditions` | List\<Condition\> | Ordered conditions (first true wins) |
| `Inputs` | IReadOnlyList\<Connection\> | Incoming connections |
| `colorTheme` | string | Visual theme color |

---

### Condition

Single condition in a branch.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Unique identifier |
| `Script` | string | Arcscript condition expression |
| `Output` | Connection | Output connection if true |

#### Methods

| Method | Description |
|--------|-------------|
| `bool Evaluate()` | Evaluate condition (empty scripts return true) |

---

### Jumper

Navigation shortcut to another element.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Unique identifier |
| `Target` | Element | Target element to jump to |
| `Inputs` | IReadOnlyList\<Connection\> | Incoming connections |

---

### Component

Character or entity definition. **Not a Unity MonoBehaviour.**

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Unique identifier |
| `CustomId` | string | Arcweave custom ID used as a variable scope |
| `Name` | string | Component name |
| `Attributes` | List\<Attribute\> | Custom attributes |
| `Variables` | List\<Variable\> | Variables scoped to this component |
| `cover` | Cover | Cover image reference |

#### Methods

| Method | Description |
|--------|-------------|
| `Texture2D GetCoverImage()` | Get the downloaded cover image or load it from Resources |

---

### Attribute

Custom metadata on elements, components, or boards.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Arcweave attribute identifier |
| `CustomId` | string | Optional Arcscript variable name for eligible scoped attributes |
| `Name` | string | Attribute name |
| `Type` | DataType | Plain/rich string, component list, boolean, integer, or float |
| `data` | object | Attribute data (lazy-evaluated for RichText) |
| `containerType` | ContainerType | Element, Component, or Board |
| `containerId` | string | ID of the container |

---

### Variable

Project/global, board-scoped, or component-scoped state variable. Supports: `int`, `double`, `bool`, `string`.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Id` | string | Arcweave variable identifier used for runtime updates and save/load |
| `Name` | string | Variable name |
| `Value` | object | Current value |
| `DefaultValue` | object | Initial value |
| `Parent` | IHasVariables | Owning scope (`null` for globals, otherwise a `Board` or `Component`) |
| `Type` | Type | System.Type of the value |

#### Methods

| Method | Description |
|--------|-------------|
| `void ResetToDefaultValue()` | Reset to default value |

---

### Cover

Image or video reference.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `type` | Cover.Type | Image, Youtube, or Undefined |
| `filePath` | string | Asset filename |
| `assetId` | string | Arcweave asset id |
| `downloadedImage` | Texture2D | Image downloaded when importing from web |

#### Methods

| Method | Description |
|--------|-------------|
| `Texture2D ResolveImage()` | Return the downloaded image, otherwise load it from a Resources folder |

---

### Options

Available paths from an element. Created by `Element.GetOptions()`.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `Element` | Element | Source element |
| `Paths` | List\<Path\> | Valid paths to next elements |
| `hasPaths` | bool | True if any paths exist |
| `hasOptions` | bool | True if multiple paths OR path has label |

---

### Path

Resolved path to a target element.

#### Properties

| Property | Type | Description |
|----------|------|-------------|
| `label` | string | Connection label (if any) |
| `text` | string | Label or target element's title |
| `TargetElement` | Element | Destination element |

#### Methods

| Method | Description |
|--------|-------------|
| `void ExecuteAppendedConnectionLabels()` | Run Arcscript in all connection labels along path |

---

### ArcweavePlayer

Event-driven narrative player (demo helper class).

#### Inspector Fields

| Field | Type | Description |
|-------|------|-------------|
| `aw` | ArcweaveProjectAsset | The project to play |
| `autoStart` | bool | Auto-start on scene load |
| `saveMode` | SaveMode | Controls when the player automatically saves progress |
| `saveHandler` | ArcweaveSaveHandler | Optional save handler component to handle save/load events |

#### Events

| Event | Signature | Description |
|-------|-----------|-------------|
| `onProjectStart` | `(Project)` | Narrative started |
| `onProjectFinish` | `(Project)` | Narrative ended |
| `onElementEnter` | `(Element)` | Entered new element |
| `onElementOptions` | `(Options, Action<int>)` | Multiple choices available |
| `onWaitInputNext` | `(Action)` | Single path, waiting for continue |
| `onProjectUpdated` | `(Project)` | Fired when the variables and visits were replaced as a whole: after `PlayProject()`, a restart or `RequestLoad()` has entered its element (so it includes that element's script), and after `ResetVariables()`. Not after `ResetSave()`, which doesn't change them |
| `onSavesReset` | `()` | Fired after `ResetVariables()` or `ResetSave()` clears the saved state |
| `onSaved` | `()` | Fired after a save was handed to the save handler, by `RequestSave()` or an autosave |


#### Methods

| Method | Description |
|--------|-------------|
| `void PlayProject()` | Start or restart the narrative, importing the project first if needed. The first call resumes the save, if any, and so does the first call after assigning another project asset to `aw`; calling it on the project that ran last, also if `RequestLoad()` or `Next()` entered its element, restarts it from the starting element in a clean state, without clearing the save. In `Manual` mode the save stays available to `RequestLoad()`; in `AutoSaveAlways` the first element's autosave overwrites it |
| `Task PlayProjectAsync()` | Same as `PlayProject()`, but awaitable. Overlapping calls share the same pending start |
| `void RestartProject()` | Like a restart with `PlayProject()`, but also clears the save. Use it to start a project just assigned to `aw` from the beginning. It clears the save of every project asset with the same Save Id |
| `bool CanSave` | True while an element is playing; there is nothing to save before the start or after the end |
| `void RequestSave()` | Requests a save of the current game state |
| `bool RequestLoad()` | Restores the saved variables and visits and navigates to the saved element, returns true if successful |
| `void ResetVariables()` | Resets all project variables to their default values and clears saved state |
| `bool ResetSave()` | Clears saved data without resetting the in-memory project; returns true if a complete save existed |
| `bool HasSave()` | Returns true if the project has a save. A save made by an earlier version is only found once the project is imported |
| `string SaveKey` | The key the player saves under: `ArcweaveSaveHandler.SaveKeyFor()` with the `SaveId` of its project asset |

For compatibility, the obsolete `ArcweavePlayer.Save()`, `Load()`, and `SAVE_KEY` remain available. Use `RequestSave()`, `RequestLoad()`, and `SaveKey` in new code. Saving and loading require an assigned save handler.

# ArcweaveSaveHandler Methods

| Method | Description |
|--------|-------------|
| `static string SaveKeyFor(string saveId)` | The save key of a project asset's `SaveId`: `arcweave_save.<saveId>` |
| `bool HandleSaveRequest(string saveKey, string elementId, string variables, string visits, bool writeToDiskNow = true)` | Stores the game state under `saveKey`. With `writeToDiskNow` false the disk write is postponed (see below) |
| `void WriteToDisk()` | Writes PlayerPrefs to disk now, including a postponed save |
| `bool HandleLoadRequest(string saveKey, out string elementId, out string variables, out string visits)` | Reads the game state stored under `saveKey` |
| `void ResetSave(string saveKey)` | Deletes the save stored under `saveKey` |
| `bool HasSave(string saveKey)` | Returns true if a complete save is stored under `saveKey` |
| `bool MoveSave(string fromSaveKey, string toSaveKey)` | Moves a save to another key, replacing any save there. Returns false and changes nothing if the save can't be loaded: it must be complete, with an element and variables |

The methods without a `saveKey` parameter (`HandleSaveRequest(elementId, ...)`, `HandleLoadRequest(out ...)`, `ResetSave()` and `HasSave()`) and `ArcweaveSaveHandler.SAVE_KEY` are obsolete. They use the old key shared by every project, which `ArcweavePlayer` no longer saves under, so they don't see or clear its saves. Use the player's `RequestSave()`, `RequestLoad()`, `HasSave()` and `ResetSave()` instead: the first three also move a save made by an earlier version to the project's key first, and `ResetSave()` also deletes it if it belongs to the project or is incomplete. The methods with a `saveKey` parameter don't.

| Field | Type | Description |
|-------|------|-------------|
| `maxSecondsBeforeDiskWrite` | float | A postponed save (an autosave) is written to disk at most this many seconds later. Default 5 |

### Saving and loading

- Each project asset has its own save, under a key made from its **Save Id** (`ArcweaveProjectAsset.SaveId`), so players of different projects don't load or overwrite each other's saves, even when they share a save handler. The Save Id is shown in the project asset's inspector. The editor sets it to the asset's GUID, so renaming or moving the asset keeps its save, and a duplicated asset gets its own id. Type the same id in several project assets, or paste one asset's Save Id into the others, to share their save, for example one asset per language of a project. An id you set is kept. Changing the id leaves the saves made with the previous one behind. An asset created from code, with `ScriptableObject.CreateInstance`, or inside a package, has no id until you set one, and uses its name.
- Only share a Save Id between versions of the same Arcweave project, such as its languages. To switch language during the story, call `RequestSave()` (not needed with `AutoSaveAlways`), assign the other asset to `aw` and call `PlayProject()`: it continues from the same element with the same variables and visits. Keep in mind:
  - Import every version from the same state of the project. If the saved element is missing in the version you switch to, the save can't be loaded and is deleted, for every asset that shares it.
  - Saved variables replace the ones of the new version, so a text variable keeps the text of the language it was saved in. Numbers and booleans are not affected.
- Saves made by earlier versions are stored under one key shared by every project. The first time a player looks for its save after its project is imported, it moves that save to its own key if the saved element is in its project, or deletes it if the project already has its own save. A save from another project is left for that project's player. If several project assets contain the same elements, for example one per language, give them the same Save Id before you release the update: otherwise the first one that is played takes the old save.
- A save stores the current element, and the variables and visit counts as they were **when that element was entered** (before its visit was counted and its content script ran). Loading restores them and enters the element again, so the visit count and the script replay exactly as the first time and the same dialogue is shown.
- Variables and visits changed by your own code while an element is on screen are not part of a save made at that point.
- If `aw.Project` is replaced while the player exists (`ImportProjectAsync()`, Import in the inspector), the player initializes the new project the next time it starts.
- A save that can't be loaded (corrupt data, or an element that no longer exists in the project) is logged as an error and deleted, and the project starts from its starting element.
- Dialogue that uses non-deterministic Arcscript (e.g. `random()`) can render differently after a load.
- With `SaveMode.AutoSaveAlways` the player saves every time it enters an element; with `SaveMode.Manual` it only saves when you call `RequestSave()`. The demo UI shows the Save and Load buttons only in `Manual` mode, since in `AutoSaveAlways` the save would be overwritten at every element.
- `PlayerPrefs.Save()` is a slow synchronous disk write, so autosaves are not written right away: `ArcweaveSaveHandler` writes them at most `maxSecondsBeforeDiskWrite` (5 by default) later, and also when the app is paused, loses focus, quits or the handler is disabled or destroyed. A disabled handler writes every save right away. A crash can lose at most that much progress. `RequestSave()` and `ResetSave()` are written to disk right away.
- The state at element entry is kept in memory as a `StateSnapshot` (`Project.CaptureState`) and only turned into JSON when a save is made. Without a save handler nothing is captured.

## Important Notes

1. **Unity 6+ requires Input System update**: If using Unity 6 or newer, the EventSystem must use the new Input System module. Select EventSystem in Hierarchy, find Standalone Input Module in Inspector, and click "Replace with InputSystemUIInputModule". Without this, UI buttons won't respond to clicks. See [Unity 6+ Input System Fix](#unity-6-input-system-fix).

2. **RuntimeContent requires RunContentScript()**: The `RuntimeContent` property is not automatically evaluated. You must call `RunContentScript()` before reading it. `ArcweavePlayer` already calls it before raising `onElementEnter`, so a handler on that event must only read `RuntimeContent`: calling `RunContentScript()` again would apply the element's variable changes twice.

3. **GetOptions() has side effects**: This method internally saves and restores variable state while evaluating branch conditions.

4. **Initialize() resets everything**: Calling `Project.Initialize()` resets all global and scoped variables to defaults and all visit counts to 0.

5. **Scoped variables require scope**: `Project.GetVariable("health")` only searches project/global variables. Pass the owning board or component `CustomId` to access a scoped variable.

6. **Images and Audio clips come from web imports or a Resources folder**: Importing from web with **Download Media** enabled downloads cover images and audio clips. Otherwise they are loaded via `Resources.Load<T>()`, so place them in any `Resources` folder and ensure filenames match (without extension).

7. **Components are not MonoBehaviours**: Arcweave Components represent characters/entities in your narrative, not Unity components.

8. **Visit tracking is manual**: The `Visits` property must be incremented manually (or use ArcweavePlayer which does it automatically).

---

## Troubleshooting

### Buttons not responding in Unity 6+?

**Problem:** UI buttons don't respond to clicks in Unity 6 or newer versions.

**Solution:**
1. Select **EventSystem** in the Hierarchy
2. In the Inspector, locate **Standalone Input Module**
3. Click **Replace with InputSystemUIInputModule**
4. This migrates from the legacy Input Manager to the new Input System

Unity 6 requires the new Input System for UI interactions.

### Audio clips not loading?

**Problem:** `TryGetAudioClip()` returns null.

**Solution:**
- If you import from web, check the Console for download warnings and confirm **Download Media** is enabled
- Ensure audio files are in a folder named exactly `Resources` (case-sensitive)
- Verify the filename in your Arcweave project matches the file on disk (the plugin strips the extension automatically)
- Confirm the audio format is supported by Unity (e.g. `.wav`, `.mp3`, `.ogg`)

### Images not loading?

**Problem:** `GetCoverImage()` returns null.

**Solution:**
- If you import from web, check the Console for download warnings and confirm **Download Media** is enabled
- Ensure images are in a folder named exactly `Resources` (case-sensitive)
- Verify the filename matches (without extension)
- Check the image's Texture Type is set to **Default** in Import Settings

### RuntimeContent is empty or shows Arcscript markup?

**Problem:** Seeing `{variable_name}` or `if/endif` blocks in text.

**Solution:**
```csharp
// Always call this before reading RuntimeContent
element.RunContentScript();
```

When you use `ArcweavePlayer`, it already does this before `onElementEnter`: just read `RuntimeContent` in your handler.

### "NullReferenceException" when accessing variables?

**Problem:** Variables are null or throw errors.

**Solution:**
```csharp
// Call Initialize() once before using the project
project.Initialize();
```

### Choices/paths not appearing?

**Problem:** `GetOptions()` returns no paths or wrong paths.

**Solution:**
- Check your branch conditions in Arcweave - they might all be evaluating to false
- Verify variable values are correct: `Debug.Log(project.GetVariable("varName").Value);`
- Use the Project Viewer in Unity to visually inspect connections

### Save/Load not working?

**Problem:** `RequestLoad()` doesn't restore the correct state.

**Solution:**
- Ensure `saveHandler` is assigned on the `ArcweavePlayer` and that you called `RequestSave()` (or use `AutoSaveAlways`) before loading
- PlayerPrefs persists between sessions - use `PlayerPrefs.DeleteAll()` to clear if testing
- Check the save keys exist: `arcweave_save.<Save Id>_currentElement`, `_variables` and `_visits` (`HasSave()` needs all three), where `<Save Id>` is the one shown in the project asset's inspector. Saves from earlier versions use `arcweave_save_currentElement`, `arcweave_save_variables` and `arcweave_save_visits` until a player of their project moves them

### Import button is disabled?

**Problem:** Can't click "Import Project" button.

**Solution:**
- **From Json mode:** Drag a TextAsset (.json file) into the "Project Json File" field
- **From Web mode:** Fill in the Project Hash field, and the API Key field unless the key is in the `ARCWEAVE_API_KEY` environment variable. The API key is saved in `UserSettings`, so each developer enters their own.
- Ensure the JSON file is valid (open it in a text editor to verify it's not corrupted)

---

## License

The plugin is released under the MIT license. See the [LICENSE](LICENSE) file for details.

The plugin bundles the Arcscript interpreter and the ANTLR 4 runtime (BSD 3-Clause) and Full Serializer (MIT), which keep their own licenses. Their license texts are in [THIRD_PARTY_NOTICES.md](Assets/Arcweave/THIRD_PARTY_NOTICES.md), which is also included in the packages.
