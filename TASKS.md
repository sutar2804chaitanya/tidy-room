# Tidy Room: `GAME_SPEC.md` Audit & Task Table

> Rules: Never mark an item `PASS` without testing it.

| Section | Item | Status | Notes |
|---|---|---|---|
| **0. Bugs** | `ResultsUI` on always-active object (`ResultsController`) | **PASS** | Verified in `01_Gameplay.unity` (`m_IsActive: 1`), `ResultsPanel` (`m_IsActive: 0`) |
| **0. Bugs** | No `{fileID: 0}` level lists in saved scenes | **PASS** | Verified GUIDs in `00_MainMenu.unity` and `01_Gameplay.unity` |
| **0. Bugs** | Delete old `Level_02_Kitchen`..`Level_08_Greenhouse` assets | **PASS** | Deleted `.asset` & `.meta`; exactly 24 levels remain |
| **0. Bugs** | Win = all items placed AND all stains cleaned; dustbin auto-empties | **FAIL (Untested)** | Code fixed in `LevelManager.CheckCompletion`; needs Unity batchmode rebuild + Play Mode test |
| **1. Flow** | Splash → Home → Level Map → Intro → Gameplay → Win/Timeout | **FAIL** | Missing 2 s Splash screen and Level Intro popup |
| **1. Flow** | Android Back (`Escape`) closes top popup / opens Pause in gameplay | **FAIL (Untested)** | Wired in `LevelManager.Update()`; needs Play Mode test |
| **2. Style** | Fredoka / Baloo 2 OFL rounded font with outline & shadow | **FAIL** | Logged in `ART_NEEDED.md`; currently using default TMP LiberationSans |
| **3. Screens** | Gameplay HUD: 3 goal cards, Undo, Hint (20 coins), Rotate (conditional) | **FAIL (Untested)** | Code updated (`TrySpendCoins(20)`, `rotateButtonObj`); needs rebuild + test |
| **3. Screens** | Pause: Resume, Restart, Home, Music & Sound switches | **FAIL** | Pause has Resume/Restart/Home; Music/Sound switches still in Settings |
| **3. Screens** | Win: "Congratulations!", star pop, coin count-up, confetti, Next/Replay/Home | **FAIL (Untested)** | Built & verified YAML; needs Play Mode visual verification |
| **3. Screens** | After level 24: "All rooms tidy!" and Home | **FAIL (Untested)** | Code updated in `ResultsUI.cs`; needs Play Mode test |
| **3. Screens** | Daily: once per date, +75 coins, "Done for today" | **FAIL (Untested)** | Guard added in `MainMenuUI.cs`; needs Play Mode test |
| **3. Screens** | Shop: Buy → Owned → Equip; equipped items appear in rooms | **FAIL (Untested)** | `ToggleEquipDecor` added in `ProgressionManager`, `DecorShopUI`, `RoomDecorDisplay` |
| **3. Screens** | Scrapbook: 8 polaroid cards locked until hidden item found | **FAIL** | Currently shows story text list |
| **3. Screens** | Settings: Music, Sound, Vibration, Hints, Reset Progress (confirm) | **FAIL (Untested)** | `ResetProgress()` + `OnResetProgressConfirmed()` added in code; needs UI confirm button |
| **4. Feel** | Drag lift (1.15, tilt), snap squash/stretch, "+10", 3-in-a-row "Great!" | **FAIL (Untested)** | Implemented in `DraggableItem2D.cs` & `LevelManager.cs` |
| **4. Feel** | 6 s idle wiggle on remaining item; Level 1 hand guide | **FAIL (Untested)** | Implemented in `DraggableItem2D.WiggleHint()` & `LevelManager.Update()` |
| **4. Feel** | Stars: 3 = ≤1 mistake & no hint; 2 = ≤4 mistakes; else 1 | **FAIL (Untested)** | Implemented in `ScoringSystem.cs` |
| **5. Levels** | Exact 8 / 11 / 14 items, 1 / 2 / 3 stains, 150 s timer | **FAIL (Untested)** | Updated in `TidyRoomLevelGenerator.cs`; needs batchmode rebuild + validator |
| **6. Art** | Cat mascot states, clean vs messy rooms, open/closed containers | **FAIL** | Image generation quota exhausted (HTTP 429); logged in `ART_NEEDED.md` |
| **6. Sound** | Music + click, pick, place, wrong, scrub, coin, star, win, fail | **FAIL (Untested)** | Added all 8 WAV SFX + `bgm_cozy.wav` in `ProceduralAudioGenerator.cs`; needs batchmode rebuild |
| **7. Code** | Shared Core, interfaces, 60 fps, API 24+, IL2CPP, ARM64, AAB | **FAIL (Untested)** | Added `Application.targetFrameRate = 60` in `ProgressionManager.Awake()` |
| **8. Verify** | Batchmode compile + validator + Play Mode test 1→2→3 + screenshots | **FAIL** | `Temp\UnityLockfile` is currently LOCKED — close Unity to run |
