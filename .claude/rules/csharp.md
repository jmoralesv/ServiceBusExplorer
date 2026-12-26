---
paths:
  - "src/**/*.cs"
---

# C# rules

## Language and targets

- C# 8 in the app (`LangVersion=8`). No records, file-scoped namespaces, target-typed `new`, primary constructors, or collection expressions.
- The app and tests target `net48`; `Common` and `NotificationHubs` target `net472`; the other libraries target `netstandard2.0`. Code in a library must compile for its own target.
- Nullable reference types are off. Use explicit null checks and don't add `#nullable enable` or `?` annotations on reference types.
- `TreatWarningsAsErrors` is on. Fix warnings instead of suppressing them.

## Style

- Match the surrounding code. This is an old codebase, and consistency with a file's neighbors matters more than a newer pattern.
- Block-scoped namespaces, PascalCase for types and members, camelCase for private fields without an underscore prefix.
- Use `var` where the code around it does, and `nameof` instead of member names in strings.
- No new `#region`. Old files have them; leave those alone.
- Few comments. Comment why, not what; for a framework workaround, name the behavior it works around so it can be removed later.
- Don't refactor, reformat, or clean up code a task does not need to touch. Every extra line is something the upstream maintainers must review.

## Formatting

- `src/.editorconfig`: CRLF, a final newline, 4 spaces in `.cs`, 2 spaces in `.config`.
- Some old files are indented with tabs (for example `Controls/Grouper.cs`). Keep a file's existing indentation.
- No byte order mark in new files. Keep the one a file already has (`UIHelpers/NativeMethods.cs`).

## App patterns

- P/Invokes go in `UIHelpers/NativeMethods.cs`. Note the minimum Windows version of each new function in the status document.
- Log through `WriteToLog` / `MainForm.StaticWriteToLog`, and report errors through the existing `HandleException` paths. Don't add a logging framework.
- Reuse one static `HttpClient` instead of creating one per call.
- Never commit connection strings, keys, or other secrets. `App.config` holds placeholders only.
