# Platform overview

## Build, test, run

From the repository root, in PowerShell:

```powershell
dotnet restore src\ServiceBusExplorer.slnx
dotnet build src\ServiceBusExplorer\ServiceBusExplorer.csproj -c Release --no-restore -v q -nologo
$env:FILE_VERSION = '1.0.0.1'; dotnet test src\ServiceBusExplorer.Tests\ServiceBusExplorer.Tests.csproj -c Release --no-restore
.\src\ServiceBusExplorer\bin\Release\ServiceBusExplorer.exe
```

- `TreatWarningsAsErrors` is on. Two warnings are expected: the MSB3884 ruleset warning and "Upstream release baseline is unavailable".
- Release test runs need `FILE_VERSION`; `FileVersionShould` throws without it.
- Some of upstream's tests open real windows and can leave error dialogs on the screen. Tell the user before running the tests.
- Don't use `dotnet run`. Build, start the exe, and close the app before rebuilding (the exe is locked while it runs).
- No test covers DPI. DPI is verified with the probe (see `HANDOVER.md` in the notes folder, "The DPI probe") and by the user's eyes.
- The solution file is `src\ServiceBusExplorer.slnx`. The app needs Windows 10 or later; there is no fallback for older systems.

## Technology

- App and tests: .NET Framework 4.8 (`net48`), C# 8, Windows only.
- `Common` and `NotificationHubs`: .NET Framework 4.7.2 (`net472`).
- `ServiceBus`, `EventHubs`, `Relay`, `Utilities`, `EventGridExplorerLibrary`: .NET Standard 2.0.
- Tests: xUnit and FluentAssertions.
- Continuous integration: GitHub Actions on `windows-2022` (`.github/workflows/build-test.yml`).

## Layout

```
src/
├── ServiceBusExplorer/          WinForms app
│   ├── Forms/                   30 forms, all derived from DpiAwareForm, which derives from upstream's ThemedForm
│   ├── Controls/                Handle*Control (entity editors), Test*Control, ListenerControl, DashboardControl, DpiAwareContextMenuStrip
│   ├── UIHelpers/               Grouper, HeaderPanel, TabControlHelper, NativeMethods, DpiAwareHelper, Theming/ (upstream's theme layer)
│   ├── Helpers/                 non-UI helpers
│   ├── App.config               DPI settings (System.Windows.Forms.ApplicationConfigurationSection)
│   └── app.manifest             supported operating systems only
├── ServiceBusExplorer.Tests/
├── Common/, NotificationHubs/
└── ServiceBus/, EventHubs/, Relay/, Utilities/, EventGridExplorerLibrary/
```

MainForm has a menu bar, the namespace tree (`serviceBusTreeView`) with its filter box on the left, two tabs on the right (Dashboard and Explorer), and a log panel (`lstLog`) below. The Explorer tab shows the `Handle*Control` of the selected entity. Each tree node type has its own context menu.

## Branches

Remotes: `origin` is the fork, `upstream` is `paolosalvatori/ServiceBusExplorer`.

| Branch | Role |
|---|---|
| `fork-tooling` | Fork-only tool instructions (`.claude/`, `.github/copilot-instructions.md`, `.github/instructions/csharp.instructions.md`). Never submitted upstream. |
| `440-1-foundation` | Layer 1: eight consolidated product commits on top of `fork-tooling`. Product changes only. |
| `high-dpi-commits` | The 2024 work. Source material: re-apply its intent, never cherry-pick it. |
| `first-set-changes`, `second-set-changes` | Branches of the old pull requests #797 and #800. Historical. |
| `upstream/main` | The fork's `main` was synced with it on 2026-12-26. The upstream pull request branch starts from it. |

The status notes are not on any branch: they live in `E:\Repos\ServiceBusExplorer-notes\`, a plain folder without git.

Layers 2 to 9 (`440-2-handle-controls` to `440-9-listener`) follow, one upstream pull request at a time. The layer plan is in `high-dpi-status.md` in the notes folder, "Layer plan".
