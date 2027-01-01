# CLAUDE.md

This file guides Claude Code in this repository. It is short on purpose. Detailed rules live in `.claude/rules/` (see the index at the bottom) and load automatically.

## Project Summary

**Service Bus Explorer** is a Windows Forms desktop app (.NET Framework 4.8, C# 8) for managing Azure Service Bus namespaces. This clone is the fork `jmoralesv/ServiceBusExplorer` of `paolosalvatori/ServiceBusExplorer`. The fork exists to deliver High DPI support, upstream issue paolosalvatori/ServiceBusExplorer#440, as small stacked layers that go upstream one pull request at a time.

Everything under `.claude/` is fork-only, like the rest of the `fork-tooling` branch. It never goes upstream.

The status notes live outside the repository, in `E:\Repos\ServiceBusExplorer-notes\` (a plain folder without git). Read these before working on the High DPI layers:

- `HANDOVER.md`: the rules for the notes folder, the current state (its "State on ..." section), the DPI probes, and background. Read it first after a handover or a compaction.
- `high-dpi-status.md`: the detailed status. Read "Root causes already found (do not rediscover)" before changing DPI code.
- `high-dpi-plan.md`: read it when starting a layer ("Phase 2", the loop for each layer) or preparing an upstream pull request ("Phase 3"), not before every DPI change. Everything below "Current Status" is historical.

Write a finding, a fix, a decision, or a test result to these files when it happens: edit them in place, with no commit. Keep the state section of `HANDOVER.md` current. These notes are what survives a compaction and a handover to or from GitHub Copilot.

When these files and the code disagree, trust the code and say so.

## Communication Rules

- Always use simple, plain English (United States).
- Avoid flowery language, metaphors and overly formal words.
- Write at an 8th-grade reading level, or the B2 level (upper intermediate) of the CEFR (Common European Framework of Reference for Languages).
- Be direct. Use simple, common vocabulary, short sentences and direct language. Avoid C1/C2 academic or formal words.
- Do not use acronyms without first defining them, unless they are of common knowledge (e.g., USA, HTML).
- As I am not a native English speaker, avoid idioms, slang and cultural references.
- Ask, do not assume. Before doing the next step, or when an assumption could be wrong, ask me first. Keep the question to one short sentence. Being brief applies to how you ask, never to whether you ask.

### Response Length

- Answer, then stop. Keep normal replies under about 150 words.
- No end-of-turn summary tables or recaps of work the tool output already showed.
- Do not restate the plan or what you did, unless something failed or changed.
- Report results as: what ran, what happened. One line.
- Give reasoning only when I ask, or when a decision depends on it.
- When explaining existing concepts, reference the actual, existing document or file where it is defined.
- Long form only when I ask for analysis, a report, or a plan.

## General Guidelines

- Work efficiently
  - Avoid reading large files unless necessary (`Forms/MainForm.cs` has about 7,000 lines: search it)
  - Use targeted searches instead of broad explorations
  - For response length, see the Response Length rules above
- Use CRLF line endings for all files; we are on Windows 11 and use Visual Studio and VS Code for development
- Follow `src/.editorconfig` for formatting and code style
  - When its rules conflict with the rules here, do not assume: ask the user which rules to follow
- For "why" questions: reproduce and trace first, quote outputs exactly, and do not change code unless asked
- During long work, give short progress updates
- The user approves every push and every interaction with upstream (pull requests, issue comments)
- A visual change is done only after the user verifies it on the 100% laptop and one 4K monitor

## Detailed Rules Index

Files marked _(on `<glob>`)_ load only when a matching file is read or edited; the rest load every session.

**Code (path-scoped):**

- `rules/csharp.md` _(on `src/**/*.cs`)_ — C# 8 limits, style, formatting, app patterns
- `rules/high-dpi.md` _(on `src/ServiceBusExplorer/**`)_ — DPI rules from the root causes found so far
- `rules/designer-files.md` _(on `**/*.Designer.cs`)_ — design DPI, context menu type, designer-safe edits
- `rules/tests.md` _(on `src/ServiceBusExplorer.Tests/**`)_ — xUnit conventions, UI tests on STA threads

**Workflow and reference (always loaded):**

- `rules/platform-overview.md` — build, test, run, repository layout, branches
- `rules/git-workflow.md` — commits, where changes go, upstream rules
