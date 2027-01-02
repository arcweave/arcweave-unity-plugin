# Changelog

All notable changes to this project will be documented in this file.

## Unreleased

### Added

- Web imports now send an `X-Arcweave-Client` header with the plugin version and Unity version, for example `unity-plugin/4.0.1 (Unity 6000.0.1f1)`, on the project json request and on every media file download. It contains nothing about the project or the user. Added `ArcweavePluginInfo.Version`, which must match the first version in this changelog.
- Added a **Rich Text Target** setting to the project asset inspector, also available as `ArcweaveProjectAsset.RichTextTarget` and `Project.RichTextTarget`. Set it to **TextMeshPro / UI Toolkit** to convert Arcweave underline and strikethrough to `<u>` and `<s>` in element content, connection labels, path text and rich text attributes. The default, **Legacy Text (uGUI Text, IMGUI)**, keeps the previous output, since legacy `Text` and IMGUI show these tags literally. The Project Viewer always uses legacy text.
- Added `Utils.CleanString(string, RichTextTarget)`. `Utils.CleanString(string)` still converts for legacy text.

### Changed

- Rich text written with `<b>` and `<i>`, as in older content and REST API input, is now kept as bold and italic instead of being removed.
- With **TextMeshPro / UI Toolkit**, a `<` typed by the writer is wrapped in `<noparse>` so it shows as text instead of starting a tag.
- Text such as `{bold}` or `{code}` in content is no longer turned into formatting.

### Deprecated

- Deprecated `ArcweaveSaveHandler.SAVE_KEY` and `ArcweaveSaveHandler`'s `HandleSaveRequest()`, `HandleLoadRequest()`, `ResetSave()` and `HasSave()` without a save key. They use the old key shared by every project, which `ArcweavePlayer` no longer saves under, so code that calls them directly no longer sees or clears the player's saves. Use the player's `RequestSave()`, `RequestLoad()`, `HasSave()` and `ResetSave()`: the first three also move a save made by an earlier version first, and `ResetSave()` also deletes it. The already deprecated `ArcweavePlayer.SAVE_KEY` now recommends `SaveKey`.

### Fixed

- Fixed `GetOptions()` changing the story state. Listing an element's options runs its connection labels and branch conditions, and their changes were undone by saving and loading every variable as JSON for each output. A script that threw left its changes in place, and `resetVisits()` in a label or condition reset every visit count. Each output is now resolved from the same starting state, and variable values and visit counts are put back in memory after it, even when a script throws. `GetOptions()` on an element without outputs no longer needs `Project.Initialize()` to have run.
- Fixed variables holding a value of the wrong type after an Arcscript assignment, for example `5` (an integer) in a float variable, or `n / 2` (always a double) in an integer variable. `round()` and `roll()` threw on such values. `SetVariableById` and `SetVariable` now convert values to the variable's declared type, as saving and loading did. A value with no exact conversion, such as `2.5` for an integer variable, is kept unchanged, and `SaveVariables` now saves it with its own type, so `LoadVariables` restores it instead of throwing a `FormatException`. `round()` now also accepts integers, and `roll()` accepts floats without a fractional part, such as `4 / 2`.
- Fixed the demo `ArcweavePlayer` sharing one save between every project. A player of another project found that save, could not find its element, and deleted it. Each project asset now has its own save, under a key made from its new **Save Id** (`ArcweaveProjectAsset.SaveId`, shown in its inspector): see `ArcweavePlayer.SaveKey` and `ArcweaveSaveHandler.SaveKeyFor()`. The editor sets the id to the asset's GUID before entering Play mode and before a build, so renaming or moving the asset keeps its save, and a duplicated asset gets its own id. Assets that should share a save, such as one per language of a project, can be given the same id, typed or pasted from another asset's Save Id, which is then kept. `ArcweaveSaveHandler`'s methods have overloads that take the save key, and `MoveSave()` was added. A save made by an earlier version is moved to its project's key the first time a player of that project looks for it after the project is imported, so it still loads, and a reset also deletes it if it belongs to this project or is incomplete. A reset before the project is imported keeps it, since it may belong to another project, and the same player deletes it after the import if it belongs to this one, so restarting doesn't resume it. `RequestLoad()` no longer deletes the save when the project isn't imported yet. The editor's **Reset Save File** now resets every selected player.
- Fixed failed imports with `ImportProject()` logging only the error message. The error now also contains the exception's type, its stack trace and any inner exceptions, so it shows where the import failed.
- Improved performance of `LoadVariables`: it looks up variables by id in a dictionary built once per load instead of searching every variable for each saved one, so loading a save no longer takes time proportional to the square of the number of variables.
- Fixed importing projects with `null` values. For example, `children: null` made a board or component be skipped as if it were a folder, and a `null` cover or attribute field threw a `NullReferenceException`. `null` values are now treated like missing ones, missing top-level collections other than `boards` are treated as empty (non-Arcweave JSON without a `boards` object still fails import and keeps the previous project), and missing coordinates, variable values and numeric or boolean attributes default to 0, `false` or empty string.
- Fixed a `NullReferenceException` when a cover uses an asset that is not in the project's assets. The cover falls back to `assets.cover.url` when present or is skipped with a warning, and incomplete web re-imports keep previously downloaded media files instead of deleting them.
- Fixed importing projects that reference items that are not in the project, for example when an export leaves out some boards. These references are now skipped with a warning, reported once per missing item, instead of failing the import, the story or the Project Viewer later. Connections and jumpers that lead to an item that is not on an imported board now lead nowhere. Connections that lead nowhere are no longer offered as options, and branches without an if condition use their remaining conditions.

