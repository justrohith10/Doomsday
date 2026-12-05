# Doomsday (GTA VI PC Build)

A packaged Windows build and desktop launcher based on **CNF-Larp**, set up so anyone can extract and run the game without using command prompts or PowerShell.

No game files, keys, or saves are included.

## How to Install & Run

1. Get your own Xbox Series copy of the game (the folder containing `game_scarlett_master.exe`).
2. Download **`Doomsday-Release.zip`** from [Releases](../../releases) and extract it wherever you want (**SSD strongly preferred**, e.g. `D:\Games\Doomsday`).
3. Open **`DoomsdayLauncher.exe`**.
4. On the **Home** screen, the launcher will try to auto-find `game_scarlett_master.exe` (or click **Browse...** / **Auto-Find** to pick your GTA VI folder).
5. Pick **Series S** (recommended for 8 GB VRAM / 16 GB RAM) or **Series X**, then click **PLAY DOOMSDAY** (or **Play (Backup)** to run the unmodified `larp.exe`).

First launch compiles shaders into `cache\` and takes a few minutes. Saves, settings, and `logs\play.log` stay inside whatever folder you extracted the launcher into.

## In-Game Keys

- **`F9`** — Performance overlay (FPS, frame time, VRAM, RAM)
- **`F10`** — Upscaler & frame generation menu (DLSS / FSR, quality mode, sharpening, Reflex)

## 8 GB VRAM / 16 GB RAM Notes

- Use **Series S** in the launcher.
- If VRAM fills up, change **Stream Budget** from `default` to `2500` or `3000`.
- On 16 GB RAM systems, set your Windows page file to 32 GB to prevent out-of-memory crashes.

## Credits

- **CNF-Larp** and the upstream **VIctory** / **Leonida** contributors for the D3D12 translation layer, shader replacement, HLE, and memory-heap work.
- Licensed under [LICENSE](LICENSE).
