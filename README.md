# Corner Volume

Windows 11 only lets you put the volume popup in the top left, top centre, or bottom centre, and hovering over it keeps it on screen. This replaces it with a top-right popup that matches the native WinUI acrylic look and disappears as soon as your cursor touches it.

![Corner Volume popup over a split dark and light backdrop](preview.png)

## What it does

- Opens in the top-right corner by default, or moves to the top centre if your cursor is already in that spot.
- Hides immediately on hover, or after 1.1 seconds if left alone.
- Uses Windows' native `DesktopAcrylicController`, dark or light system theme, and system accent colour.
- Intercepts volume keys via AutoHotkey v2 and polls the audio endpoint so hardware buttons or mixer changes still trigger it.
- Starts at sign-in through `CornerWatch.ahk`, which restarts the controller after sleep, hibernation, or an unexpected exit.

## Requirements

- Windows 11 on x64
- [AutoHotkey v2](https://www.autohotkey.com/)
- [.NET 8 SDK](https://dotnet.microsoft.com/) for building

## Install

Run `install.ps1` from PowerShell:

```powershell
.\install.ps1
```

The script validates the AutoHotkey scripts, builds the WinUI renderer in Release mode, copies the app to `%LOCALAPPDATA%\CornerVolumeUI` and `CornerVolume.ahk` to `Documents\AutoHotkey`, creates the Startup shortcut, and starts the watchdog via Explorer.

## Files

- `Corner.cs` and `Shadow.cs` draw the WinUI acrylic popup and its layered shadow.
- `CornerVolume.ahk` handles volume hotkeys, watches for endpoint volume changes, and messages the renderer.
- `CornerWatch.ahk` keeps `CornerVolume.ahk` alive across wake events.
- `install.ps1` builds, installs, and starts everything.
