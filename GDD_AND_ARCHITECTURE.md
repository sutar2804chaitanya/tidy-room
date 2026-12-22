# Tidy Room: Every Mess Has a Story — GDD, Architecture & Release Checklist

## 1. Screen Flow
```
[00_MainMenu]
   ├── Play Rooms ──> [LevelSelectPanel] (Levels 1-6 + Timed Mode Toggle) ──> [01_Gameplay]
   ├── Daily Challenge ──────────────────────────────────────────────────────> [01_Gameplay]
   ├── Decor Shop ──> [DecorShopPanel] (Spend coins on room decor)
   └── Scrapbook ───> [ScrapbookPanel] (View unlocked character memories)

[01_Gameplay]
   ├── HUD (Progress, Timer if Timed Mode, Rotate 90°, Hint, Clues, Home)
   ├── Interactive Room (Drag & Drop items, Scrub stains, Empty dustbins, Hidden story item, Optional Gentle Pet)
   └── ResultsPanel (Stars 1-3, Score Breakdown: Accuracy 50 / Clues 30 / Style 20, Before/After Slider, Replay / Main Menu)
```

---

## 2. Architecture Separation (`Core` vs `TidyRoom`)
* **`Assets/_Project/Scripts/Core/`** (Reusable in any 2D Unity mobile game)
  * `Core.DragDrop`: `DraggableItem2D`, `DropZone2D`
  * `Core.Save`: `SaveManager` (JSON offline persistence)
  * `Core.Audio`: `AudioManager` (music + SFX)
  * `Core.Services`: `IAdsService`, `IAnalyticsService`, `MockAdsService`, `MockAnalyticsService`
  * `Core.UI`: `SafeAreaFitter`
* **`Assets/_Project/Scripts/Game/`** (Tidy Room rules, data, and UI)
  * `TidyRoom.Data`: `LevelData`, `RoomItemData`, `ClueEntry`, `PlayerSaveData`, `Enums`
  * `TidyRoom.Gameplay`: `LevelManager`, `ScoringSystem`, `HintSystem`, `GentlePetController`, `BeforeAfterController`, `StainCleaner`, `DustbinController`, `HiddenStoryItem`, `RoomDecorDisplay`, `DailyChallengeManager`, `ProgressionManager`
  * `TidyRoom.UI`: `MainMenuUI`, `LevelSelectUI`, `GameHUD`, `ResultsUI`, `DecorShopUI`, `ScrapbookUI`

---

## 3. Art Asset List (2D Cartoon Portrait, 1080×1920)
* **Room Backgrounds (Messy + Clean pairs):** Bedroom, Kitchen, Bathroom, Living Room, Office, Kids' Room
* **Drop Zones / Furniture:** Wardrobe, Bookshelf, Desk, Toy Box, Bed, Dustbins, Dish Rack, Pantry, Fridge, Towel Rack, Sofa, File Cabinet, Color Toy Bins
* **Draggable Items:** Clothes (shirt, jeans, hoodie), Books, Stationery (pens, laptop, folder), Utensils/Plates/Groceries, Toiletries/Towels, Cushions/Decor, Toys, Trash items
* **Stains & Hidden Items:** Paint drip, coffee spill, soap foam, tea ring, ink blot, crayon smudge; 6 hidden memory items (concert ticket, recipe, postcard, polaroid, letter, crayon drawing)
* **Decorations:** Fairy lights, cozy rug, wall poster
* **UI:** Buttons, star icons, coin icon, clue card, scrapbook frame

---

## 4. Sound Asset List
* `bgm_cozy_loop`: Soft acoustic / lo-fi background loop
* `sfx_pickup`: Gentle pop when lifting an item
* `sfx_place`: Warm click/chime on valid drop
* `sfx_reject`: Soft wooden thud on invalid drop
* `sfx_scrub`: Gentle sponge/brush loop while cleaning stains
* `sfx_dustbin`: Crisp bag rustle when emptying dustbin
* `sfx_story`: Magical sparkle chime when finding a hidden memory
* `sfx_win`: Cheerful 3-note completion jingle

---

## 5. Google Play Store Release Checklist
1. **Replace Mock Services:** Implement `IAdsService` (e.g., Unity Ads / AdMob rewarded ads for extra hints only — never mid-level) and `IAnalyticsService` (Firebase / Unity Analytics).
2. **Android Player Settings:**
   - Package Name (`com.yourstudio.tidyroom`)
   - Default Orientation: **Portrait**
   - Scripting Backend: **IL2CPP**, Target Architectures: **ARM64**
   - Minimum API Level: **Android 7.0 (API 24)+**, Target API Level: **Automatic (highest installed)**
3. **Signing & Export:** Create a release **Keystore** in Publishing Settings and build an **Android App Bundle (.aab)**.
4. **Device Testing:** Test on a physical Android phone for touch drag-and-drop, stain scrubbing, notch `SafeAreaFitter`, offline save persistence, and rewarded ad flow.
