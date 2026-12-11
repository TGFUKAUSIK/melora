<div align="center">
  <a href="https://github.com/TGFUKAUSIK/melora/raw/master/docs/melora-promo.mp4">
    <img src="docs/preview.gif" alt="Melora's pill, expanded island, lyrics, lock screen, and wallpaper gallery in motion — click for the 45-second tour" width="100%" />
  </a>
  <br />
  <sub><a href="https://github.com/TGFUKAUSIK/melora/raw/master/docs/melora-promo.mp4">Watch the full 45-second tour</a></sub>
  <br />
  <br />
  <h1>Melora</h1>
  <p><strong>A small black pill at the top of your screen that happens to know what you're listening to.</strong></p>
  <p>
    <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 and 11" />
    <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10" />
    <img src="https://img.shields.io/badge/WinUI-3-0067C0" alt="WinUI 3" />
    <a href="LICENSE"><img src="https://img.shields.io/badge/licence-Apache%202.0-8A5CF6" alt="Apache License 2.0" /></a>
    <a href="https://github.com/TGFUKAUSIK/melora/releases/latest"><img src="https://img.shields.io/badge/download-latest-2ea44f?logo=github&logoColor=white" alt="Download the latest release" /></a>
  </p>
</div>

I made Melora because I kept glancing at the top edge of my monitor expecting something to be there. Windows has a taskbar, a notification area, and about six other places to look for the song that is currently playing. None of them are the top of the screen.

So there's a pill now. It sits in the notch area (or where a notch would be), shows the album cover and a waveform while music plays, and opens into a small dashboard when you move the mouse up. Weather, notes, a timer, your calendar, a mirror from the webcam. The stuff you check for two seconds and then close.

The rest of the app grew out of that. Lyrics that move with the vocal, a wallpaper gallery that can set the desktop and the lock screen, a clock that lives behind your windows, and a settings window that stays out of the way until you need it.

## The pill

<img src="docs/island.png" alt="Melora's expanded island with the player, mirror, and weather" width="100%" />

It's one surface with a lot of states. A dot when nothing is happening. Cover and track info when something is. Hover peeks; click expands. From there you get the player, the forecast, a webcam mirror, notes, your next calendar events, tasks, a timer, and quick switches for the things Windows buries three clicks deep.

Volume and brightness get their own little bar when you press the keys. Timers count down in the pill and turn into an alarm. Headphones show their battery. A YouTube tab can show as a tiny player instead of hijacking the whole island. Drag it, resize it, or leave it centered; four themes, and it hides itself on fullscreen apps.

It also handles the unglamorous parts: media keys, per-app volume, output switching, charging state, screen lock state.

## Lyrics, word by word

<img src="docs/lyrics.jpg" alt="Melora's big-words lyrics style over album art" width="100%" />

Melora fetches synced lyrics from LRCLIB and falls back to whatever is embedded in the file. There are eight styles: plain Lines, Big Words, a Lens that focuses on the current line, Stars that scatter the words, a Terminal look, and three newer ones — Metro, which lays the words out as stations along a route, Wave, which carries them on a moving trace, and Collage, which cuts them into tumbled paper cards. Background can be black, white, the album cover, or an aura pulled from the artwork, and the text colour can come from the cover too.

If a player's clock runs ahead or behind, the Sync slider under Timing nudges every lyric surface — island preview, desktop, and lock screen — in hundredths of a second until the words land on the beat.

The point is that the current word is actually current. The lyric view is not a scrolling wall of text; it moves as the song does.

If a track has no lyrics, you can paste your own and they stay put.

## The lock screen

<img src="docs/lock.jpg" alt="Melora's lock screen with a clock, album art, player, and lyrics" width="100%" />

Melora Lock puts the same idea over your desktop: a clock, the cover, a compact player, and the lyrics if you want them. Seven clock faces, three sizes, sharp or blurred background, and a wallpaper that can rotate with the music. It can come on as a screensaver when you walk away.

## Wallpapers

<img src="docs/gallery.jpg" alt="Melora's wallpaper gallery with categories and a full-size preview" width="100%" />

A gallery with categories, a full-size preview, and one button that sends the picture to the desktop, the lock screen, or both. The artwork is a mix of ambient, clean, painted, illustrated, and space pieces; a handful are included with the app and the rest come with a licence.

Effects are separate: slow parallax, weather over the scene, and a beat glow that reacts to the music along the screen edges.