- Fixed double variables losing precision when saved and loaded. `SaveVariables` wrote them with 15 significant digits on Unity's runtimes, so a value such as `0.1 + 0.2` came back as `0.3`, and an Arcscript condition like `x == 0.1 + 0.2` could take a different branch. This happened on every `SaveVariables`/`LoadVariables` round trip, including snapshot saves, and on every `GetOptions()` call. Doubles are now written with 17 significant digits, which round-trips every value. Existing saves still load, but digits already lost can't be recovered. Double values saved in `ArcweaveProjectAsset` files also use 17 digits, so the asset may show changes in version control the next time Unity saves it.
- Fixed the demo `ArcweavePlayer` ignoring the save of a project asset assigned to `aw` after another one was played. `PlayProject()` treated it as a restart, so the project began from its starting element, and with **Auto Save Always** the first element's autosave overwrote the project's save. It now resumes the save, like a first start. To start a project assigned to `aw` from the beginning, call `RestartProject()`, which also clears its save. Calling `PlayProject()` again on the same asset still restarts it, also after a re-import. A project started again after `ResetVariables()` was called with nothing assigned to `aw` no longer keeps its old variables or ignores its save.

## 4.0.1

### Added

- Added third-party notices to the `.unitypackage` and the `.zip`, in `Assets/Arcweave/THIRD_PARTY_NOTICES.md`. They include the license texts of the bundled Arcscript interpreter, ANTLR 4 runtime (`Antlr4.Runtime.Standard.dll` 4.13.1) and Full Serializer.

### Fixed

- Fixed Arcscript's `resetAll()` without arguments throwing a `NullReferenceException`. It now resets every variable, as `resetAll(x)` resets every variable except `x`. Ported from arcweave/arcscript-interpreters.
- Fixed importing a project without a starting element, or whose starting element is not in the project, throwing a `NullReferenceException`. A starting element that is not on any imported board (for example, in an export that leaves out its board) is treated the same way, instead of importing and then failing when the story starts. The project now imports with a warning and a `null` `StartingElement`, so `IsImported` is false, and the demo `ArcweavePlayer` imports it again and then reports that the project has no starting element. Setting `Project.StartingElement` to `null` no longer throws, and the Project Viewer window no longer throws for a project without a starting element, without boards, or whose first board is empty.

## 4.0.0

### Breaking changes

