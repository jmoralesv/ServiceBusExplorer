# Copilot Instructions for Service Bus Explorer (Fork)

## Project Overview

**Service Bus Explorer** is a Windows Forms desktop application for managing Azure Service Bus namespaces. It lets users connect to a namespace and administer messaging entities (queues, topics, subscriptions, relays, event hubs, notification hubs), with advanced features like import/export, message testing, and dead-letter handling.

This repository is a **fork** of `paolosalvatori/ServiceBusExplorer`.

### Purpose of This Fork

The primary goal of this fork is to deliver **High DPI support** for the application, tracked in the upstream issue:

- **paolosalvatori/ServiceBusExplorer#440 — "Support High DPI Scaling"**

The app currently renders blurry text and misaligned controls on high-DPI displays. A prior attempt (upstream PR #797) was merged and later reverted (#807) due to regressions (blurry text at 100% scale). This fork takes a fresh approach: **small, reviewable pull requests**, each fixing one area, delivered sequentially to the upstream repository.

When working in this fork, assume High DPI correctness is the overarching concern. Every UI change must be verified against the shared monitor test matrix (see below).

### Technology Stack
- **Application type**: Windows Forms desktop app (`OutputType=WinExe`, `UseWindowsForms=true`)
- **Language**: C# 8 (`LangVersion=8`)
- **Main app and test frameworks**: .NET Framework 4.8 (`net48`)
- **Shared .NET Framework libraries**: .NET Framework 4.7.2 (`net472`)
- **Class libraries**: .NET Standard 2.0 (`netstandard2.0`)
- **Solution file**: `src/ServiceBusExplorer.slnx`
- **Test framework**: xUnit + FluentAssertions
- **CI**: GitHub Actions on `windows-2022`

## Repository Layout

```
src/
├── ServiceBusExplorer/          # Main WinForms app (net48)
│   ├── Controls/                # User controls (Handle*, Test*, Listener, Partition controls)
│   ├── Forms/                   # Forms (MainForm, ConnectForm, ContainerForm, MessageForm, dialogs)
│   ├── Helpers/                 # General helpers (GitHubReleaseProvider, etc.)
│   ├── UIHelpers/               # UI-specific helpers (Grouper, HeaderPanel, ListViewHelper, TabControlHelper, ...)
│   └── ServiceBusExplorer.csproj
├── ServiceBusExplorer.Tests/    # xUnit tests (net48)
├── Common/                      # Shared code (net472)
├── NotificationHubs/            # Notification Hubs logic (net472)
├── ServiceBus/                  # Service Bus logic (netstandard2.0)
├── EventHubs/                   # Event Hubs logic (netstandard2.0)
├── Relay/                       # Relay logic (netstandard2.0)
├── Utilities/                   # Utilities (netstandard2.0)
└── EventGridExplorerLibrary/    # Event Grid explorer library (netstandard2.0)
```

## Build, Test, and Run

All commands run from the `src` directory (matches CI in `.github/workflows/build-test.yml`).

```powershell
# Restore dependencies
dotnet restore

# Build (Release, matches CI)
dotnet build -c Release

# Build (Debug, for local development)
dotnet build -c Debug

# Run tests
dotnet test -c Release

# Run the app (after building)
.\ServiceBusExplorer\bin\Release\ServiceBusExplorer.exe
```

**Note:** The WinForms app and tests target .NET Framework 4.8; shared .NET Framework libraries remain on .NET Framework 4.7.2. The app builds on Windows only. Do not attempt `dotnet run` — build and launch the `.exe`. Windows 8.0 compatibility is not declared; .NET Framework 4.8 requires Windows 8.1 or later, or Windows 7 SP1.

## High DPI Guidance (Core to This Fork)

### Approach
- **DPI awareness mode — PerMonitorV2**. It is configured in `App.config`; the manifest declares supported operating systems only. The .NET Framework 4.8 WinForms implementation provides native per-monitor DPI handling for ToolStrip items, with two gaps: it caches menu check mark images once per process at the system DPI (`DpiAwareHelper.AttachMenuCheckMarkScaling` works around it), and context menus keep the DPI of the monitor where they were first shown (every context menu must be a `DpiAwareContextMenuStrip`, which recreates the hidden menu window before showing it on a monitor with another DPI; the Windows Forms designer adds a plain `ContextMenuStrip`, so change the type in the `.Designer.cs` file).
- **Autoscaling**: The foundation branch uses `AutoScaleMode.Dpi` with `AutoScaleDimensions = 96F, 96F`. `EnableWindowsFormsHighDpiAutoResizing=true` belongs in `System.Windows.Forms.ApplicationConfigurationSection`, never `appSettings`.
- **Cross-monitor moves**: custom-painted controls with hardcoded logical sizes (Grouper, HeaderPanel, tab strips) must recompute on `DpiChanged` (form-level or per-control) using the new `DeviceDpi` / `LogicalToDeviceUnits`, then re-layout and repaint.
- **Framework helpers**: Use .NET Framework high-DPI APIs such as `LogicalToDeviceUnits` and `ScaleBitmapLogicalToDevice`
- **Layout strategy**: Prefer `TableLayoutPanel` for scaling/resizing child controls instead of custom paint/resize logic where possible
- **Centralize calculations**: Put shared DPI math in `UIHelpers/DpiAwareHelper.cs` rather than repeating it per form or control
- **App config**: Keep `DpiAwareness=PerMonitorV2` and `EnableWindowsFormsHighDpiAutoResizing=true` in `App.config`.

### Shared Monitor Test Matrix (Acceptance)

Every High DPI change must be verified on these configurations. The 100%-scale entries are **mandatory** — the previous revert (#807) was caused by a 100%-scale regression.

| Owner | Monitor | Native resolution | Scale |
|---|---|---|---|
| jmoralesv | ThinkVision E28u-20 | 3840 × 2160 (4K) | 150% |
| jmoralesv | ThinkPad P73 | 1920 × 1080 (Full HD) | 100% |
| jmoralesv | ThinkPad P16 | 3840 × 2400 (4K) | 250% |
| ErikMogensen (maintainer) | Dell | 3440 × 1440 | 100% |
| ErikMogensen (maintainer) | Surface | 2400 × 1600 | 125% |
| ErikMogensen (maintainer) | Surface | 2400 × 1600 | 150% |

At minimum, verify each change on the **ThinkPad P73 (Full HD @ 100%)** plus **one 4K monitor** before considering a layer complete.

## Conventions

### Code Quality
- **TreatWarningsAsErrors = true** — all code must build without warnings
- **Minimal comments** — code should be self-explanatory; comment only complex logic
- **No `#region` directives**
- Follow existing naming and formatting patterns in the codebase

### Formatting
- Follow `src/.editorconfig`: CRLF line endings, final newline, 4-space indent for `.cs`, 2-space for `.config`

### Detailed C# Rules
See `.github/instructions/csharp.instructions.md` for C#-specific conventions.

## Git & Contribution Workflow (Fork-Specific)

- The upstream repo is `paolosalvatori/ServiceBusExplorer`; this fork is `jmoralesv/ServiceBusExplorer`.
- High DPI work is split into **stacked feature branches** built locally, then submitted to upstream as **sequential PRs** (one at a time, waiting for each to merge before the next).
- Fork issues track each change set and reference upstream issue #440.
- The `fork-tooling` branch (which contains this file) is fork-only and is **never** submitted upstream; feature branches are cleaned of it before opening an upstream PR.
- When referencing the upstream issue in commits/PRs, use the full form `paolosalvatori/ServiceBusExplorer#440`.
- Current state, verification tools, open items, and next steps: `HANDOVER.md` in `E:\Repos\ServiceBusExplorer-notes\`, a plain folder outside the repository, without git; details in `high-dpi-status.md` and `high-dpi-plan.md` in the same folder.
- Write a finding, a fix, a decision, or a test result to those files when it happens: edit them in place, with no commit. Claude Code reads and writes the same files, so they are the handover between both tools.
