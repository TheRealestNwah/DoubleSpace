# DoubleSpace

A Windows tray app that brings the macOS typing experience to your physical keyboard.

> **Built with AI.** DoubleSpace's code, tests and documentation were written by
> Claude, an AI model from Anthropic, directed and tested by the maintainer.
> See [AI disclosure](#ai-disclosure).

## Install

Download `DoubleSpace-Setup.exe` from the [latest release](https://github.com/TheRealestNwah/DoubleSpace/releases/latest) and run it. No admin rights or .NET install needed. It is not code-signed, so if Windows shows "Windows protected your PC", click **More info**, then **Run anyway**. Uninstall it from Windows Settings, under Apps.

## What it does

- Two quick spaces after a word become a period and a space.
- Capitalizes after `.` `!` `?`, after Enter and at the start of an empty text box.
- Turns a lone "i" into "I".
- Adds missing apostrophes (`dont` becomes `don't`). Words that are real without one, such as `its` and `well`, are left alone.
- Backspace right after an apostrophe fix restores your spelling. A capital you delete and retype in lowercase stays lowercase.

It stays off in terminals and code editors (including Notepad++), and in password, email and web address boxes it can recognize.

The tray icon lets you turn it off, toggle "Start with Windows" (on by default) and edit both lists, stored in `%AppData%\DoubleSpace`. Edits apply when you next switch windows.

## Privacy

To do this, DoubleSpace watches your keystrokes and reads the focused text box. It keeps only what you typed since the cursor last moved, in memory. Nothing is saved or sent anywhere.

## Limits

- Recognizing password and email boxes depends on the app labelling them, so it is not guaranteed.
- It does nothing in programs running as administrator.
- It works with a physical keyboard. Input methods (for example for Chinese or Japanese) are not supported.

## Build from source

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```
dotnet test -c Release
dotnet run --project src/DoubleSpace
```

`.\packaging\install.ps1` installs it for the current user, `.\packaging\uninstall.ps1` removes it.

## AI disclosure

DoubleSpace was built with [Claude Code](https://claude.com/claude-code), Anthropic's
AI coding assistant. Claude wrote the code, tests and documentation. The
maintainer ([@TheRealestNwah](https://github.com/TheRealestNwah)) decided what
it should do, tested it, and made the release decisions. Commits written with
Claude carry a `Co-Authored-By: Claude` trailer, so the git history shows which
changes were AI-written.

## Support

Everything on my GitHub is free of charge and open source. If you find it
useful and want to leave a tip or buy me a coffee, you can do that at
[ko-fi.com/morrowheat23](https://ko-fi.com/morrowheat23). It's appreciated,
never expected.

## License

MIT — see [LICENSE](LICENSE).
