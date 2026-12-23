<p align="center">
  <img src="Store/Icon.png" alt="Tidy Room Icon" width="120" />
</p>

<h1 align="center">Tidy Room: Every Mess Has a Story</h1>

<p align="center">
  A relaxing 2D portrait room-organization & cleaning makeover puzzle game for Android, built with <strong>Unity 6.7 LTS</strong>.
</p>

---

## Screenshots

| Home Hub | MY ROOMS Collection | Kitchen | Bathroom |
| :---: | :---: | :---: | :---: |
| <img src="Store/05-Home.png" alt="Home Screen" width="200" /> | <img src="Store/01-My-Rooms.png" alt="MY ROOMS" width="200" /> | <img src="Store/02-Kitchen.png" alt="Kitchen Level" width="200" /> | <img src="Store/03-Bathroom.png" alt="Bathroom Level" width="200" /> |

| Kids' Room | Story Album | Café | Win Celebration |
| :---: | :---: | :---: | :---: |
| <img src="Store/04-Kids-Room.png" alt="Kids Room" width="200" /> | <img src="Store/06-Album.png" alt="Story Album" width="200" /> | <img src="Store/07-Cafe.png" alt="Cafe Level" width="200" /> | <img src="Captures/Win-1920.png" alt="Win Screen" width="200" /> |

---

## Key Features
- **24 Progressive Levels across 6 Themed Chapters:** *Cozy Home*, *Busy Family*, *Creative Spaces*, *Dream Home*, *Special Places*, and *Story Finale*.
- **Smart Tactile Placement:** Drag, drop, rotate, and snap items into `Container` (wardrobes, toy boxes, dustbins with live counters), `Shelf` (upright fixed shelf slots), and `Surface` (beds, desks, tables) zones.
- **Cleaning & Polish:** Scrub stains with progress feedback, placement sparkles, confetti celebrations, mascot reactions (`Pip`), and relaxing SFX & music.
- **Clues, Stories & Makeover:** Read character habit clues, find hidden keepsakes for your Story Scrapbook, buy & equip decorations in the Shop, and compare messy vs. clean rooms with the Before/After wipe.
- **Daily Retention & Offline Play:** Daily Challenge, Daily Streak, Weekly Missions, optional Timed Mode, and full offline JSON save persistence.

---

## Project Structure
- `Assets/_Project/Scripts/Core/` — Reusable `Core` systems (DragDrop, PackingGrid, CameraController2D, SaveManager, AudioManager, HapticManager, VFX, SafeAreaFitter, Ads/Analytics interfaces).
- `Assets/_Project/Scripts/Game/` — `TidyRoom` data models (`LevelData`, `PlayerSaveData`), gameplay systems (`LevelManager`, `ScoringSystem`, `HintSystem`, `ProgressionManager`), and `TextMeshPro` UI.
- `Assets/_Project/Scripts/Editor/` — One-click level/scene builders (`TidyRoomSceneBuilder`, `TidyRoomLevelGenerator`) and automated validators (`TidyRoomLevelValidator`, `RoomFlowCheck`, `RoomPackingChecks`).
- `Assets/_Project/Scenes/` — `00_MainMenu.unity` and `01_Gameplay.unity`.
- `Assets/_Project/ScriptableObjects/Levels/` — Data-driven `Level_01.asset` through `Level_24.asset`.
- `Store/` — App icon, store screenshots, and Play Store listing copy.

---

## How to Run & Build (Unity `6000.7.1f1`)
1. Open this repository folder in **Unity Hub** using **Unity 6.7 LTS (`6000.7.1f1`)** with **Android Build Support**.
2. Open `Assets/_Project/Scenes/00_MainMenu.unity` and press **Play** (use `1080x1920` Portrait in the Game view).
3. To rebuild levels/scenes non-destructively, use the top menu: **Tidy Room → Setup Complete Project (Levels + Scenes)**.
4. To export for Google Play: **File → Build Profiles → Android → Switch Platform → Build** (`Portrait`, `API 24+`, `IL2CPP`, `ARM64`, `.aab` App Bundle).

---

## Licenses
Third-party font and asset licenses are documented in [LICENSES.md](LICENSES.md).
