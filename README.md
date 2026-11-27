# Melora

Melora is a Windows desktop companion built with WinUI 3 and .NET 10. It brings a
Dynamic Island-style notch, media controls, live lyrics, a wallpaper gallery,
desktop effects, and a compact settings app together in one place.

## Requirements

- Windows 10 1809 or newer (Windows 11 recommended)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2022+ with the Windows App SDK workload (optional, for XAML tooling)

## Build

```powershell
dotnet build Melora.slnx -c Release
```

## Run

```powershell
dotnet run --project src/Melora.App/Melora.App.csproj -c Release
```

The app starts in the notification area. Use the tray icon to open the mini
settings window, and `Win+Ctrl+Alt+M` to toggle the island.

## Publish

```powershell
dotnet publish src/Melora.App/Melora.App.csproj -c Release -o out
```

The output is self-contained for Windows x64.

## Layout

- `src/Melora.App` — background app, tray, island host, updates
- `src/Melora.Ui` — WinUI shell, mini settings, sheets, wallpaper gallery
- `src/Melora.Core` — settings, media, lyrics, wallpapers, shared models
- `src/Melora.Platform` — Windows integration (pipes, wallpaper, audio, tray)
- `src/Melora.Rendering` — Direct2D/Direct3D scene rendering
- `assets` — fonts, icons, sounds, bundled wallpapers

## Notes

The optional taskbar XAML helper, screensaver, and credential provider binaries
are not part of this source tree.
