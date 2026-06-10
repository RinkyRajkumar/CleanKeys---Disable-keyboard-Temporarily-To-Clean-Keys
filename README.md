# CleanKeys

CleanKeys is a small Windows 10/11 utility that temporarily blocks normal
keyboard input so a keyboard can be cleaned without accidental typing,
shortcuts, or application commands.

The mouse always remains active, every cleaning session has a visible timeout,
and the keyboard can be restored immediately with an on-screen button.

## Features

- 30-second, 60-second, 2-minute, and 5-minute presets
- Global low-level keyboard hook using documented Windows APIs
- Full-screen, always-on-top cleaning view with a large countdown
- Large mouse-clickable **Enable Keyboard Now** button
- Mouse-only emergency unlock by holding left and right buttons for 3 seconds
- Notification-area menu for starting, unlocking, and exiting
- Automatic keyboard restoration when the timer ends
- Defensive cleanup on form close, disposal, tray exit, and normal process exit
- Dark, DPI-aware WinForms interface
- No key logging, persistence, registry changes, driver changes, or startup task
- No administrator requirement by default

## Safety Notes

- CleanKeys never reads or stores the identity of a pressed key. While active,
  its hook only tells Windows to swallow keyboard events.
- The app does not block the mouse. Use **Enable Keyboard Now** at any time.
- Every session automatically expires.
- Hold the left and right mouse buttons together for 3 seconds for emergency
  mouse-only unlock.
- `Ctrl + Alt + Delete` is handled by the Windows secure desktop and cannot,
  and should not, be blocked.
- Windows removes process-owned hooks if the process terminates unexpectedly.
- Input sent to elevated applications may not be blocked when CleanKeys is
  running without elevation. The application intentionally uses `asInvoker`
  and never requests administrator rights by default.

## Requirements

- Windows 10 or Windows 11
- .NET 8 SDK for building
- The .NET 8 Desktop Runtime when using a framework-dependent build

## Create the Initial Project

The repository is already complete. The equivalent command for creating the
initial WinForms scaffold is:

```powershell
dotnet new winforms -n CleanKeys --framework net8.0
```

## Build and Run

From the `CleanKeys` directory:

```powershell
dotnet restore
dotnet build
dotnet run
```

## Publish a Single-File Windows EXE

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The published files will be placed under:

```text
bin\Release\net8.0-windows\win-x64\publish\
```

To bundle native desktop-runtime libraries into the EXE as well and omit
debug symbols, use:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:DebugType=None
```

## Limitations

- Secure desktop shortcuts such as `Ctrl + Alt + Delete` remain available.
- Windows integrity boundaries can allow input into an elevated/admin window
  when CleanKeys itself is not elevated.
- A low-level hook is intended for short, user-controlled cleaning sessions,
  not access control or security enforcement.
- The emergency gesture relies on standard Windows mouse-button state and may
  be affected by unusual mouse remapping software.

## Screenshots

Add portfolio screenshots here:

- Normal mode
- Cleaning mode active
- Notification-area menu
