# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Layout Switcher — a Windows system-tray app (.NET 8 / WinForms) that switches the keyboard layout when the user taps a single modifier key by itself (e.g. tap Right Ctrl → English, tap Right Shift → Russian). It replaces "Alt SwitchER"; its reason for existing is making layout switches *actually take effect inside Electron/Chromium apps* (Claude desktop, Teams), which ignore the normal `WM_INPUTLANGCHANGEREQUEST` path.

## Build & run

```powershell
dotnet build -c Release                 # build, requires .NET 8 SDK
dotnet run                              # build + launch the tray app

# Self-contained single .exe (no .NET needed on target machine):
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
# → bin\Release\net8.0-windows\win-x64\publish\LayoutSwitcher.exe
```

There are no tests and no lint config — it's a small single-project app.

Note: the user's environment has a broken local NuGet offline source; `NuGet.config` deliberately `<clear/>`s all sources and pins only nuget.org. Keep it that way unless restore fails for a different reason. The project has **zero NuGet dependencies** — everything is BCL + Win32 P/Invoke, so restore should normally be a no-op.

## Architecture

Five source files, one responsibility each. Data flows: global hook → tray context → layout manager.

- **`Program.cs`** — entry point. Single-instance via named `Mutex`, then `Application.Run(new TrayAppContext())`. STAThread.
- **`KeyboardHook.cs`** — low-level global keyboard hook (`WH_KEYBOARD_LL`). The hard part of the app. Detects a *solo* key press (a watched key pressed and released with no other key in between) and fires `SoloKeyPressed`. Also has a `CaptureNextKey` mode used by the settings UI to record a binding.
- **`LayoutManager.cs`** — `SwitchTo(localeId)`. The Electron fix lives here.
- **`TrayAppContext.cs`** — the `ApplicationContext`. Owns the hook, the `NotifyIcon`, the generated tray icons (EN/RU/UA drawn at runtime), wires `SoloKeyPressed → OnSoloKey → LayoutManager.SwitchTo`, and hosts the settings flow + autostart registry write.
- **`AppSettings.cs`** — JSON settings persisted to `%APPDATA%\LayoutSwitcher\settings.json`. Stores the three VK bindings + autostart flag. `IsFirstRun` = settings file absent (triggers the settings dialog on first launch).
- **`SettingsForm.cs`** — the settings dialog (built entirely in code, no .designer) plus the nested `KeyCaptureForm`.

Locale IDs are hardcoded: `00000409` EN, `00000419` RU, `00000422` UA (constants in `TrayAppContext` / passed to `LayoutManager`).

## Critical invariants — read before touching the hook or switching path

These are the non-obvious rules that make the app work and not freeze the OS. Violating them causes hung input or a dead process.

1. **Never let an exception escape the `WH_KEYBOARD_LL` callback.** A throw at the native call-site kills the process. `HookCallback` wraps everything in try/catch and so must any code it calls.

2. **Do real work off the hook thread.** The hook callback holds the system raw-input pipeline; doing layout switching inline freezes all keyboard input. `OnSoloKey` marshals to the UI message pump via `_marshaller.BeginInvoke(...)`. `_marshaller` is a hidden `Control` whose `Handle` is force-created on the UI thread in the constructor — required, or `BeginInvoke` throws.

3. **The hook only observes — it never suppresses or injects watched keys.** Both the watched keydown and keyup pass through via `CallNextHookEx`; a solo tap merely fires `SoloKeyPressed`. This is deliberate and load-bearing for **remote sessions (VMware Horizon / RDP)**: synthetic (injected) events are *not* forwarded into the session, and a suppressed physical keyup leaves a **stuck modifier** in the remote — which is exactly what broke `Ctrl+C`/`Ctrl+V` inside Horizon. A lone modifier down+up is a no-op for apps, so passing it through is safe. Do **not** reintroduce `keybd_event` injection or keyup-suppression to "clean up" the modifier — that regresses the remote-session case. (The only suppression left is `CaptureNextKey` in the settings UI.)

4. **Solo-detection state machine** (in `HookCallback`): watched keydown with nothing tracked → start tracking (`_watchedDown`), pass through; a *different* key down while tracking → mark `_comboDetected`, pass through; watched keyup → stop tracking, and if no combo was seen, fire `SoloKeyPressed`. Every branch ends in `CallNextHookEx` — the hook is fully transparent to the input stream.

5. **The switch path in `LayoutManager.SwitchTo`** has two modes selected by the foreground process:
   - **Remote clients** (process in `RemoteApps`, default `vmware-view` + `WindowsTerminal` + `mstsc`; populated from `AppSettings.RemoteAppProcesses`): post **only** `WM_INPUTLANGCHANGEREQUEST` to the foreground window. The client mirrors the layout into the session via "Extend local IME to hosted application". Deliberately **no** `AttachThreadInput` (attaching to Horizon's thread serializes input queues → session freeze) and **no** direct `WM_INPUTLANGCHANGE` (fights the IME proxy → freeze).
   - **Normal/Electron windows**: after `ActivateKeyboardLayout`, find the *actually focused child window* via `AttachThreadInput` + `GetFocus` (Electron focus lives in a nested CEF window), then `PostMessage` **both** `WM_INPUTLANGCHANGEREQUEST` and `WM_INPUTLANGCHANGE` with the correct charset (`0` Latin / `204` Cyrillic). The direct `WM_INPUTLANGCHANGE` is what forces Chromium to accept the switch. Always detach (`AttachThreadInput(..., false)`) after reading focus.

## Conventions

- Russian-language XML doc comments and section banners (`// ── … ─`) throughout — match this style.
- All UI is built imperatively in C# (no XAML/designer files).
- Win32 interop is declared locally in the file that uses it (`KeyboardHook`, `LayoutManager`); don't centralize into a shared P/Invoke file.