See [Upgrading from 3.x](README.md#upgrading-from-3x) for what to check after upgrading.

- Saves made with the v3.x demo player are not compatible with the new save system and are not migrated. The new save handler requires a visit-count entry in addition to the saved element and variables, so it does not recognize older saves; a new playthrough is required.
- Saving and loading with the demo `ArcweavePlayer` now need an `ArcweaveSaveHandler` assigned to its **Save Handler** field. Without one, `RequestSave()`/`RequestLoad()` and the obsolete `Save()`/`Load()` wrappers only log a warning and do nothing. In 3.x, `Save()` and `Load()` wrote and read PlayerPrefs directly, so an upgraded scene without a handler still compiles but its save and load operations stop working.
- `ArcweavePlayer` now runs the element's content script (`RunContentScript()`) itself, before raising `onElementEnter`. A custom UI that still calls `e.RunContentScript()` in its `onElementEnter` handler, as the 3.x demo UI and README did, runs every script twice (for example `gold = gold + 10` adds 20). Remove that call and only read `RuntimeContent`.
- The web import API key is no longer saved in `ArcweaveProjectAsset`, so it isn't committed to version control or included in builds. The inspector saves it in `UserSettings/ArcweaveSettings.json` for the current user only, so each developer enters their own key. Existing assets keep importing with the key saved in them, with a warning, until it is moved (see Deprecated). Web imports in a build no longer find a key unless it is passed to `ImportProjectAsync(apiKey)` or is still saved in the asset.
- `ArcweaveProjectAsset.FetchProjectJson()`, the protected method subclasses override to replace the download of the project json, is now `FetchProjectJson(string apiKey)` and receives the API key of the import. Subclasses that override it must add the parameter.

### Added

- Added `ArcweaveUserSettings` (editor only), which saves the API key in `UserSettings/ArcweaveSettings.json`. In the editor, imports that are not passed a key use the key in the user settings, then the `ARCWEAVE_API_KEY` environment variable, then a key saved in the asset by an older version.
- Added a **Move Key to User Settings** button to the inspector of project assets that still contain an API key, whatever their import source, and a warning when building while any project asset contains one. When a key is already in the user settings or `ARCWEAVE_API_KEY`, the button is **Remove Key from Asset** and keeps that key.
- Added `ArcweaveProjectAsset.ImportProjectAsync(string apiKey)` and `EnsureImportedAsync(string apiKey)`. A web import uses the passed API key to download the project and its media instead of the one saved in the asset, and never saves it, so the key can come from an environment variable or a secrets manager, for example on a build server.
- Added `Inputs` to `Element`, `Branch` and `Jumper`: the connections that end at them, ordered by board and then by their source's outputs. They are the same `Connection` objects as in their source's `Outputs`, so `input.Source` is the element or branch condition the connection starts from. Inputs are not serialized: they are linked when the project is made and when it is initialized, so existing project assets have them without reimporting. After changing outputs or connection targets from code, call `Project.LinkInputs()` to update them.

### Changed

- Media downloaded from web is now named after its Arcweave asset (for example, `<Project Asset Name> Media/monsignor.jpeg`) instead of its asset id. Names are made safe on every platform and shortened to 100 characters (and 200 UTF-8 bytes) before the extension, and assets with the same name get a number. A file keeps its name once downloaded: renaming or moving the asset in Arcweave updates the same file, so references to it keep working. Media downloaded with 3.1.0 is renamed once, on the next import, keeping its GUID, so references to it in scenes and prefabs keep working.
- Saves capture variables and visit counts from when the current element was entered, before its content script runs. Changes made by game code while the element is on screen are not included in a save made at that point.

### Deprecated

- Deprecated `ArcweaveProjectAsset.userAPIKey`. It is still serialized and used as the last fallback so existing assets keep importing. Move the key out of the asset with the inspector's **Move Key to User Settings** button, and revoke the key in Arcweave if the asset was committed or built with it.
- Deprecated `ArcweavePlayer.Save()`, `ArcweavePlayer.Load()` and `ArcweavePlayer.SAVE_KEY` in favor of `RequestSave()`, `RequestLoad()` and `ArcweaveSaveHandler.SAVE_KEY`. They remain as wrappers and need an `ArcweaveSaveHandler` like the new methods.

### Fixed

- Fixed importing projects whose element audio has a `delay` written as a string, such as The Castle template (`"delay": "1200"`), which failed with `Unable to cast <"1200"> (with type = System.String) to type System.Int64`. Audio delays and volumes are now read from numbers and numeric strings; other values are reported and replaced by the default instead of failing the import.
- Fixed a `NullReferenceException` in the demo's `ArcweavePlayer.Save()` when saving after the project finished. Added `ArcweavePlayer.CanSave`, and the demo UI no longer shows **Load** when there was nothing to save.

## 3.1.0

### Added

- Added `ArcweaveProjectAsset.ImportProjectAsync()`, `EnsureImportedAsync()`, `IsImported` and `IsImporting`. Concurrent imports of the same asset share a single download and parse.
- Added `ArcweavePlayer.PlayProjectAsync()`. Overlapping calls, including calls made from the player's own event handlers or import callbacks, share one pending start, so the project only starts once.
- Added optional media downloads for web imports in the Unity Editor. With the new **Download Media** inspector toggle enabled, importing from web downloads the cover images and audio the project uses through Arcweave's web API into a `<Project Asset Name> Media` folder and links them to the project, so they don't need to be copied into a `Resources` folder. The toggle is disabled by default, including for existing project assets, so projects only rely on media downloaded from Arcweave when you enable it.
- Added `Cover.assetId`, `Cover.downloadedImage`, and `AudioAsset.downloadedClip`.
- GitHub releases now include `ArcweaveForUnity.unitypackage` and `ArcweaveForUnity.zip`, which contain only the plugin, its demo and its license.

### Changed

- `ArcweavePlayer.PlayProject()` now imports the project first when the asset has not been imported yet.
- `Cover.ResolveImage()` and `AudioAsset.TryGetAudioClip()` return the downloaded media when available and fall back to `Resources.Load<T>()` otherwise. With **Download Media** enabled, downloaded media takes priority over files with the same name in a `Resources` folder.
- Renamed the project-level variable list to `Project.GlobalVariables` to distinguish it from board and component variables. Use `GetAllVariables()` to enumerate every scope.
- Preserved global variables in previously imported Unity assets when migrating the serialized property name.

### Deprecated

- Deprecated `Project.Variables` in favor of `Project.GlobalVariables`, retaining it as an alias to the same list. The `IProject.Variables` contract remains compatible with existing callers and implementations.

### Fixed

- Fixed a `NullReferenceException` when importing projects whose elements, boards, components, or branches omit empty lists (for example, an ending element with no `outputs` or an element without `components`). Missing or `null` lists are now treated as empty.
- Fixed `ImportProject` never calling `onError` when the import source is not configured or the json fails to parse, which could leave the inspector stuck on "Importing Project...". The inspector now also refreshes as soon as an import finishes.

## 3.0.0

### Added

- Added attribute-backed board and component variable support through container `CustomId` scopes and the shared `IHasVariables` interface.
- Added boolean, integer, float, and plain-string attribute value support.
- Added variable identity metadata via `Variable.Id` and `Variable.Parent` so runtime updates and saved state can resolve variables unambiguously.
- Added `Project.SetVariable(string name, string scope, object value)` for setting board- or component-scoped variables from code.
- Added `ArcweavePlugin.asmdef` to give the plugin its own Unity assembly definition.

### Changed

- Updated `Project.GetVariable` to accept an optional board or component scope.
- Updated variable reset and save/load flows to include global, board-scoped, and component-scoped variables.
- Updated Arcscript parsing and runtime resolution to support scoped variable references in the form `containerCustomId.variableName`.
- Updated the JSON importer to create scoped variables from eligible board and component attributes while retaining legacy board-variable imports.
- Updated internal Arcscript state mutation to resolve variables by Arcweave variable id instead of by name.
- Updated imported float variables to use `double` consistently across parsing, evaluation, and state restoration.

### Deprecated

- Deprecated legacy `Board` constructors that do not accept a `customId`. Use the overloads that include `customId` so board-scoped variables can resolve correctly.
- Deprecated legacy `Variable` constructors that do not accept an explicit Arcweave variable id. Use the id-aware overloads so runtime state and save/load remain stable.

### Fixed

- Fixed interpreter results so Arcscript conditions are identified correctly.
- Fixed the project viewer to use Unity's `EntityId` APIs on Unity 6000.5 and newer while retaining compatibility with earlier editor versions.
- Fixed runtime application of Arcscript variable changes for board-scoped variables.
- Fixed variable save/load restoration to target variables by id rather than by name.
- Fixed `resetAll` to include scoped variables and exclude variables by stable ID rather than by name.
- Fixed Unity variable deserialization so current and default values remain distinct.
