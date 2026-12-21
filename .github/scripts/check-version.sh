#!/usr/bin/env bash
# Checks that ArcweavePluginInfo.Version matches the first version in Changelog.md.
#
# Usage: check-version.sh [TAG]
#   Without TAG (pull requests and pushes): an "Unreleased" first section passes, since nothing
#   is being released yet; a version as first section must match ArcweavePluginInfo.Version.
#   With TAG (releases): the first section must be a version, equal to TAG without its "v",
#   and to ArcweavePluginInfo.Version.
set -euo pipefail

tag="${1:-}"

# Unity has no version file, so the first "## " section of the changelog is the version.
section=$(sed -n '/^## /{ s/^##[[:space:]]*//; s/[[:space:]]*$//; p; q; }' Changelog.md)

if ! [[ "$section" =~ ^[0-9]+\.[0-9]+\.[0-9]+([-.][0-9A-Za-z.-]+)?$ ]]; then
  if [ -z "$tag" ] && [ "$section" = "Unreleased" ]; then
    echo "The first section of Changelog.md is Unreleased: nothing to check."
    exit 0
  fi
  echo "The first section of Changelog.md is \"$section\", which is not a version. Rename it to the release's version." >&2
  exit 1
fi

if [ -n "$tag" ] && [ "v$section" != "$tag" ]; then
  echo "The first section of Changelog.md is $section, but the release is $tag" >&2
  exit 1
fi

# The plugin sends this version to Arcweave's web API
code=$(sed -n 's/.*const string Version = "\([^"]*\)".*/\1/p' Assets/Arcweave/Plugin/Runtime/ArcweavePluginInfo.cs)
if [ "$code" != "$section" ]; then
  echo "ArcweavePluginInfo.Version is \"$code\", but the first version in Changelog.md is $section. Update the constant in Assets/Arcweave/Plugin/Runtime/ArcweavePluginInfo.cs." >&2
  exit 1
fi

echo "Changelog.md and ArcweavePluginInfo.Version are both $section."