## Settings

<img src="docs/settings.png" alt="Melora's settings window with appearance and startup options" width="100%" />

One narrow window with search and a live preview for every page: Now Playing, Island, Lock Screen, Desktop, Lyrics, Sound, Beat Glow, Keys, Wallpapers, General. Album, Black, White, and Glass themes apply to the window, the island, the lock screen, and the sheets together.

The UI is its own process. It starts when you open it, talks to the background host over a named pipe, and exits when idle, so the tray app is not carrying a full XAML shell around all day.

## Install

Both downloads are self-contained Windows x64 builds. No .NET runtime and no Windows App SDK install.

| Download | Size | What it does |
| --- | --- | --- |
| [**Melora-1.0.11-Setup.exe**](https://github.com/TGFUKAUSIK/melora/releases/download/v1.0.11/Melora-1.0.11-Setup.exe) | 143 MB | Installs to `%LOCALAPPDATA%\Melora`, adds a Start Menu shortcut, and launches Melora. |
| [**Melora-1.0.11-win-x64.zip**](https://github.com/TGFUKAUSIK/melora/releases/download/v1.0.11/Melora-1.0.11-win-x64.zip) | 145 MB | Portable build. Extract anywhere and run `Melora.exe`. |

Or grab whatever is newest from [Releases](https://github.com/TGFUKAUSIK/melora/releases/latest).

**Portable, if you'd rather not install:** download the zip, extract it, run `Melora.exe`. Data lives in `%LOCALAPPDATA%\Melora.Data`.

**Installer:** run the setup, and Melora lands in `%LOCALAPPDATA%\Melora`. It works offline; the package is self-extracting.

> **SmartScreen:** the build is not code-signed yet, so Windows may say "Windows protected your PC". More info → Run anyway.

**Needs:** Windows 10 1809 or newer (or Windows 11), an x64 CPU, around 350 MB of disk, and internet for the gallery and update checks.

## Build it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The Windows App SDK bits come in through NuGet.

```powershell
git clone https://github.com/TGFUKAUSIK/melora.git
cd melora

dotnet build Melora.slnx -c Release
dotnet run --project src/Melora.App/Melora.App.csproj -c Release
```

For a portable folder:

```powershell
dotnet publish src/Melora.App/Melora.App.csproj -c Release -o out
```

Then run `out\Melora.exe`.

## How it is put together

Two processes. `Melora.exe` is the long-lived host: tray, island, media sessions, audio, wallpapers, hotkeys, startup, updates, and the pipe server. `MeloraUi.exe` is the WinUI 3 shell: settings, sheets, the tour, and the gallery. The host publishes state, the UI sends commands back, and closing the UI does not close the app.

| Project | What lives there |
| --- | --- |
| `Melora.App` | Background host, tray, island, updates, render tools |
| `Melora.Ui` | WinUI 3 shell, sheets, wallpaper gallery |
| `Melora.Core` | Settings, media model, lyrics, wallpaper catalog, IPC models |
| `Melora.Platform` | Named pipes, tray, audio sessions, wallpaper, startup, interop |
| `Melora.Rendering` | Direct2D/Direct3D for the desktop scene, effects, and clock |

```text
melora/
├─ assets/                 fonts, icons, sounds, bundled wallpapers
├─ src/
│  ├─ Melora.App/
│  ├─ Melora.Ui/
│  ├─ Melora.Core/
│  ├─ Melora.Platform/
│  └─ Melora.Rendering/
├─ Directory.Build.props
├─ Melora.slnx
└─ README.md
```

## Licence

Melora is released under the [Apache License 2.0](LICENSE). You can use, modify, and redistribute it, including commercially, as long as the licence text and the notices in [NOTICE](NOTICE) travel with it.

Bundled third-party assets keep their own licences: the fonts are under the SIL Open Font License, the key sounds have their own credits file, and downloaded gallery artwork follows the wallpaper service's terms.

## Notes

- The optional taskbar XAML helper, screensaver, and credential provider binaries are not part of this source tree.
- Gallery artwork is downloaded from the wallpaper service, so individual pieces can change or disappear.
- Melora is an independent app, not affiliated with Microsoft or Apple.

---

<div align="center">
  <sub>Built and curated by Kausik with .NET 10, WinUI 3, Windows App SDK, and Direct2D.</sub>
</div>
