# Handover: High DPI work on the Service Bus Explorer fork

Last updated: 2026-12-26 (end of day, by Claude Code). GitHub Copilot CLI wrote this file for Claude Code, which took over the work on 2026-12-26. Read it first, then the files listed in "Where the details are".

## State at the end of 2026-12-26 (read this first)

Claude Code took over on 2026-12-26. This section is newer than the rest of the file; where they disagree, this section and `high-dpi-status.md` are right.

- **Upstream sync:** the fork's `main` equals `upstream/main` (`318b460`). Upstream added a theme layer (dark mode, `ThemedForm`, `UIHelpers/Theming/`), moved to `src/ServiceBusExplorer.slnx`, and now has 588 unit tests.
- **Branches:** `fork-tooling` is rebased onto the new `main`. `440-1-foundation` is `fork-tooling` plus eight consolidated product commits (93 files); the 50 earlier commits are in the local branch `backup/440-1-foundation-pre-upstream` until the user's visual recheck passes. Details and the mapping from old to new commit titles: `high-dpi-status.md`, "Upstream sync and consolidation (2026-12-26)".
- **Fixed today:** the Delete dialog's deletion check (root cause 18) and MainForm's start position (root cause 19). The user's check of the six PR1 dialogs passed.
- **Decided today:** Windows 10 is the minimum, with no fallback; `MessageForm`, `ContainerForm` and the Event Grid screens are not tested in PR1 (Event Grid goes to layer 2); the `CheckBoxComboBox` list is a known issue; status files are updated at the end of a session.
- **Next:** the user's visual recheck of the merged build, the user's diff review of the eight commits, the tests on the ThinkPad P16 (250%) and the Surface Pro 8 (125%), then `pr/440-1-foundation`, the PR description and the comment on #440. See "What remains before PR1" in `high-dpi-status.md`.
- **Tools:** Claude's own probe is in `C:\Users\Jorge\.claude\dpi-probe\` (see "Claude's dialog probe (2026-12-26)" in `high-dpi-status.md`). Claude Code reads `.claude/CLAUDE.md` and `.claude/rules/`.
- **Counts now:** 30 forms on `DpiAwareForm`, 43 `DpiAwareContextMenuStrip` instances.

## The project

- **Service Bus Explorer** is a Windows Forms desktop app for managing Azure Service Bus namespaces: queues, topics, subscriptions, rules, relays, event hubs, notification hubs, and Event Grid. C# 8; the app and the tests target .NET Framework 4.8, the shared .NET Framework libraries 4.7.2, and the other libraries .NET Standard 2.0. Windows only.
- **Upstream:** https://github.com/paolosalvatori/ServiceBusExplorer. The maintainers following the High DPI work are @ErikMogensen and @SeanFeldman.
- **Fork:** https://github.com/jmoralesv/ServiceBusExplorer, owned by @jmoralesv (the user). Local clone: `E:\Repos\ServiceBusExplorer`.
- **Goal:** High DPI support, upstream issue paolosalvatori/ServiceBusExplorer#440 ("Support High DPI Scaling"). On high-DPI monitors the app shows blurry text and misplaced controls.
- **History:** the user's first attempt, paolosalvatori/ServiceBusExplorer#797 (branch `first-set-changes`), was merged on 2024-07-30 and reverted on 2024-11-17 by paolosalvatori/ServiceBusExplorer#807, because text became blurry at 100% scale. On 2026-08-30 the user closed the outdated follow-up paolosalvatori/ServiceBusExplorer#800 (branch `second-set-changes`), asked the maintainers on #440 which monitors they test with, and restarted with a new approach: small stacked layers, each verified on real monitors and submitted upstream as one PR at a time, waiting for each merge.

## Repositories and branches

Remotes: `origin` = `git@github.com:jmoralesv/ServiceBusExplorer.git`, `upstream` = `https://github.com/paolosalvatori/ServiceBusExplorer.git`.

