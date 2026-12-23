# Historical Tidy Room build notes

Use [the active V2 spec](GAME_SPEC_V2.md) and [setup guide](UNITY_SETUP_GUIDE.md) for current behavior. The following issues describe an earlier build.
Unity 6000.7.1f1, Android, portrait. Improve the existing project. Follow this spec exactly. Don't ask for design approval. Game flow comes first, then UI, then polish.

## 0. CONFIRMED BUGS (fix first)
- ResultsUI sits on the hidden results panel, so it never subscribes and no win or fail screen appears. Put it on an always-active object; hide only the child panel.
- Level lists in saved scenes are {fileID: 0}. Reload levels after EditorSceneManager.NewScene in the scene builder.
- Delete old assets Level_02_Kitchen, 03_Bathroom, 04_LivingRoom, 05_Office, 06_KidsRoom, 07_ArtStudio, 08_Greenhouse.
- Win = all items placed AND all stains cleaned. The dustbin empties itself. Hidden object is a bonus, never required.

## 1. FLOW
Splash → Home → Level Map → Level Intro → Gameplay → Win or Time's Up → Next Level / Replay / Home.
Android Back closes the top popup; in gameplay it opens Pause.

## 2. STYLE (canvas 1080x1920, safe area)
Cute, glossy, puffy casual game, like polished tidy-up games. Original art only.
Colours: pink #FF6FAE, purple #8B5CF6, blue #3BA7FF, green #4ED164, yellow #FFC93C, cream #FFF6E9, text #4A2C5E.
Font: Fredoka or Baloo 2 (OFL) with TextMeshPro, white text with dark purple outline and shadow.
Buttons: pill shape, vertical gradient, white top shine, darker 10 px bottom edge. Press: scale 0.92 then spring back, with click sound.
Popups: cream, 48 px corners, ribbon title, scale 0.7→1 with overshoot, dark backdrop.
Nothing may be a plain rectangle.

## 3. SCREENS
SPLASH: logo drops and bounces, loading bar, cat waves. Max 2 s.
HOME: animated room background, drifting sparkles, breathing cat.
 Top: coin pill, star pill, Settings.
 Centre: "Tidy Room" logo floating gently.
 Bottom: large pulsing PLAY (current level number), then Daily, Shop, Scrapbook icon buttons.
LEVEL MAP: vertical winding path, 8 room sections with picture banners, 3 round nodes each. Locked = grey with lock; current = bouncing with cat; done = stars. Back button. Auto-scroll to current.
LEVEL INTRO: room picture, level name, item count, character clue, START, Close.
GAMEPLAY:
 Top: Pause, "Level N", coin pill, progress bar "5 / 8".
 Below: 3 goal cards (category icon, placed/total); checkmark when complete.
 Middle: room. Bottom: item tray area clear of buttons.
 Bottom bar: Undo, Hint (cost 20 coins, shows count), Rotate (only if the selected item rotates), Clue.
PAUSE: Resume, Restart, Home, Music and Sound switches.
WIN: "Congratulations!" ribbon, 3 stars pop one by one, confetti, happy cat, coins fly to the coin pill, before/after slider, NEXT LEVEL (big), Replay, Home. After level 24: "All rooms tidy!" and Home.
TIME'S UP (timed only): sad cat, items placed, Try Again, Home.
DAILY: one level per date, +75 coins once a day, shows "Done for today".
SHOP: cards for Fairy Lights 50, Cozy Rug 75, Art Poster 100: Buy → Owned → Equip. Equipped items appear in rooms. Not enough coins = shake and message.
SCRAPBOOK: 8 polaroid cards, locked until that room's hidden object is found.
SETTINGS: Music, Sound, Vibration, Hints, Reset Progress (with confirm).

## 4. GAMEPLAY FEEL
- Drag: item lifts (scale 1.15, shadow, slight tilt), follows finger slightly above it, valid target glows.
- Correct: flies to slot, squash and stretch, sparkles, "+10", chime; every third in a row shows "Great!".
- Wrong: shake, soft buzz, returns. Cat looks puzzled.
- 6 s idle: a remaining item wiggles; on level 1 an animated hand shows the move.
- Stains: scrub with finger, fade with bubbles.
- Containers (wardrobe, fridge, cupboard, toy box, dustbin): open, item shrinks in and disappears, close, counter +1.
- Shelves and racks: upright, fixed slots, fully inside the shelf.
- Bed, desk, sofa, table: item stays visible resting on the surface.
- Stars: 3 = at most 1 mistake and no hint; 2 = at most 4 mistakes; otherwise 1.

## 5. LEVELS (use existing sprites)
Order: Bedroom, Kitchen, Bathroom, Living, Office, Kids, Studio, Garden; 3 levels each.
Level 1 of a room: 8 items, 1 stain. Level 2: 11 items, 2 stains, one rotation task. Level 3: 14 items, 3 stains, clue rule, optional timer 150 s.
- Bedroom: shirt_blue, jeans, hoodie→wardrobe; novel, sketchbook, notebook→bookshelf; pens→desk; plushie, pillow→bed; paper_ball→bin.
- Kitchen: plate_stack→dish rack; spatula→counter; spice_jar, pasta_box→pantry; milk_carton→fridge; peel_trash→bin.
- Bathroom: bath_towel→towel rail; toothbrush→sink; lotion, shampoo→shelf; rubber_duck→tub; tissue_trash→bin.
- Living: cushion_1, throw_blanket→sofa; remote→table; potted_plant→corner; snack_wrapper→bin.
- Office: laptop, stapler, pens→desk; client_folder, notebook→shelf; sticky_trash→bin.
- Kids: blocks→block box; plushie, dino_plush→toy basket; novel→shelf.
- Studio: brushes, palette→work table; canvas→easel; paint_jars→shelf; rag_trash→bin.
- Garden: watering_can→tool stand; terracotta_pot, seed_packets→potting bench; sun_hat→hook; dry_leaves→compost.
Repeat items to reach counts. View each room image and put slots on real furniture. If a target doesn't exist in the picture, add a matching prop.

## 6. ART AND SOUND
Needed: clean and messy version of 8 rooms, open/closed containers, UI buttons and panels, icons, stars, coin, lock, logo, cat (idle, happy, puzzled, sad), particles.
Generate them in one consistent glossy cartoon style, transparent PNG. If you have no image tool, tell me before building the UI and write each prompt in ART_NEEDED.md.
Music plus sounds for click, pick, place, wrong, scrub, coin, star, win, fail.

## 7. CODE AND RELEASE
Reusable Core: drag and drop, rotation, grid snapping, level generation, audio, tween, ads, analytics. Tidy Room rules stay in Game.
Ads and analytics: interfaces with mocks; show no fake ads in release builds.
Saved progress, offline, 60 fps, app icon, API 24+, IL2CPP, ARM64, AAB.

## 8. DONE MEANS
Ask me to close Unity; compile and rebuild in batch mode. In Play Mode, finish levels 1→2→3 using Next Level, lose a timed level, and press every button. Screenshot every screen and fix overlaps. List anything untested or missing. Save progress in TASKS.md.

## 9. DO NOT STOP EARLY
- Work in this order: section 0, art (section 6), flow, gameplay, UI, levels, polish.
- After each part, compile, run it, take screenshots and compare them with this spec. Fix every mismatch yourself before moving on.
- A task is done only after it has been tested. "Code written" is not done.
- Keep a PASS/FAIL table in TASKS.md for every item in sections 0-8. Continue until all are PASS.
- Stop only if you need something from me (close Unity, a missing tool, a key). Ask once, then carry on with other work.
