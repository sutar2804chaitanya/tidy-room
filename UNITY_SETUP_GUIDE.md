# Tidy Room: Every Mess Has a Story — Unity Editor Setup Guide

This guide walks you through turning the scripts in `Assets/_Project/Scripts/` into a working Android game in Unity (Windows PC).

---

## 1. Open in Unity Hub
1. Open **Unity Hub** → **Add** → **Add project from disk** → select `c:\Users\Alphabin\Desktop\Tidy Room`.
2. Choose the latest **Unity LTS** (e.g., Unity 2022.3 LTS or Unity 6 LTS) and open the project.
3. In the **Game** view, set the aspect ratio to **9:16 Portrait** (e.g., `1080 x 1920`).
4. Go to **Edit → Project Settings → Player → Android → Resolution and Presentation**:
   - **Default Orientation**: `Portrait`
5. Go to **Edit → Project Settings → Player → Other Settings**:
   - **Active Input Handling**: `Both` (or `Input Manager (Old)`) so `OnMouseDown` / `Input.mousePosition` work in both Editor and Android touch.

---

## 2. One-Click Project Setup (Levels 1–6 + Both Scenes)
1. In the top Unity menu bar, click **Tidy Room → Setup Complete Project (Levels + Scenes)**.
2. This single click automatically:
   - Generates all 6 `LevelData` assets in `Assets/_Project/ScriptableObjects/Levels/` (`Level_01_Bedroom` through `Level_06_KidsRoom`).
   - Creates `Assets/_Project/Scenes/00_MainMenu.unity` and `Assets/_Project/Scenes/01_Gameplay.unity` with all managers, Canvas/SafeArea, buttons, sliders, toggles, and Inspector references wired up.
   - Adds both scenes to **File → Build Settings**.
3. Open `Assets/_Project/Scenes/00_MainMenu.unity` and press **Play**!

You can select any `.asset` file in `Assets/_Project/ScriptableObjects/Levels/` in the Inspector to add real cartoon sprites (`sprite`, `backgroundMessy`, `backgroundClean`) or tweak clues, zones, stains, and items without writing code.

---

## 3. Quick 30-Second Prototype Test (Optional)
1. Create a new 2D scene (`File → New Scene → 2D`).
2. Create an empty GameObject (`Ctrl+Shift+N`), name it `Prototype`.
3. Drag `BedroomPrototypeBootstrap.cs` onto it and press **Play**.
4. Drag the 8 items into their zones, select an item to use **Rotate 90°**, and test the win state.

---

## 4. Scene 1: `00_MainMenu`
Create `Assets/_Project/Scenes/00_MainMenu.unity` and add:

1. **Managers** (empty GameObjects at root):
   - `ProgressionManager` → attach `ProgressionManager.cs`.
   - `AudioManager` → attach `AudioManager.cs` + two `AudioSource` components (assign `musicSource` and `sfxSource`).
   - `DailyChallengeManager` → attach `DailyChallengeManager.cs`, set **Challenge Pool** size to `6`, and drag `Level_01_Bedroom` through `Level_06_KidsRoom` into the list.
2. **Canvas** (`UI → Canvas`):
   - Set **Canvas Scaler → UI Scale Mode** to `Scale With Screen Size` (`1080 x 1920`, Match `0.5`).
   - Add a child Panel `SafeAreaPanel` (stretch anchors 0..1) with `SafeAreaFitter.cs`.
3. **Panels inside `SafeAreaPanel`**:
   - **MainMenuPanel** (`MainMenuUI.cs`):
     - Wire `Daily Challenge Manager`, `Coins Text`, `Daily Status Text`, `Pet Toggle`, `Sound Toggle`, `Music Toggle`.
     - Connect **Play** button → `MainMenuUI.OnPlayPressed` (or open `LevelSelectPanel`).
     - Connect **Daily Challenge** button → `MainMenuUI.OnDailyChallengePressed`.
   - **LevelSelectPanel** (`LevelSelectUI.cs`):
     - Add `Level_01_Bedroom` .. `Level_06_KidsRoom` to `Levels` list.
     - Add 6 Level buttons calling `LevelSelectUI.SelectLevelByIndex(0..5)` and a **Timed Mode** toggle calling `LevelSelectUI.SetTimedMode(bool)`.
   - **DecorShopPanel** (`DecorShopUI.cs`):
     - Add items to `Catalog` (e.g., `fairy_lights`, `cozy_rug`, `desk_plant`) and wire buttons to `BuyDecorByIndex(0..n)`.
   - **ScrapbookPanel** (`ScrapbookUI.cs`):
     - Wire `Stories List Text` to display unlocked hidden story memories.

---

## 5. Scene 2: `01_Gameplay`
Create `Assets/_Project/Scenes/01_Gameplay.unity` and add:

1. **Main Camera**:
   - Projection: `Orthographic`, Size: `5.5`, Position: `(0, 0, -10)`.
2. **Gameplay Controllers** (empty GameObjects):
   - `LevelManager` → attach `LevelManager.cs` (assign `Level_01_Bedroom` as fallback `Current Level` for direct Play testing in the Editor).
   - `HintSystem` → attach `HintSystem.cs` and drag it into `LevelManager.hintSystem`.
   - `GentlePetController` → attach `GentlePetController.cs` and drag it into `LevelManager.petController`.
   - `BeforeAfterController` → attach `BeforeAfterController.cs` and drag it into `LevelManager.beforeAfterController`.
3. **Canvas** (`Scale With Screen Size`, `1080 x 1920`) + `SafeAreaPanel` (`SafeAreaFitter.cs`):
   - **HUD** (`GameHUD.cs`):
     - Assign `Level Manager`, `Progress Text`, `Status Text`, `Timer Text`, `Clue Text`, and `Clue Panel`.
     - Wire **Rotate**, **Hint**, **Clues**, **Restart**, and **Home** buttons to `GameHUD`'s public methods.
   - **ResultsPanel** (`ResultsUI.cs`):
     - Assign `Level Manager`, `Before After Controller`, `Panel Root`, `Stars Text`, `Score Breakdown Text`, and `Before After Slider` (`Min 0`, `Max 1`).
     - Wire **Replay** → `ResultsUI.OnReplayClicked` and **Main Menu** → `ResultsUI.OnMainMenuClicked`.

---

## 6. Build Settings & Android Export
1. Open **File → Build Settings**.
2. Add `00_MainMenu` (index `0`) and `01_Gameplay` (index `1`).
3. Click **Switch Platform → Android**.
4. In **Player Settings → Other Settings**:
   - Set **Scripting Backend** to `IL2CPP` and check **ARM64** (required for Google Play).
   - Set **Minimum API Level** to Android 7.0 (`API 24`) or higher.
5. Click **Build** (APK for testing) or **Build App Bundle (AAB)** for Google Play.
