# Releasing

Steps for publishing a new version of the plugin on GitHub and the Unity Asset Store.

## 1. Prepare the release

- [ ] Merge every pull request that should ship in this version.
- [ ] Run the full EditMode test suite on `main` (see [Assets/ArcweaveTests/README.md](Assets/ArcweaveTests/README.md)): no GitHub workflow runs Unity tests.
- [ ] Pick the version number following [Semantic Versioning](https://semver.org/): major for breaking changes, minor for new features or deprecations, patch for fixes only.
- [ ] Open a pull request titled `chore: release vX.Y.Z` that:
  - renames `## Unreleased` in `Changelog.md` to `## X.Y.Z`;
  - sets `Version` in [ArcweavePluginInfo.cs](Assets/Arcweave/Plugin/Runtime/ArcweavePluginInfo.cs) to `"X.Y.Z"`, and updates the example version in its `ClientHeaderValue` comment. The plugin sends this version to Arcweave's web API.

  The [Check version](.github/workflows/check-version.yml) workflow fails the pull request if the first `## ` section of `Changelog.md` is a version that differs from `ArcweavePluginInfo.Version`; it passes if `## Unreleased` was left un-renamed. Merge the pull request into `main` once it passes, then verify on an up-to-date `main` before tagging:

  ```sh
  git switch main && git pull
  bash .github/scripts/check-version.sh vX.Y.Z
  ```

## 2. Publish the GitHub release

- [ ] Finalize the release notes before publishing: the workflow posts the published release body to Slack once the packages are attached, and later edits are not re-sent.
- [ ] Create a release on [GitHub](https://github.com/arcweave/arcweave-unity-plugin/releases/new) with a new tag `vX.Y.Z` on `main`, titled `vX.Y.Z`, and click **Generate release notes**. Or run:

  ```sh
  gh release create vX.Y.Z --target main --title vX.Y.Z --generate-notes
  ```

- [ ] Leave **Set as the latest release** ticked for current-major releases on `main`. The website and the README link to the files of the latest release, so they would otherwise point to an older version.

  If you are releasing a fix for an older major version instead, prepare and merge the release pull request on that major's maintenance branch (which must include the release workflow and scripts), pass `--target <branch> --latest=false` (unticking **Set as the latest release**), and check the tagged `/releases/download/vX.Y.Z/...` URLs below rather than `/releases/latest/download/...`.

## 3. Check the downloads

Publishing the release runs the [Release packages](.github/workflows/release-packages.yml) workflow: the `package` job attaches `ArcweaveForUnity.unitypackage` and `ArcweaveForUnity.zip` to the release, and the `notify` job posts the release to Slack once `package` succeeds (if `SLACK_RELEASES_WEBHOOK_URL` is configured).

- [ ] Check that the [workflow run](https://github.com/arcweave/arcweave-unity-plugin/actions/workflows/release-packages.yml) succeeded, both files are on the release page, and the Slack post appeared.

  How to recover if the workflow failed:
  - **Only `notify` failed:** the packages are already attached and do not need to be re-uploaded; post the release notes to Slack manually or re-run the failed job.
  - **Temporary failure in `package`:** click **Re-run jobs**.
  - **Wrong tagged content** (wrong changelog/version, missing `.meta` file, or license mismatch): fix it on `main` and cut a new patch release (or delete and recreate the release and tag) rather than manually uploading mismatched packages.
  - **The workflow or build script needed a fix:** a re-run uses the files from the release tag, so merge the fix into `main` and build and upload from a machine with GNU `find` and `tar` (Linux, WSL, or Git Bash) instead, then post to Slack manually:

    ```sh
    git switch main && git pull && git fetch origin tag vX.Y.Z
    GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=core.autocrlf GIT_CONFIG_VALUE_0=false \
      bash .github/scripts/build-release-packages.sh vX.Y.Z dist && \
      gh release upload vX.Y.Z dist/ArcweaveForUnity.unitypackage dist/ArcweaveForUnity.zip --clobber
    ```

- [ ] Check that these links download the new files (for an older major release, replace `latest/download` with `download/vX.Y.Z`):
  - https://github.com/arcweave/arcweave-unity-plugin/releases/latest/download/ArcweaveForUnity.unitypackage
  - https://github.com/arcweave/arcweave-unity-plugin/releases/latest/download/ArcweaveForUnity.zip

## 4. Update the Asset Store package

Unity has no official way to upload to the Asset Store from CI, so this step is manual. Asset Store users don't get the new version until Unity approves and publishes it.

- [ ] Open the [Publisher Portal](https://publisher.unity.com), select **Arcweave for Unity** and select **Create a new draft to edit**.
- [ ] Use the oldest Unity version the plugin supports that meets Unity's Asset Store submission minimum (currently Unity 2022.3 LTS or newer): the Asset Store lists the Unity version you upload from as the package's original Unity version. Avoid downgrading a project previously opened in a newer Editor.
- [ ] Fetch and check out the release tag in a clone prepared for that Unity version (`Packages` — including `com.unity.ugui` for `Assets/Arcweave/Demo` — and `ProjectSettings` aren't committed, so a fresh clone needs them copied from another clone of the same Unity version first), then open it in Unity:

  ```sh
  git fetch origin tag vX.Y.Z && git checkout vX.Y.Z
  ```

- [ ] Install the [Asset Store Publishing Tools](https://assetstore.unity.com/packages/tools/utilities/asset-store-publishing-tools-115) from the Asset Store through **Window > Package Manager > My Assets** (or **Window > Package Management > Package Manager > My Assets** in Unity 6). The 12.0.0 version on Unity's GitHub doesn't compile in Unity 6000.5.
- [ ] Verify that `Assets/Arcweave` contains no uncommitted, untracked, or gitignored local files (such as `Assets/Arcweave/Demo/project.json*` or locally downloaded media). Unlike the GitHub build script, Unity's Uploader exports `Assets/Arcweave` directly from disk with no Git filtering. Run this after opening the project in Unity and move or remove anything it lists before validating or uploading:

  ```sh
  git status --short --ignored -- Assets/Arcweave
  ```

- [ ] Select **Tools > Asset Store > Validator**, validate the `Assets/Arcweave` folder and fix any reported issues. If a fix changes shipped files, merge it and cut a new patch release so GitHub and the Asset Store stay identical.
- [ ] Select **Tools > Asset Store > Uploader**, log in, select the new draft and upload the `Assets/Arcweave` folder with **Export and Upload**. Only `Assets/Arcweave` should be exported, not `Assets/ArcweaveTests`.
- [ ] In the Publisher Portal, set the version to `X.Y.Z`, paste the version's `Changelog.md` section as the release notes, check the supported Unity versions, save the draft, tick **Auto publish** (or publish manually once approved), and select **Submit**.
- [ ] Once Unity approves and publishes it, check that the [Asset Store page](https://assetstore.unity.com/packages/tools/integration/arcweave-for-unity-148326) shows the new version.
