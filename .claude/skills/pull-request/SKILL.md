---
name: pull-request
description: Title format and steps for opening or renaming a pull request in this repository. Use whenever you create a pull request (gh pr create), change a PR title, or create a branch meant for a PR.
---

# Opening pull requests

## Title: `type: topic`

Every PR title has the form `type: topic`.

| Type | Use for |
|---|---|
| `feat` | A new feature or user-visible capability |
| `fix` | A bug fix |
| `docs` | Documentation only (README, Changelog, docs, code comments) |
| `chore` | Releases, version bumps, maintenance, dependency or tooling changes |
| `ci` | GitHub Actions and release pipeline changes |
| `refactor` | Code restructuring with no behavior change |
| `test` | Adding or fixing tests only |
| `perf` | Performance improvements |

Rules for the topic:

- Lowercase type, then `: `, then the topic. No brackets or dashes (`[FIX] - ...` is wrong).
- Start the topic with a verb in the imperative or a short noun phrase, lowercase:
  `fix: handle omitted lists in project import`.
- Describe the effect for users of the plugin, not the implementation detail.
- Keep it under about 72 characters. Put ticket ids at the end in parentheses: `(AR-3281)`.
- If a change mixes types, use the type of the main change.

Examples from this repository:

- `feat: add Inputs to elements, branches and jumpers`
- `fix: serialize double variables with G17 to round-trip exactly`
- `docs: add a release checklist`
- `chore: release v4.0.0`
- `ci: attach Unity packages to published releases`

## Branch: `type/short-slug`

Name the branch with the same type: `fix/string-audio-delay`, `feat/element-inputs`.
Never open a PR from `main`. Create the branch first.

## Body

```markdown
## Summary
- What changed and why, in 1–3 bullets.

## Testing
- Which tests were run (EditMode/PlayMode) and their result, or why none were.
```

Add a `Changelog.md` entry when the change is user-visible (`feat`, `fix`, `perf`). Put it under
`## Unreleased`, at the top of the file; add that section if it's missing. Before a release is
published, `## Unreleased` must be renamed to the release version (for example `## 4.0.2`):
`release-packages.yml` fails if the first section doesn't match the release tag.

## Steps

Do only what was asked. Only opening a PR pushes commits.

### Create a branch

1. Create it locally: `git switch -c type/short-slug`. Don't push it or open a PR.

### Rename an existing PR

1. Run `gh pr edit <number> --title "type: topic"`. Don't push: the title is changed on GitHub, so
   local commits aren't needed.

### Open a PR

1. Check that the branch follows `type/short-slug`.
2. Check that no open PR exists for the branch: `gh pr view --json number,state,title,url`. Only
   `"state": "OPEN"` counts: for a reused branch name the command can return an old merged or
   closed PR, which you ignore. If an open one exists, report it instead of opening another.
3. Run `git fetch origin main` so `origin/main` is current, then show the user the commits that
   will be published (`git log --oneline origin/main..HEAD`). Wait for the user to confirm, unless
   they already said to push without asking, then push: `git push -u origin <branch>`.
4. Open it: `gh pr create --base main --title "type: topic" --body-file <file>`.
5. Report the PR URL.
