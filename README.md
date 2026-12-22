![Dark Ages Space Saver · 0.1 Alpha · Windows x64 · Steam](docs/header.svg)

**English** · [Русский](README.ru.md)　|　[Prebuilt EXE](#exe) · [Presets](#modes) · [Restore](#restore) · [Build from Git](#build)

# Dark Ages Space Saver

[**⬇️ Download ZIP for Windows x64**](https://github.com/MAXiMusPipe/Dark-Ages-Space-Saver/releases/download/v0.1.0-alpha/DarkAgesSpaceSaver-0.1-alpha.zip) · [Release notes](https://github.com/MAXiMusPipe/Dark-Ages-Space-Saver/releases/tag/v0.1.0-alpha)

Free up disk space in DOOM: The Dark Ages. Preview how much space you can save by reducing texture detail. You can also shorten the startup video independently.

*Developed by MAXiMusPipe with AI assistance from OpenAI Codex.*

**0.1 Alpha** includes a profile for Steam Build ID `27066359` on Windows x64. The app requires .NET Framework 4.8 or later. Other builds may require a local analysis.

> [!WARNING]
> **The app modifies game files without keeping backups.** Fine details may look softer, especially at 1024 px. Restoring the originals through Steam may download tens of GB and overwrite other mods.

![Dark Ages Space Saver showing estimated savings for the 1024 preset](docs/preview-en.png)

*The screenshot uses sample data.*

<a id="exe"></a>
## 🚀 Run the prebuilt EXE

1. Download [DarkAgesSpaceSaver-0.1-alpha.zip](https://github.com/MAXiMusPipe/Dark-Ages-Space-Saver/releases/download/v0.1.0-alpha/DarkAgesSpaceSaver-0.1-alpha.zip). The **Source code** archive is for [building the app yourself](#build).
2. Extract the ZIP into its own folder. Close DOOM: The Dark Ages and its launcher. Wait for Steam to finish any downloads for the game.
3. Run `DarkAgesSpaceSaver.exe`. No installation, Python or .NET SDK is required. Use **RU / EN** to switch languages. The **GitHub** button opens this repository in your default browser.
4. Check the path at the top of the window. If detection fails, click **Find game** and select `DOOMTheDarkAges.exe` in the game folder.
5. Click **Verify** and wait for the archive checks to finish. If the build or archive tables have changed, the app asks before running a local analysis unless a matching cache exists.
6. Choose a [preset](#modes). Review the estimated savings at the top and temporary space required **on the game drive** at the bottom. Click **Optimize** and confirm. Keep the game closed and avoid updates until processing finishes.
7. Check the menus and play a familiar level. Look at weapons and nearby surfaces to see how much detail has changed.

<a id="modes"></a>
## 🎛️ Choose a preset

| Goal | What to select |
| :--- | :--- |
| Keep more fine detail | Leave **2048 px** selected under **Texture compression**. This is the default. |
| Save the most space | Choose **1024 px**. |
| Skip the logos before the menu | Click **Remove** under **Startup video**. |
| Shorten only the startup video | Click the active texture preset again to deselect it, then click **Remove**. |

The limit applies to the longer edge of affected textures. The app removes levels of detail above that limit from the archives. To go from **1024 back to 2048**, [restore the originals](#restore) first.

### 📊 Example savings

At 1024 px, the app estimated **37.57 GB** of savings on Steam build 27066359.

| Stage | Game folder size |
| :--- | ---: |
| Original installation | 103.92 GB |
| Estimated size at 2048 px | 84.74 GB |
| Estimated size at 1024 px | **66.35 GB** |

The 1024 px preset was tested in-game with the original startup video. Estimates depend on your installation. Here 1 GB = 2³⁰ bytes.

<details>
<summary><strong>🎬 How the startup video option works</strong></summary>

The app checks the original video's ID, size and SHA-256, then shortens it to one dark frame lasting 1/30 second. This preserves the archive entry and saves about 26.17 MiB. The shortened video passed a decoder check. Game launch with it still needs testing.

Without a Steam manifest, use **Find game** to select the EXE. Only video shortening is available in this case, subject to the same checks.

</details>

<a id="restore"></a>
## ↩️ Restore the original files

**Verify** checks the archive structure without changing game files. It does not restore files or verify every byte of texture data.

**Restore via Steam** asks Steam to verify the entire game. Close the game and launcher, click the button and confirm. Wait for Steam to finish downloading, then reopen the app. You can also start the check in Steam under **Properties → Installed Files → Verify integrity of game files**.

<details>
<summary><strong>🧰 Troubleshooting</strong></summary>

- **Build or archive tables changed.** Approve the local analysis to check available options. The app caches matching table signatures for future scans. If validation fails, optimization is unavailable.
- **Low disk space.** The app creates a temporary file for one archive at a time. Free up the amount shown at the bottom of the window on the game drive.
- **Processing stopped.** Completed changes stay on disk. Click **Verify** to check the current installation.
- **Missing textures or crashes.** Restore the originals via Steam. This also repairs the missing video entry if an earlier alpha deleted it.
- **No Steam manifest.** Use your platform’s file verification or reinstall the game to restore the original video.

</details>

<a id="build"></a>
## 🛠️ Build from Git

You need Windows x64, Git, PowerShell 7, .NET SDK 8 or later and .NET Framework 4.8. Run the following commands in PowerShell to build the [release source](https://github.com/MAXiMusPipe/Dark-Ages-Space-Saver/tree/v0.1.0-alpha) at tag v0.1.0-alpha. The main branch may contain newer changes.

```powershell
git -c core.autocrlf=false clone --branch v0.1.0-alpha https://github.com/MAXiMusPipe/Dark-Ages-Space-Saver.git DarkAgesSpaceSaver
Set-Location .\DarkAgesSpaceSaver
pwsh -NoProfile -File .\tda\build.ps1
```

The output is `dist\tda\DarkAgesSpaceSaver.exe`. Continue from [step 2](#exe), skipping extraction.

<details>
<summary><strong>🔍 How processing works</strong></summary>

One texture can have mip levels in multiple archives. The scanner checks archive tables against the built-in profile or cached signatures. It considers known stream IDs with matching sizes and checks that smaller mip levels are present in related archives.

</details>

[Scanner](tda/Scanner.cs) · [Source code](tda/) · [Profile](tda/index-v1-27066359.txt) · [Quick start EN / RU](tda/QuickStart.txt)

---

Unofficial project unaffiliated with id Software or Bethesda. No DOOM: The Dark Ages game archives are included.
