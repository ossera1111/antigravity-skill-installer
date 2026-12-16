# Antigravity Skills Installer

A lightweight, zero-dependency Windows desktop installer (`.exe`) that downloads and installs **876+ Antigravity agent skills** straight into your global Antigravity skills directory (`%USERPROFILE%\.gemini\config\skills`).

## Features

- **Single Standalone `.exe` (~60 KB)** — No Git, Node.js, or external runtime required on Windows 10/11.
- **Complete Skill Pack (876+ Skills)**:
  - Downloads all **874+ skills** directly from [`antigravity-awesome-skills`](https://github.com/benjaminasterA/antigravity-awesome-skills).
  - Includes **bundled extra skills** (`antislop` and `computer-use`) embedded directly inside the executable.
- **Safe Extraction**:
  - Automatically validates `skills/<name>/SKILL.md` directories and skips broken Windows symlink stubs.
  - Protects against path traversal.
  - Preserves existing custom skills by default (optional **Overwrite existing skills** toggle for updates).
- **Modern Dark UI**: Native WinForms dark interface with real-time download progress, live install/update/skip counters, activity log, and one-click folder access.
- **Unattended Mode**: Pass `--auto` to start installing immediately on launch.

## Quick Start

1. Download `AntigravitySkillsInstaller.exe` from **Releases** (or build it from source below).
2. Double-click `AntigravitySkillsInstaller.exe`.
3. Click **Install All Skills**.
4. Open a new chat or restart Antigravity to load all installed skills.

### Unattended CLI Launch

```powershell
.\AntigravitySkillsInstaller.exe --auto
```

## Build from Source (Windows)

Requires only the built-in Windows .NET Framework 4.x compiler (`csc.exe`) — no Visual Studio or .NET SDK needed:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This packages everything in `bundled-skills/` as an embedded resource and outputs `AntigravitySkillsInstaller.exe`.

## License

[MIT](LICENSE)
