# Git workflow

## Commits

- English, an imperative title, and a body that explains why.
- End the body with `Part of paolosalvatori/ServiceBusExplorer#440.`
- No `Co-authored-by` trailer, for any tool.
- In PowerShell, write the message to a temporary UTF-8 file (no BOM, LF) and use `git commit -F`.
- One fix per commit. Each finding from the user's diff review gets its own commit.
- Commit locally. Push only when the user approves that push.

## Where changes go

- Product changes: new commits on the layer branch (`440-1-foundation` today). A layer branch changes no fork-only file.
- Tool instruction files (`.claude/`, `.github/copilot-instructions.md`, `.github/instructions/csharp.instructions.md`): commit on `fork-tooling` through a temporary worktree, then rebase the layer branch onto it:
  1. `git worktree add $env:TEMP\sbe-fork-tooling fork-tooling`, edit and commit there, then `git worktree remove $env:TEMP\sbe-fork-tooling`.
  2. On the layer branch: `git rebase fork-tooling`. The branches share no changed files.
  3. After the user approves: `git push origin fork-tooling`, then `git push --force-with-lease=<branch>:<previous remote hash> origin <branch>`.
- Status notes (`HANDOVER.md`, `high-dpi-status.md`, `high-dpi-plan.md`) are not in the repository. They live in `E:\Repos\ServiceBusExplorer-notes\`. Edit them in place when something is found, fixed or decided; they need no commit, rebase or push. Never add them to a branch again.
- The 2024 branches (`high-dpi-commits`, `first-set-changes`, `second-set-changes`) are source material. Re-apply their intent on the current code; never cherry-pick them.

## Upstream

- Never push to `upstream`, and never open a PR, comment on an issue, or mention a maintainer without the user's approval of that specific action.
- One upstream PR at a time; wait for its merge before the next layer.
- An upstream PR branch starts from a fresh `upstream/main` and contains product commits only, consolidated into a few reviewable ones. No fork-only file goes in.
- In the PR description, state which forms and monitors were verified and which were not.