| Branch | What it is |
|---|---|
| `fork-tooling` | Fork-only documentation: `.github/copilot-instructions.md`, `.github/instructions/*.md`, and this file. Based on `main` at `90b3f29` (2026-07-17). Pushed to origin; never submitted upstream. |
| `440-1-foundation` | Layer 1, the candidate for the first upstream PR: eight consolidated product commits on top of `fork-tooling` (since 2026-12-26; 50 commits before). It changes no `.github` or `.claude` file. Pushed to origin. |
| `main` | Local `main` is still at the base `90b3f29`; `origin/main` is at `3d0afb6` (2026-10-08). `upstream/main` (`a10ea77`, 2026-12-02) is 266 commits ahead of the base. |
| `high-dpi-commits` | The 2024 work (52 commits), mapped to the nine layers in `high-dpi-status.md` ("Layer plan"). Source material only: re-apply its intent on the current code, never cherry-pick it blindly. |
| `first-set-changes`, `second-set-changes` | The branches of PR #797 and PR #800. Historical. |
| `backup/440-1-foundation-pre-upstream` | Local backup of the 50 commits before the consolidation on 2026-12-26. Delete it after the user's visual recheck of the merged build. |

Fork issues #1 to #9 track the nine layers (labels `high-dpi` and `pr-1` to `pr-9`); all are open. The `gh stack` extension (github/gh-stack v0.1.1) is installed, but the stack is kept by hand: product fixes are new commits on `440-1-foundation`, and docs changes go to `fork-tooling`:

1. `git worktree add $env:TEMP\sbe-fork-tooling fork-tooling`, edit the `.github` files there, commit, then `git worktree remove $env:TEMP\sbe-fork-tooling`.
2. In the main checkout, on `440-1-foundation`: `git rebase fork-tooling`. The branches share no changed files, so there are no conflicts.
3. Only after the user approves: `git push origin fork-tooling`, then `git push --force-with-lease=440-1-foundation:<previous remote hash> origin 440-1-foundation`.

## Build, test and run

From the repository root, in PowerShell:

```powershell
dotnet restore src\ServiceBusExplorer.slnx
dotnet build src\ServiceBusExplorer\ServiceBusExplorer.csproj -c Release --no-restore -v q -nologo
$env:FILE_VERSION = '1.0.0.1'; dotnet test src\ServiceBusExplorer.Tests\ServiceBusExplorer.Tests.csproj -c Release --no-restore
.\src\ServiceBusExplorer\bin\Release\ServiceBusExplorer.exe
```

