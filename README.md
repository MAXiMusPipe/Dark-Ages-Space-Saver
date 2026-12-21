![Dark Ages Space Saver · 0.1 Alpha · Windows x64 · Steam](docs/header.svg)

**English** · [Русский](README.ru.md)　|　[Windows EXE](#exe) · [Presets](#modes) · [Startup video](#startup-video) · [Restore](#restore) · [Build](#build)

# Dark Ages Space Saver

[**Explore the source preview**](#build) · [Quick start (EN / RU)](tda/QuickStart.txt)

Free up disk space in DOOM: The Dark Ages on Windows. Choose how much texture detail to keep and preview the savings before applying changes. Shortening the startup video is optional.

> [!WARNING]
> **The app modifies game archives without keeping backups.** Texture detail may decrease, and restoring the originals can require a large download and overwrite mods.

![Illustrated Dark Ages Space Saver interface showing the 1024 px preset and an estimated 37.57 GB saved](docs/preview-en.svg)

*Illustrated preview with estimates for Steam build 27066359.*

<a id="exe"></a>
## 📦 Run the prebuilt EXE

The Windows download is pending redistributable UI artwork. These steps apply if you already have the alpha package.

1. Extract `DarkAgesSpaceSaver-0.1-alpha.zip` into its own folder if you already have the alpha package.
2. Close the game and its launcher. Wait for Steam to finish any game update.
3. Run `DarkAgesSpaceSaver.exe`. The prebuilt EXE uses Windows .NET Framework and requires no .NET SDK. Use **RU / EN** to switch languages.
4. Check the detected game folder. If needed, click **Find game** and select `DOOMTheDarkAges.exe`.
5. Click **Verify** to check the archive structure without changing game files. If the Steam build or archive tables differ from the built-in profile and there is no matching cache, the app asks before analyzing the local tables. If validation fails, optimization is unavailable.
6. Choose a [preset](#modes) or the [startup video option](#startup-video). Review the estimated savings and temporary free space required on the game drive. Click **Optimize** and confirm. Keep the game closed until processing finishes.

<a id="modes"></a>
## 🎛️ Choose a preset

| Goal | What to select |
| --- | --- |
| Keep more fine detail | Choose **2048 px**. |
| Save more disk space | Choose **1024 px**. |
| Shorten only the startup video | Click the active portrait again to clear the texture selection, then choose **Remove** under **Startup video**. |

To switch back from 1024 px to 2048 px after optimization, [restore the originals](#restore) first.

### 💾 Estimated disk usage

| Setting | Before | After |
| --- | ---: | ---: |
| 2048 px | 103.92 GB | 84.74 GB |
| 1024 px | 103.92 GB | 66.35 GB |

Estimates are for Steam build **27066359**. Here 1 GB = 2³⁰ bytes. Actual savings depend on your installation. Texture optimization can reduce fine detail. The 1024 px setting was tested in-game with the original startup video.

<a id="startup-video"></a>
## 🎬 Startup video

Select **Remove** under **Startup video**, then click **Optimize** and confirm. To shorten only the video, clear the texture selection first.

The utility checks the original video's ID, size, and SHA-256. It replaces the video with one dark frame lasting 1/30 second while preserving its archive ID, saving about 26.17 MiB. The shortened video passed a decoder check. Game launch with it still needs testing.

If there is no Steam manifest, use **Find game** to select the EXE. In this case only video shortening is available, subject to the same checks.

<a id="restore"></a>
## ↩️ Restore the originals

The utility replaces archives individually and keeps no backups. If optimization stops midway, some archives may already have changed.

Click **Restore via Steam** and confirm, or use **Properties → Installed Files → Verify integrity of game files** in Steam. Steam may redownload a large amount of data and overwrite mods. If an older alpha deleted the video entry and the game crashes, verify the files before trying again. This also restores the original textures. For installations without a Steam manifest, use your platform's file verification or reinstall the game.

<a id="build"></a>
## 🛠 Build from source

> [!NOTE]
> This source preview is missing the UI resources required for a working build. A complete source package must include the required PNGs in `app/Art/` and the app's `tda/shield.ico` and `tda/shield.png`.

Use Windows x64, PowerShell 7, and the .NET SDK 8 or later. The script uses Windows .NET Framework assemblies under `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`. From the root of the complete source package, run the following command.

```powershell
pwsh -NoProfile -File .\tda\build.ps1
```

Find `DarkAgesSpaceSaver.exe` and `QuickStart.txt` in `dist/tda`. Once the build succeeds, continue from [step 2 of the launch instructions](#exe).

## 🔍 How it works

One texture can have mip levels in multiple archives. The scanner uses a built-in index for build 27066359 and can cache a local analysis for other builds. For those builds it selects only known stream IDs whose sizes match and whose smaller mip levels are present in related archives.

[Scanner source](tda/Scanner.cs) · [Quick start (EN / RU)](tda/QuickStart.txt)

---

Developed by MAXiMusPipe with AI assistance from OpenAI Codex. Unofficial project unaffiliated with id Software or Bethesda.
