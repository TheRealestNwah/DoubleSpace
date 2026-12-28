# DoubleSpace

A Windows tray app (C# / .NET 8, WinForms) that brings macOS typing behavior to a physical keyboard. Terms are in `GLOSSARY.md`, decisions in `docs/adr/`.

## Behavior spec

- Two quick spaces after a word become ". ", but not after punctuation, another space or at the start of a line.
- Capitalize after `.` `!` `?` and Enter, and at the start of an empty box when Windows reports it reliably. When unsure, leave the letter alone.
- A lone "i" becomes "I", including "i'm" and "i'll".
- Safe contractions get apostrophes, from an editable list. Ambiguous ones are never changed.
- Backspace right after a contraction fix restores the original spelling. After a double-space period it deletes one character as usual.
- A capital that is deleted and retyped in lowercase stays lowercase.
- Off in Excluded apps (terminals and code editors, editable list) and Protected fields (password, email, web address).
- Tray icon: Enable/Disable, Start with Windows (on by default), Quit, and a way to open the lists.
- Parity with macOS is confirmed by phrases the maintainer types on a Mac (`docs/mac-parity.md`).

## Build, test, lint

```bash
dotnet restore
dotnet build -c Release
dotnet test -c Release
dotnet run --project src/DoubleSpace
```

CI (`windows-latest`, .NET 8.0.x, job `build`) runs restore, build and test on every PR. There is no separate lint step.

The same job builds the installer (`packaging/installer.iss`, Inno Setup), installs and uninstalls it on the runner, and uploads it. Pushing a `vX.Y.Z` tag that matches `<Version>` in the csproj publishes it as a GitHub Release. Only tag with the maintainer's permission.

## Layout

- `src/DoubleSpace/` — `Engine.cs` (all typing rules, no Windows code), `KeyboardMonitor.cs` (hooks), `FieldInspector.cs` (UI Automation), `Native.cs` (Win32), `Lists.cs` (editable lists and their defaults), `Program.cs` (tray).
- `tests/DoubleSpace.Tests/` — unit tests for the rules and lists.

## Gotchas

- On the maintainer's machine `dotnet` on PATH is an x86 stub with no SDK: use `C:\Program Files\dotnet\dotnet.exe`.
- New typing rules go in `Engine.cs` with a test. Hooks and field detection have no automated test: run the app and type in Notepad and a password box.
- Never call UI Automation inside the keyboard hook: it can stall all typing.
- Running the app for the first time (no `%AppData%\DoubleSpace`) registers it to start with Windows.

## Agent skills

### Issue tracker

Issues live in this repo's GitHub Issues, managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Default five-role vocabulary: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

## Private notes

Machine-specific or private notes go in `CLAUDE.local.md`, which is gitignored. If it exists, read it before starting work.
