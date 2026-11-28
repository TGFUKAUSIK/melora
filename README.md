<div align="center">
  <img src="docs/hero.jpg" alt="Melora running on a Windows desktop" width="100%" />
  <br />
  <br />
  <h1>Melora</h1>
  <p><strong>Your music, the weather, and your desktop — around the notch.</strong></p>
  <p>
    <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 and 11" />
    <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10" />
    <img src="https://img.shields.io/badge/WinUI-3-0067C0" alt="WinUI 3" />
    <a href="https://github.com/TGFUKAUSIK/melora/releases/latest"><img src="https://img.shields.io/badge/download-latest-2ea44f?logo=github&logoColor=white" alt="Download the latest release" /></a>
  </p>
</div>

Melora is a Windows desktop companion built with WinUI 3 and .NET 10. It puts a
Dynamic Island-style notch at the top of your screen for music, weather, timers,
and quick controls, then surrounds it with a wallpaper gallery, a desktop clock,
live lyrics, a per-app mixer, and a compact settings app that stays out of your way.

---

## Why you'll like it

- **A living island.** Album art, track info, waveform, weather, timers, alarms,
  tasks, calendar events, battery, and screen-lock state — all in one pill at the
  top of the screen.
- **Music that follows you.** Now Playing, synced lyrics, artwork tinting, media
  keys, and a mixer for every app that is making noise.
- **Wallpapers worth keeping.** Browse a curated gallery by category, preview the
  full painting, then set it on the desktop, the lock screen, or both.
- **A desktop that moves.** Parallax, weather effects, beat glow, and a large
  desktop clock that sits behind your windows.
- **Four looks, one click.** Album, Black, White, and Glass themes for the mini
  window, island, lock screen, and sheets.
- **Fast where it matters.** The UI is a separate process that starts on demand
  and exits when idle, so the background host stays light.
- **Yours.** Hotkeys, startup behavior, sounds, readouts, and island placement
  are all configurable.

## A closer look

### The island

<img src="docs/island.png" alt="Melora's island showing the weather" width="100%" />

A compact pill that expands when you need it. It blends with the top of the
screen and stays readable over any wallpaper.

### Mini settings

<img src="docs/mini.jpg" alt="Melora's mini settings window" width="100%" />

Search, Now Playing, Island, Lock Screen, Desktop, Lyrics, Sound, Beat Glow,
Keys, Wallpapers, and General — all in one narrow window with a live preview.

### Wallpaper gallery

<img src="docs/gallery.jpg" alt="Melora's wallpaper gallery" width="100%" />

Categories, previews, and a full-size view. Pick a painting and send it to the
desktop, the lock screen, or both without leaving the gallery.

### Welcome tour

<img src="docs/welcome.jpg" alt="Melora's welcome tour" width="45%" />

A short, guided first run: permissions, the island, music, the lock screen, and
the gallery. You can skip it and come back later.

---

## How it works

Melora is split into a long-lived background host and a WinUI 3 shell. They talk
over a local named pipe, so the UI can come and go without restarting the app.

| Piece | What it does |
| --- | --- |
| `Melora.exe` | The background host: tray icon, island, media sessions, audio, wallpaper, hotkeys, startup, updates, and the named-pipe server. |
| `MeloraUi.exe` | The WinUI 3 shell: mini settings, sheets, welcome tour, code sheet, and the wallpaper gallery. Started on demand; exits when idle. |
| `Melora.Core` | Settings, media model, lyrics, wallpaper catalog, licensing state, and shared IPC models. |
| `Melora.Platform` | Windows integration: named pipes, tray, audio sessions, wallpaper, startup, brightness, and native interop. |
| `Melora.Rendering` | Direct2D/Direct3D rendering for the desktop scene, wallpaper effects, beat glow, and the desktop clock. |

The host publishes a state snapshot to the UI. The UI sends commands back —
`open`, `settings`, `wallpaper.set`, media controls, and so on — and the host
applies them. If the UI is closed, the host keeps running; the next click starts
a fresh UI and reconnects to the same pipe.

## Install

Both downloads are self-contained Windows x64 builds. No .NET runtime or Windows
App SDK install is required.

| Download | Size | What it does |
| --- | --- | --- |
| [**Melora-1.0.0-Setup.exe**](https://github.com/TGFUKAUSIK/melora/releases/download/v1.0.0/Melora-1.0.0-Setup.exe) | 141 MB | Installs to `%LOCALAPPDATA%\Melora`, adds a Start Menu shortcut, and launches Melora. |
| [**Melora-1.0.0-win-x64.zip**](https://github.com/TGFUKAUSIK/melora/releases/download/v1.0.0/Melora-1.0.0-win-x64.zip) | 144 MB | Portable build. Extract anywhere and run `Melora.exe`. |

Or browse the [Releases page](https://github.com/TGFUKAUSIK/melora/releases/latest)
for notes and older versions.

### Portable zip (recommended)

1. Download **`Melora-1.0.0-win-x64.zip`**.
2. Extract it anywhere you like.
3. Run **`Melora.exe`**.

Melora is self-contained: no .NET runtime or Windows App SDK install is needed.
It creates its data folder at `%LOCALAPPDATA%\Melora.Data` on first run.

### Installer

Download [**`Melora-1.0.0-Setup.exe`**](https://github.com/TGFUKAUSIK/melora/releases/download/v1.0.0/Melora-1.0.0-Setup.exe), run it, and Melora installs to
`%LOCALAPPDATA%\Melora` with a Start Menu shortcut. The installer is a
self-extracting package, so it works without an internet connection.

> **SmartScreen:** Melora is not code-signed yet. Windows may show
> “Windows protected your PC”. Click **More info → Run anyway**.

### Requirements

- Windows 10 version 1809 or newer, or Windows 11
- x64 processor
- About 350 MB of disk space
- Internet access for the wallpaper gallery and update checks

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and the Windows
App SDK build tools (restored automatically by NuGet).

```powershell
git clone https://github.com/TGFUKAUSIK/melora.git
cd melora

dotnet build Melora.slnx -c Release
dotnet run --project src/Melora.App/Melora.App.csproj -c Release
```

To produce a portable folder:

```powershell
dotnet publish src/Melora.App/Melora.App.csproj -c Release -o out
```

The output is self-contained for Windows x64. Run `out\Melora.exe`.

## Project layout

```text
melora/
├─ assets/                 fonts, icons, sounds, bundled wallpapers
├─ src/
│  ├─ Melora.App/          background host, tray, island, updates
│  ├─ Melora.Ui/           WinUI 3 shell, sheets, wallpaper gallery
│  ├─ Melora.Core/         settings, media, lyrics, wallpapers, IPC models
│  ├─ Melora.Platform/     Windows integration and native interop
│  └─ Melora.Rendering/    Direct2D/Direct3D scene rendering
├─ Directory.Build.props
├─ Melora.slnx
└─ README.md
```

## Notes

- The optional taskbar XAML helper, screensaver, and credential provider
  binaries are not part of this source tree.
- Wallpaper artwork is downloaded from the original wallpaper service. Some
  items may change or disappear over time.
- Melora is an independent Windows implementation and is not affiliated with
  the original app or its authors.

---

<div align="center">
  <sub>Built with .NET 10, WinUI 3, Windows App SDK, and Direct2D.</sub>
</div>