- `TreatWarningsAsErrors` is on; the only warning is the benign MSB3884 ruleset warning.
- Release test runs need `FILE_VERSION`, because `FileVersionShould` throws without it. All 588 tests pass on `440-1-foundation` (some of upstream's tests open real windows and can leave error dialogs open; warn the user before a run). None of them covers DPI; DPI is verified visually and with the probe below.
- Don't use `dotnet run`: build, then start the exe, and close the app before rebuilding.
- The product version embeds the last commit's hash at build time (for example `1.4.2+a54a4e3…`), so it does not show uncommitted changes. Because its version is lower than the latest release, a development build shows a "New Version … is available" link at the top right of the main window.
- The solution file is `src\ServiceBusExplorer.slnx` since the upstream sync on 2026-12-26.

## Application layout

```
src/
├── ServiceBusExplorer/          WinForms app (net48)
│   ├── Forms/                   MainForm, ConnectForm, EventGridConnectForm, ContainerForm, MessageForm, OptionForm, and the dialogs (28 forms)
│   ├── Controls/                Handle*Control (entity editors), Test*Control (send/receive tests), ListenerControl, DashboardControl, DpiAwareContextMenuStrip
│   ├── UIHelpers/               Grouper, HeaderPanel, TabControlHelper, ListViewHelper, NativeMethods, DpiAwareHelper, ...
│   ├── Helpers/                 Non-UI helpers (GitHubReleaseProvider, ...)
│   ├── App.config               DPI settings (see below)
│   └── app.manifest             Supported operating systems only
├── ServiceBusExplorer.Tests/    xUnit and FluentAssertions (net48)
├── Common/, NotificationHubs/   net472 libraries
└── ServiceBus/, EventHubs/, Relay/, Utilities/, EventGridExplorerLibrary/   netstandard2.0 libraries
```

MainForm has a menu bar (File, Edit, Actions, View, Help), the namespace tree (`serviceBusTreeView`) with its filter box on the left, two tabs on the right, and a log panel (`lstLog`) below. The tabs are Dashboard (`dashboardControl`, a grid of entity message counts) and Explorer (`panelMain`, which shows the `Handle*Control` of the selected entity). Each tree node type has its own context menu, such as `queueContextMenuStrip`.

High DPI building blocks that PR1 adds or changes:

| Piece | Role |
|---|---|
| `App.config`, `System.Windows.Forms.ApplicationConfigurationSection` | `DpiAwareness=PerMonitorV2`, `EnableWindowsFormsHighDpiAutoResizing=true`, and `AnchorLayout.DisableHighDpiImprovements=true`. WinForms ignores these keys in `appSettings`. |
| All designers | `AutoScaleMode.Dpi` with `AutoScaleDimensions = 96F, 96F`, except six Event Grid designers stored at `144F, 144F` (watchlist in `high-dpi-status.md`). |
| `Forms/DpiAwareForm.cs` | Base class of all 28 forms. It replays the DPI change Windows does not send when a form is created on a monitor whose DPI differs from the system DPI, handles `OnDpiChanged` (it sets `AutoScaleDimensions` to the old DPI before calling base), defers activation during the replay, and provides `OnDpiScaleChanged()` and `ScaleTreeViewItemHeight()`. |
| `UIHelpers/DpiAwareHelper.cs` | Shared DPI math: `SystemDpi`, `GetCurrentDpi`, `GetMonitorDpi`, `ScaleToCurrentDpi`, `ScaleBetweenDpi`, `ScaleFontSizeForCurrentDpi`, `ScaleBitmapToCurrentDpi`, and `AttachMenuCheckMarkScaling` (the menu check mark workaround). |
| `Controls/DpiAwareContextMenuStrip.cs` | Required type for every context menu (42 today). The designer adds a plain `ContextMenuStrip`; change the type in the `.Designer.cs` file. |
| `UIHelpers/NativeMethods.cs` | P/Invokes, including `GetDpiForWindow`, `AdjustWindowRectExForDpi`, `MonitorFromRect`, and `GetDpiForMonitor`. |
| HeaderPanel, Grouper, TabControlHelper, DashboardControl, MainForm, ConnectForm, EventGridConnectForm | Custom-painted or hand-laid-out UI that recomputes its metrics at the current DPI. |

`high-dpi-status.md` explains the mechanism and the 17 root causes found so far, with evidence. Read "Root causes already found (do not rediscover)" before you change DPI code.

## What has been done

| When | What |
|---|---|
| 2026-08-30 | The user resumed the work (see "History"). The maintainers' monitors are in the test matrix in `copilot-instructions.md`. |
| 2026-09-07 | Plan, `fork-tooling` with the Copilot instructions, and the nine fork issues. |
| 2026-09-08 to 09-20 | Test rounds 1 to 7 compared `system` and PerMonitorV2 awareness on the monitor matrix. Decision: PerMonitorV2 with `AutoScaleMode.Dpi`; system awareness stretches bitmaps on monitors with another scale, which was the blur behind #807. The app and the tests moved to .NET Framework 4.8 for its per-monitor ToolStrip support. |
| 2026-09-20 to 10-25 | `440-1-foundation` rebuilt, test rounds 8 to 25: `DpiAwareForm` and its startup DPI replay, TreeView row heights, fonts, Dashboard, and menus (custom menu sizing was later dropped for the native layout). |
| 2026-10-25 to 11-01 | Event Grid Connect dialog reworked and verified. |
| 2026-12-17 | DPI helpers moved from `DpiAwareForm` to `DpiAwareHelper`; watchlist of the 144-DPI designers; branch rebased. |
| 2026-12-25 | Automated probe review of MainForm and 15 dialogs on both monitors against GA 6.3.1, with six fixes (root causes 8 to 14). The user's short human check passed except for the View menu. |
| 2026-12-26 | Menu check mark workaround (root cause 16), context menu DPI fix (root cause 17), and follow-up fixes for an empty band in View, taller View rows, and a context menu without a shadow. The user's recheck passed. |

## How the fixes were verified

1. **Manual test rounds 1 to 25** (2026-09-08 to 2026-10-25): the user ran each build on the monitor matrix and shared screenshots, which are in `D:\Jorge\OneDrive\Pictures\Screenshots\`. The results per round are in `high-dpi-plan.md` and `high-dpi-status.md`.
2. **Event Grid Connect dialog captures** (2026-11-01): `eventgrid-*.png` and `eventgrid-*.txt` in the session folder (below) show the dialog before and after the fix, launched on each of the three monitors, moved between them, and moved back.
3. **The DPI probe** (from 2026-12-25), described in the next section.
4. **Human checks by the user** on the 100% laptop and a 4K monitor: the short check on 2026-12-25 (Options tabs, focus in Rename, Connect, 150%→100%→150% moves, View menu) and the menu rechecks on 2026-12-26. Still pending: six dialogs (see "Open items").
5. **GA reference:** GA 6.3.1 from Chocolatey, `C:\ProgramData\chocolatey\lib\servicebusexplorer\tools\ServiceBusExplorer.exe` (32-bit, DPI-unaware). Compare against it at 100%. Before you compare fonts, check `logFontSize` and `treeViewFontSize` in `C:\Users\Jorge\AppData\Roaming\Service Bus Explorer\UserSettings.config`: the user had both at 12, which makes the log and the tree larger than GA's defaults, and that is not a DPI bug.

The user's machine: the ThinkPad P73 laptop at 100% (1920×1080, `DISPLAY1`, at X=-5760) and two 4K monitors at 150% (`DISPLAY2` at X=-3840, and `DISPLAY3` at X=0, the primary). The system DPI is 144, so every form created on the laptop starts at 150% and must be corrected (the startup replay).

### The DPI probe

- **Folder:** `C:\Users\Jorge\.copilot\session-state\16db0624-7e5b-44b5-a06e-a3910d85354d\files\dpi-probe\`. It is in the Copilot CLI session folder, outside the repository; copy the sources somewhere durable if that folder could be cleaned up. Run outputs make up most of its 162 MB.
- **What it does:** a small WinForms program that loads the Release `ServiceBusExplorer.exe` into its own PerMonitorV2 process. Through reflection, it creates MainForm and the dialogs with sample arguments, places them on a chosen monitor, and moves them between monitors. It logs control bounds, fonts, focus, menu metrics, and window DPI, and it takes screenshots. It needs no Service Bus connection, but it needs a 96-DPI monitor, a high-DPI monitor, and no other window taking the foreground during a run.

| Source | Content |
|---|---|
| `Probe.cs` | The probe: the review run (default mode) and the `menu`, `compose`, and `crop` modes. |
| `ProbeTrace.cs` | The other part of the same partial class: the `trace` mode and its scenarios. |
| `FocusProbe.cs` | A separate program that logs activation and focus messages while it opens dialogs on each monitor (root cause 14). Usage: `FocusProbe.exe <appDir> <log> [noactivate]`. |
| `analyze.py` | Compares the `ga`, `devA`, and `devB` review runs in an output folder and writes `report.txt` (scenarios A to F). |

The `.exe` files in the folder (`ProbeDev`, `ProbeGa`, `ProbeNoAnchor`, `ProbeSpy`, `ProbeTrace`, `MenuDev`, `MenuGa`, `TraceDev`, `FocusProbe`) are builds from different days. `TraceDev.exe` is the newest and contains every mode. Rebuild rather than reuse the older ones.

Build: compile `Probe.cs` and `ProbeTrace.cs` together with the Roslyn compiler of an installed .NET SDK (`dotnet --list-sdks`):

```powershell
$p = 'C:\Users\Jorge\.copilot\session-state\16db0624-7e5b-44b5-a06e-a3910d85354d\files\dpi-probe'
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$refs = 'mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Xml','System.Configuration' | ForEach-Object { "/r:$fw\$_.dll" }
dotnet "C:\Program Files\dotnet\sdk\11.0.101\Roslyn\bincore\csc.dll" /nologo /noconfig /nostdlib+ /langversion:7.3 /target:winexe /optimize+ "/win32manifest:E:\Repos\ServiceBusExplorer\src\ServiceBusExplorer\app.manifest" /out:$p\TraceDev.exe @refs $p\Probe.cs $p\ProbeTrace.cs
Copy-Item E:\Repos\ServiceBusExplorer\src\ServiceBusExplorer\bin\Release\ServiceBusExplorer.exe.config $p\TraceDev.exe.config
```

- The copied `.exe.config` is required: it brings the PerMonitorV2 keys and the rest of the app's configuration into the probe process. Copy it again whenever `App.config` changes.
- For a GA build, add `/platform:x86 /define:GA`, leave out `/win32manifest`, and use GA's `ServiceBusExplorer.exe.config` from the Chocolatey folder as the probe's config, as `ProbeGa.exe` and `MenuGa.exe` do.
- Both commands were checked on 2026-12-26.

Run from the app folder, for example `Start-Process "$p\TraceDev.exe" -ArgumentList 'run','devA',$app,'fhd','1',$out -WorkingDirectory $app -Wait`, where `$app` is `E:\Repos\ServiceBusExplorer\src\ServiceBusExplorer\bin\Release`. Every mode writes logs, TSV dumps, and PNG screenshots to `$out`.

| Mode | Arguments | What it does |
|---|---|---|
| Review | `run <label> <appDir> <fhd\|4k> <moves 0\|1> <out> [tagRegex]` | Opens MainForm (both tabs) and 17 dialog variants on the chosen monitor. With moves set to 1, it also moves each one to the other monitor and back. It dumps every control (bounds, logical bounds, font, AutoSize, anchor, margins, focus) and takes screenshots. About 165 s with moves. Labels used: `devA` (launched at 100%), `devB` (launched at 150%), and `ga` (the GA build with `fhd 0`, about 36 s). `tagRegex` limits the run to some dialogs. |
| `compose` | `compose <out>` | Builds side-by-side comparison images (`cmp100_*.png` and others). |
| `crop` | See `Crop` in `Probe.cs` | Crops screenshots. |
| `menu` | `menu <label> <appDir\|vanilla> <fhd\|4k> <moves 0-2> <out>` | After launch and after each move, opens View and the Set Status submenu of the queue context menu. Logs dropdown sizes, row heights, the cached check images, and the `RenderItemCheck` arguments, and takes screenshots. `vanilla` uses a plain WinForms form instead of the app. |
| `trace` | `trace <label> <appDir\|vanilla> <fhd\|4k> <scenario> <out>` | Launches MainForm with `CenterScreen`, like a real start. Logs the View dropdown's layout state at every event, with call stacks, and each context menu's window DPI, topmost state, and drop shadow. Scenarios: `viewLaunch`, `ctxThenView`, `ctxStatusThenView`, `moveView`, `moveCtxView`, `ctxShadow`, `ctxShadowMove`, and `ctxCross` (main window spanning two monitors). |

After the `ga`, `devA`, and `devB` review runs, `python analyze.py <out>` writes `<out>\report.txt`.

| Output folder | Content |
|---|---|
| `out`, `out2` to `out9` | Review runs on 2026-12-25: `out` is before the fixes, `out9` is the final run. |
| `out-noanchor` | Experiment for the anchor layout fix (2026-12-25). |
| `out-spy*`, `out-nospy*`, `focus1.txt` to `focus4.txt` | Initial focus investigation (root cause 14). |
| `out-menu` | `menu` runs: GA (`gaFhd`), dev before the fixes (`devFhd`, `dev4k`), with the check mark fix (`devFhdFix`, `dev4kFix`), with the context menu fix (`ctxFhd`, `ctx4k`), and plain WinForms (`plainFhd`, `plain4k`). |
| `out-trace`, `out-trace2` | First trace runs (2026-12-25). |
| `out-trace3` | Diagnosis of the three menu glitches (2026-12-26). |
| `out-trace4` | Runs across two monitors and the verification of the last two fixes (2026-12-26). |
| `smoke` | The probe's first smoke test. |

Other reference material in the session folder `C:\Users\Jorge\.copilot\session-state\16db0624-7e5b-44b5-a06e-a3910d85354d\`:

- `files\decompiled\`: decompiled .NET Framework 4.8 WinForms sources (`Control`, `Form`, `ContainerControl`, `DefaultLayout`, `DpiHelper`, the `ToolStrip*` types, and the renderers). The `.cs:line` citations in `high-dpi-status.md` refer to these files.
- `files\net10src\`: the same WinForms types from dotnet/winforms `release/10.0`, for comparison.
- `checkpoints\`: summaries of the Copilot CLI session (001 to 019). The `.github` files supersede them.

## Open items before PR1 goes upstream

**Superseded on 2026-12-26:** the current list is "What remains before PR1" in `high-dpi-status.md`. Of the items below, 2 is done, 3 is decided (Windows 10, no fallback), 4 is fixed, and 6 is half done (the branch already sits on the current upstream as eight commits).

1. **Diff review (user):** in progress, at https://github.com/jmoralesv/ServiceBusExplorer/compare/fork-tooling...440-1-foundation. Fix each finding in its own commit.
2. **Human check of six dialogs (user):** ChangeStatusForm, ClipboardForm, DeleteForm, NewVersionAvailableForm, ParameterForm, and SelectEntityForm. The steps are in `high-dpi-status.md`, "Human check of the six PR1 dialogs". The probe already checked them; this is the user's visual confirmation.
3. **Windows minimum:** the user's direction (2026-12-26) is Windows 8.1, which drops Windows 7. PR1 currently needs Windows 10 1607 (`GetDpiForWindow` and `AdjustWindowRectExForDpi`), so supporting Windows 8.1 needs a fallback for those two functions. Confirm with the user, ask the maintainers on #440, then implement it in PR1 (see "Open: Windows 7 and 8.1 compatibility" in `high-dpi-status.md`).
4. **MainForm start position** on the 100% laptop: a known issue that PR1 does not fix for now (user decision, 2026-12-26).
5. **Not verified yet:** the ThinkPad P16 at 250%, the 12 forms the probe did not check, the `CheckBoxComboBox` popup in ConnectForm and OptionForm after a DPI change, and the six designers with a 144-DPI baseline. State what is not verified in the PR description.
6. **Create `pr/440-1-foundation`:** the timing is a future decision of the user. Start from a fresh `upstream/main`, port and consolidate the product commits into a few reviewable ones, leave out every `fork-tooling` file (including this one), and repeat a short visual check at 100% and on one 4K monitor. Expect conflicts: `upstream/main` is 266 commits ahead of the base, changed 39 of the 87 files PR1 touches (counted on 2026-12-17), and moved to `.slnx`.
7. **Open the upstream PR** only with the user's approval, referencing paolosalvatori/ServiceBusExplorer#440, and ask the maintainers about the merge strategy at that point. Wait for the merge before the next layer's PR.

## After PR1

Layers 2 to 9 (`440-2-handle-controls` to `440-9-listener`, fork issues #2 to #9), in order. Each layer branch builds on the previous one and follows the loop in `high-dpi-plan.md` ("Phase 2"): study the mapped 2024 commits, re-apply them on the current code, build and test, check with the probe, then hand over to the user for the visual gate. The 100% laptop is mandatory, plus one 4K monitor. Also test the Dashboard, the TreeView filter box, and the Event Grid screens, which are new since 2024.

## Working agreements with the user

- Give short progress updates; the user dislikes long silences.
- For "why" questions, reproduce and trace first, quote outputs exactly, and don't change code unless asked.
- Ask before design decisions. The user approves every push and every upstream interaction.
- Commits: English, an imperative title, a body that explains why, the footer `Part of paolosalvatori/ServiceBusExplorer#440.`, and no `Co-authored-by` trailer. Commit locally; push only with approval, with `--force-with-lease` for rebased branches. In PowerShell, write the message to a temporary UTF-8 file (no BOM, LF) and use `git commit -F`.
- Code: C# 8, no `#region`, minimal comments, CRLF, a final newline, and no BOM (`NativeMethods.cs` already has one; keep it). Shared DPI math goes in `DpiAwareHelper`; every context menu is a `DpiAwareContextMenuStrip`.
- Docs: record findings, decisions, and test results in `high-dpi-status.md`. Cite commits by title, because hashes change on every rebase.
- A visual change is done only after it is verified on the 100% laptop and one 4K monitor. The probe narrows problems down; the user's eyes decide.

## Where the details are

| File | Content |
|---|---|
| `.github/copilot-instructions.md` | Project and fork overview, High DPI guidance, and the shared monitor test matrix. |
| `.github/instructions/csharp.instructions.md` | C# rules for this repository. |
| `.github/instructions/high-dpi-status.md` | The detailed status: decision, layer plan, designer watchlist, forms, the `DpiAwareForm` mechanism, root causes 1 to 17, the probe review, the menu fixes, known issues, Windows compatibility, what remains, and conventions. |
| `.github/instructions/high-dpi-plan.md` | The original plan, its phases, and the history of the test rounds (historical below "Current Status"). |
