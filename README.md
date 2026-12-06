# Doomsday (GTA VI Multi-Build PC Launcher)

A packaged Windows launcher and compatibility bundle supporting multiple builds in one place, set up so anyone can extract and run without using command prompts or PowerShell.

No game files, keys, or saves are included.

## Included Builds

Select which runtime to launch from the **Build / Launcher** dropdown on the **Home** screen:
1. **`Doomsday (CNF)`** — Custom build based on CNF-Larp
2. **`CNF-Larp (Backup)`** — Unmodified upstream `larp.exe`
3. **`VIctory-NVIDIA (11.28)`** — `trustno1-coder/VIctory-NVIDIA` (`v2026.11.28.03`) with DLSS & Frame Gen
4. **`Foxhound (v0.8.2)`** — `readmet3xt-lab/foxhound` (`v0.8.2`)

## How to Install & Run

1. Get your own Xbox Series copy of the game (the folder containing `game_scarlett_master.exe`).
2. Download **`Doomsday-Release.zip`** from [Releases](../../releases) and extract it wherever you want (**SSD strongly preferred**, e.g. `D:\Games\Doomsday`).
3. Open **`DoomsdayLauncher.exe`**.
4. On **Home**, the launcher will try to auto-find `game_scarlett_master.exe` (or click **Browse...** / **Auto-Find**).
5. Pick your **Build**, **Console Profile** (**Series S** recommended for 8 GB VRAM / 16 GB RAM), and click **PLAY**.

## Saves, Drag-and-Drop Import & Save Fix

- Open the **Saves** tab to **Drag & Drop a save `.zip`** directly into the launcher (automatically backs up current saves, fixes container folder hashes, and installs the save).
- If the game shows a save or autosave error, click **Fix** (on **Home** or **Saves**) to back up your saves, clean leftover temp folders, repair any mismatched container hashes, and reset a stuck autosave slot.

## In-Game Keys

- **CNF / Doomsday:** `F9` (Performance overlay) · `F10` (Upscaler / DLSS / FSR / Frame Gen menu)
- **VIctory-NVIDIA:** `F1` (Settings menu) · `F3` (Stats overlay)

## 8 GB VRAM / 16 GB RAM Notes

- Use **Series S** in the launcher.
- On 16 GB RAM systems, set your Windows page file to 32 GB to prevent out-of-memory crashes.

## Credits

- **CNF-Larp**, **VIctory-NVIDIA** (`trustno1-coder`), **Foxhound** (`readmet3xt-lab`), and upstream **VIctory** / **Leonida** contributors.
- **NVIDIA DLSS / Streamline** (`bin\streamline\`, `bin\dlss\`) and **AMD FidelityFX FSR** (`bin\fsr\`) under their respective licenses.
- Licensed under [LICENSE](LICENSE).
