<div align="center">

<img src="docs/brand/logo.svg" width="140" alt="Logo: a hook whose shaft is a settings slider">

# DbD Settings Changer

An advanced settings editor for Dead by Daylight on Windows.

[![License: MIT](https://img.shields.io/badge/license-MIT-c4141f)](LICENSE)

**[Installer](../../releases/latest/download/DbD-Settings-Changer-Setup.exe)** · **[Portable zip](../../releases/latest/download/DbD-Settings-Changer-Portable.zip)** · [All releases](../../releases)

<img src="screenshots/graphics.png" width="900" alt="Graphics page">

<a href="../../stargazers"><img src="docs/brand/star.gif" width="900" alt="Like the app? Star the repo!"></a>

</div>

## What it does

Dead by Daylight keeps its settings in `GameUserSettings.ini` and `Engine.ini`. This app edits those files for you, including values the in-game menu does not offer.

- **Graphics:** render scale, twelve quality settings, each from Low to Awesome, and FSR and XeSS upscaling
- **Presets:** Super low, Balanced and Awesome in one click
- **FPS cap:** any value from 5 to 999
- **Audio, sensitivity and game options:** volume, mouse and controller sensitivity, stretched resolution, field of view, HUD and menu scale, gamma, language and more
- **Backups:** dated copies you can restore, kept apart for each store version
- **11 languages:** English, Deutsch, Español, Français, Italiano, Polski, Türkçe, Özbekça, Русский, 中文, 日本語

It works with the Steam, Epic Games Store and Microsoft Store versions.

## How to use

1. Download one of the two files. Neither needs .NET to be installed.
   - **Installer:** adds the app to the Start menu and needs no administrator rights.
   - **Portable zip:** unpack it anywhere and run the exe.
2. Launch Dead by Daylight at least once so that its config files exist, then close it.
3. Open the app, change what you like and press **Apply** (or <kbd>Ctrl</kbd>+<kbd>S</kbd>).

Nothing is written until you press **Apply**. Click **Unsaved changes** to see exactly which values will change. The first time it finds your game, the app makes a backup you can return to on the **Backups** page.

> [!NOTE]
> The files are not code-signed, so Windows SmartScreen may warn you the first time. GitHub lists a SHA-256 for each file on the release page.

Your backups are kept in `%LOCALAPPDATA%\DbD Settings Changer`, also after you uninstall the app.

## Good to know

- The game officially supports caps of 30, 59, 60, 90 and 120 FPS and may ignore other values.
- Game updates can rename or drop settings. A setting your version lacks is shown as "Not in your config file" and is left alone.
- Very high settings, such as a 200% render scale, put a heavy load on your graphics card.

## Screenshots

| | |
|---|---|
| ![Presets](screenshots/presets.png) | ![FPS cap](screenshots/fps.png) |
| ![Audio](screenshots/audio.png) | ![Sensitivity](screenshots/sensitivity.png) |
| ![Game](screenshots/game.png) | ![Backups](screenshots/backups.png) |

## Development

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The interface uses [Avalonia](https://avaloniaui.net), so it also builds and runs on Linux and macOS for development.

```bash
dotnet run --project src/DbdSettings.App
```

```bash
dotnet test
```

| Folder | Contents |
|---|---|
| `src/DbdSettings.Core` | INI editing, game detection, backups, presets, update check. No UI. |
| `src/DbdSettings.App` | The Avalonia app. Texts live in `Assets/Lang`, one JSON file per language. |
| `tests/DbdSettings.Tests` | Tests for the core and for the real window, run without a screen |
| `tools/DbdSettings.Screenshots` | Renders the pictures above: `dotnet run --project tools/DbdSettings.Screenshots -- screenshots` |
| `tools/smoke` | Tries the finished exe and the installer on a real Windows desktop in CI |
| `tools/package.sh` | Builds the installer and the portable zip on Windows. Needs [Inno Setup](https://jrsoftware.org/isinfo.php) 6.7 or later. |
| `installer` | The installer's script, its Uzbek texts and its pictures, drawn by `tools/render-installer-images.js` |

**Releasing:** raise `<Version>` in `Directory.Build.props` and merge to `main`. The release workflow runs the tests, builds the installer and the portable zip, tags the commit and publishes the release. The app compares its version with the latest release at startup.

## Authors

- **tenshi** ([@tenshi64](https://github.com/tenshi64)): original author
- **hexjasur** ([@hexjasur](https://github.com/hexjasur)): UI redesign and project refactor

Questions and ideas are welcome on [Discord](https://discord.com/invite/EY9uaqTS7Z) or in [Issues](../../issues).

## License

[MIT](LICENSE). The bundled Oswald font is under the [SIL Open Font License](src/DbdSettings.App/Assets/Fonts/OFL.txt).

This is an unofficial fan project. It is not affiliated with or endorsed by Behaviour Interactive. Dead by Daylight is a trademark of its owner. Use the app at your own risk.
