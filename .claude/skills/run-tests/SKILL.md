---
name: run-tests
description: Run this project's Unity tests through the Unity Pipeline CLI (unity command). Use whenever you need to run, list or check tests, or verify a C# change in this repository.
---

# Running tests

Tests run in the user's open Unity Editor through the `com.unity.pipeline` package and the
`unity` CLI. Always pass `--project-path .` from the repository root.

- Test assembly: `ArcweavePlugin.Editor.Tests` (EditMode), in `Assets/ArcweaveTests/Editor/`.
- Fixture names are `Arcweave.Tests.<FileName>`, e.g. `Arcweave.Tests.DoubleRoundTripTests`.

## Steps

1. Check that the Editor answers:
   ```bash
   unity command --project-path . editor status
   ```
   - `status: ready` → continue.
   - "No Pipeline instance found" → run `unity pipeline editors`.
     - `hasPipelinePackage: false` → the package isn't installed. Ask the user before running
       `unity pipeline install --project-path .`: it changes `Packages/manifest.json`.
     - Installed but not reachable → ask the user to click into the Unity Editor window so it
       reloads, then retry. Don't loop.
   - `blocked_by_dialog` → tell the user which dialog is open; you can't dismiss it.
2. If you changed C# files, recompile first and wait:
   ```bash
   unity command --project-path . script recompile
   unity command --project-path . script recompile_status   # repeat until completed / up_to_date
   ```
   If it reports errors, fix them before running tests: a failed compile runs the old code.
3. Run the fixture for the code you changed first:
   ```bash
   unity command --project-path . test run --mode editor --filter Arcweave.Tests.<Fixture>
   ```
4. Then run the whole EditMode suite and report only the totals and the failures:
   ```bash
   unity command --project-path . test run --mode editor
   ```
   Don't paste the full table of passing tests into the reply.
5. Use `test list --mode editor` only when you need to find a test name; it prints every test.

## Report

State how many tests passed and failed, the fixture you ran first, and for each failure its name,
message and the relevant stack-trace line. If you couldn't run tests, say why.
