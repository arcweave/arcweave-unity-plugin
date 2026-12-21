---
name: run-tests
description: Run this project's Unity tests through the Unity Pipeline CLI (unity command). Use whenever you need to run, list or check tests, or verify a C# change in this repository.
---

# Running tests

Tests run in the user's open Unity Editor through the `com.unity.pipeline` package and the
`unity` CLI. Always pass `--project-path .` from the repository root.

- Test assembly: `ArcweavePlugin.Editor.Tests` (EditMode), in `Assets/ArcweaveTests/Editor/`.
- Fixture names are `Arcweave.Tests.<FileName>`, e.g. `Arcweave.Tests.DoubleRoundTripTests`.
- `Packages/` and `ProjectSettings/` are gitignored, so a fresh clone has no package manifest. The
  project needs `com.unity.test-framework` (without it the test assembly isn't compiled),
  `com.unity.ugui` (used by `Assets/Arcweave/Demo/`) and `com.unity.pipeline`. If one is missing,
  ask the user before installing it.
- Use the open Editor by default, and ask the user to open the project if it's closed. Only if they
  prefer to keep it closed, or don't want the Pipeline package, use the `-batchmode` command in
  [Assets/ArcweaveTests/README.md](../../../Assets/ArcweaveTests/README.md). It needs the project
  closed in the Editor: ask the user to close it, never close it yourself.

## Steps

1. Check that the Editor answers:
   ```bash
   unity command --project-path . editor status
   ```
   - `status: ready` → continue.
   - "No Pipeline instance found" → run `unity pipeline editors --json` and find this
     project in `data.instances`. If your CLI version answers "unknown command 'editors'", run
     `unity pipeline list --json` instead.
     - Project not listed, or `isRunning: false` → ask the user to open it in Unity.
     - `hasPipelinePackage: false` → the package isn't installed. Ask the user before running
       `unity pipeline install --project-path .`: it changes `Packages/manifest.json`.
     - `hasPipelinePackage: true` but `pipelineServer.isReachable: false` → ask the user to click into the Unity Editor window so it
       reloads, then retry. Don't loop.
   - Still "compiling or reloading scripts" after about 2 minutes → ask the user to check Unity for an
     open dialog: one shown during startup isn't reported as `blocked_by_dialog`. Don't keep waiting.
   - `blocked_by_dialog` → tell the user which dialog is open; you can't dismiss it.
2. If you changed C# files, recompile first and wait:
   ```bash
   unity command --project-path . script recompile
   unity command --project-path . script recompile_status   # repeat until completed / up_to_date
   ```
   If it reports errors, fix them before running tests: a failed compile runs the old code.
3. Run the fixture for the code you changed first:
   ```bash
   unity command --project-path . --timeout 600 test run --mode editor --filter Arcweave.Tests.<Fixture>
   ```
4. Then run the whole EditMode suite and report only the totals and the failures:
   ```bash
   unity command --project-path . --timeout 600 test run --mode editor
   ```
   Keep `--timeout 600`: the default can be as short as 30 seconds, depending on the CLI and
   Pipeline versions.
   Don't paste the full table of passing tests into the reply.
5. Use `test list --mode editor` only when you need to find a test name; it prints every test.

## Report

State how many tests passed and failed, the fixture you ran first, and for each failure its name,
message and the relevant stack-trace line. If you couldn't run tests, say why.
