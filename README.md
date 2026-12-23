# Bilingual Video Player

Windows 10/11 (x64) video player with a movable transcript and English/Arabic screens.
C# / .NET 10 / WPF / LibVLC.

## Get the setup EXE from GitHub
1. Create an empty repository, then in this folder:

       git init -b main
       git add .
       git commit -m "First version"
       git remote add origin https://github.com/YOUR-NAME/YOUR-REPO.git
       git push -u origin main

2. Open the **Actions** tab, open the finished run and download **BilingualPlayer-Setup**.
3. For a public release: `git tag v1.0.0` then `git push origin v1.0.0`.

If you upload through the website instead, make sure the hidden `.github` folder is included.

## Build on your own PC
Install the .NET 10 SDK and Inno Setup, then run `powershell -ExecutionPolicy Bypass -File build.ps1`.
The installer appears in `dist/`. It includes the .NET runtime and LibVLC.

## Layout
- `src/VideoPlayer.Core`: transcript parsing and settings (no UI)
- `src/VideoPlayer.App`: WPF screens, view models, LibVLC playback, resources
- `tests`: unit tests for Core
- `installer/setup.iss`: Inno Setup script

General settings bind directly to `AppSettings`, so there is no separate SettingsViewModel.

## Notes
- LibVLC is LGPL and some plugins are GPL. Review this before distributing commercially.
- The installer is unsigned, so Windows SmartScreen will warn until you sign it.
