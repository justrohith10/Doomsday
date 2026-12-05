<h1 align="center">DOOMSDAY — GTA VI PC Launcher &amp; Build</h1>

<p align="center">
  <strong>A clean, one-click green-and-black launcher and compatibility build for running GTA VI (Xbox Series files) on Windows PCs — no command prompt or coding knowledge required.</strong>
</p>

<p align="center">
  <a href="#quick-start-no-coding-needed">Quick Start</a> •
  <a href="#controls--in-game-menus">In-Game Controls</a> •
  <a href="#recommended-settings-mid-range-8-gb-gpus">8 GB GPU Guide</a> •
  <a href="#credits--license">Credits &amp; License</a>
</p>

> [!IMPORTANT]
> **No game files, keys, or saves are included.** You must provide your own copy of the Xbox Series game folder containing `game_scarlett_master.exe`.

---

## Quick Start (No Coding Needed)

1. Go to the **[Releases](../../releases)** page on the right and download **`Doomsday-Release.zip`**.
2. Right-click **`Doomsday-Release.zip`** → **Extract All** into a folder (for example `D:\Games\Doomsday`).
3. Double-click **`DoomsdayLauncher.exe`**.
4. Click **`Browse...`** and select the folder containing your **`game_scarlett_master.exe`**.
5. Leave **Console Profile** on **`Series S (Recommended 8GB)`** if you have an 8 GB graphics card (like an RTX 4060 / 3070) and 16 GB RAM.
6. Click **`PLAY DOOMSDAY`**.
   - *(First launch takes a few minutes while shaders compile into `cache\`; subsequent launches are much faster.)*
   - Need the untouched upstream binary? Click **`Play (Backup)`** right next to it.

---

## Controls & In-Game Menus

| Key | What it does |
|---|---|
| **`F9`** | Toggles the **Performance Panel** (live FPS, frame time, VRAM & RAM usage) |
| **`F10`** | Opens the **Graphics Menu** (DLSS / FSR upscaler, Quality/Performance mode, Sharpening, Frame Generation, NVIDIA Reflex) |

---

## Recommended Settings (Mid-Range 8 GB GPUs)

| Option in Launcher | Recommended Value | Why |
|---|---|---|
| **Console Profile** | `Series S` | Much lower VRAM & RAM usage than Series X |
| **Frame Rate Cap** | `60` (or `40` / `30` for steadier pacing) | Sets the frame target in `options.ini` |
| **Stream Budget (MB)** | `default` (or `2500`–`3000` if VRAM fills up) | Prevents out-of-VRAM stutters/crashes on 8 GB cards |
| **Skip Intro** | Checked | Jumps straight past the intro video |

All **saves (`data\`)**, **shader caches (`cache\`)**, and **logs (`logs\play.log`)** are stored cleanly inside the extracted `Doomsday` folder.

---

## Building From Source (Optional)

- **Launcher (`DoomsdayLauncher.exe`):** `.NET 8.0 SDK` (`dotnet publish -c Release -r win-x64 --no-self-contained` inside `launcher-src\`).
- **Runtime (`doomsday.exe`):** `Rust` (`cargo build --release --locked` inside `src\`).

---

## Credits & License

- **Core Compatibility Layer & Shader Translation:** Built by the **CNF-Larp** developers and upstream **VIctory** / **Leonida** open-source contributors. All D3D12 translation, HLE, shader replacement, and memory-heap engineering belongs to them.
- **Doomsday Packaging & Launcher:** Custom green-and-black WPF `.exe` launcher (`DoomsdayLauncher.exe`), beginner-friendly defaults, and local window captioning, with the original `larp.exe` preserved as `Play (Backup)`.
- **License:** Provided under the open-source license in [LICENSE](LICENSE).
