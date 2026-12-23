# Tidy Room verification

## Phase 2 on 23 December 2026

[Play Mode results](Captures/Phase2/PlayMode.txt) · [Home](Captures/Phase2/Room00.png) · [First note](Captures/Phase2/FirstFriend.png) · [Best friends](Captures/Phase2/Friend0.png) · [Missions](Captures/Phase2/Ready.png) · [Win](Captures/Phase2/Win.png)

Friends uses the existing campaign records. Each of eight characters has three notes. A first clear advances the friendship, a replay keeps the same rank, and Daily Tidy stays separate. The journal opens on the character from the furthest completed room. Missions shows today's login bonus and tomorrow's amount. A green badge marks available claims.

Both Windows Editor runs exited successfully using the existing scenes and disposable profiles. The campaign covered 24 rooms, all eight journals, daily replay, simulated expiry, weekly claims and reset. The collection run followed the journal opening change and checked the first two friendship ranks, replay, reload and a fresh Play Mode session. Unity measured zero text overflows across 1,493 campaign and 787 collection checks. Real midnight rollover and Android device behavior remain untested. No scenes or player packages were rebuilt.

## Previous verification

**22 December 2026 · Unity 6000.7.1f1 · Windows Editor**

[Play Mode gallery](Captures/index.html) · [Run summaries](Captures/PlayMode.txt) · [Art notes](Assets/_Project/Art/PolishSources.md) · [Remaining art](ART_NEEDED.md) · [Store kit](Store/TidyRoom-Store.zip)

The Play Mode runs used the two saved scenes and the existing 24 level assets. The main menu scene, gameplay scene and existing Android bundle have the same SHA-256 digests as before this pass. The existing bundle predates these changes.

## What the tests cover

PASS applies to the specific checks in each row. The editor renders the portrait captures with a camera target, canvas and safe area at the specified sizes. It drives UI controls through Unity’s EventSystem and sends screen positions through the gameplay input methods and 2D colliders. The runs use disposable profiles under `Logs/PolishQA/Saves` and leave player data alone.

| Spec | Check | Result | Evidence or limit |
|---|---|---|---|
| 0 | Scene references, results and level progression | PASS | The validator checked 24 definitions and both scene lists. The active results controller received every win and a timed loss. Rooms 1–23 advanced via Next Level and room 24 had no Next button. |
| 0 | Completion rule | PASS | The final stain and final item both triggered wins in separate runs. A full bin emptied automatically. A keepsake was optional. |
| 1 | Navigation | PASS | Home, My Rooms, story, start, pause, resume, restart, timed loss during a drag, replay and return all passed. The timed loss used a shortened clock. |
| 1 | Android Back and lifecycle | UNTESTED | Pause, resume and the editor restart path were exercised. Physical Back, backgrounding and Android process death need a device. |
| 2 | Portrait coverage and spacing | PASS | Gameplay at 1080 × 1920, 1080 × 2340, 1080 × 2400, 1080 × 2520, 720 × 1280, 1200 × 1600 and a simulated asymmetric cutout. Room bounds covered the viewport. Tray hits worked at the center and on both sides. |
| 2 | Readability | PASS | Dark backdrops and opaque illustrated cards. The full run made 1,253 label checks with no measured overflow. Each room displayed its own story and all of its clue descriptions. |
| 3 | Home and My Rooms | PASS | Verified chapter scrolling through Finale, locked cards, the 42% progress fill below the picture, three-star crown, completion check, pulse and next-room unlock animation. |
| 3 | Intro, HUD, pause and results | PASS | Inspected the hint price, balance, timer, goal cards, rotate state and large comparisons. Both the Win and Album sliders responded to a drag and the Before and After labels. The timeout panel showed one item placed out of 14 and cancelled the active drag. |
| 3 | Shop, Settings, Missions | PASS | Exercised all six purchases, an insufficient balance, putting away and redisplaying a purchase, both reward claims, settings persistence, and both answers to the reset prompt. The test added 500 coins only to the shop fixture. |
| 3 | Daily Tidy and streaks | PASS | The date selector opened the expected room. A win and replay paid 75 coins once. The test simulated consecutive and missed days and a new week. Natural midnight rollover remains untested. |
| 3 | Album and keepsakes | PASS | Each item rejected taps away from it and while paused. Each tap at its center unlocked one keepsake. All 24 before/after pairs and keepsakes reloaded from disk. Each photo is 840 × 840. |
| 4 | Drag and feedback | PASS | Exercised tray replenishment, wrong drops, pause during drag, lift, correct target glow, snap, landing bounce, pooled sparkles, mascot reaction, undo and rotation. The main pass checked 180 tray colliders at three points and made 259 raycast-verified UI presses. |
| 4 | Stars and cleaning | PASS | Tested mistake counts 0, 1, 2, 4 and 5 plus a paid hint. Verified stain hits, misses, pauses and fade, plus bin contents before cleaning and empty bins after the win. |
| 4 | Room Comes Alive | PASS | Warm lighting and pet preference checked across all 24 rooms. Tapped furniture and the cat. Opened stored-item previews in rooms 1, 8 and 18. Moved every equipped piece, tested the edge clamp and checked that a chair placement was saved for the bedroom only. Visits did not pay extra rewards. |
| 5 | Chapters and stories | PASS | All 24 rooms completed in order. All 36 alternate drops passed. All 50 campaign stains responded. Nora’s bathroom and the old washroom have separate stories and clues. The finale still allows free placement within the room. |
| 6 | Room art and effects | PASS | Checked the refreshed room paintings, 24 keepsakes, stains, bin, shadows, fairy lights and Pip in captured play. Stored items can be previewed on tap. [Optional animation frames](ART_NEEDED.md) remain separate. |
| 6 | Sound and music | PASS | The original 76.8-second loop loaded with looping on. Effects and music muted independently and settings survived reload. A source-audio sample across the loop point played without a noticeable gap. The source and effects are reproducible with `Tools/ComposeTidyRoom.cjs`. |
| 7 | Offline progress and room photos | PASS | Reloaded the save, decor positions, missions, keepsakes and JPG files from an isolated test directory. Confirmed that reset removed test photos and progress while preserving sound preferences. |
| 7 | Graphics and hot paths | PASS | Sprite Atlas V2 bound all 63 item sprites on one page. The Android import checks found ETC2 RGBA for the atlas, 8 ETC and 17 ETC2 room textures with no readback or mipmaps. Three pooled particle systems stayed at three. A scan of 14 runtime frame callbacks found no direct object searches. |
| 7 | Performance target | UNTESTED | The target is 60 FPS. A warmed-up loop of 1,000 calls to `MoveDrag` allocated zero managed bytes on the editor thread. It excludes rendering, animation, I/O and device overhead. Windows used RGB24 fallback for the room textures. Android memory, GPU timings and sustained FPS remain unmeasured. |
| 7 | Player and store release | UNTESTED | C# compiled with the Android defines and references. The existing project selects API 26 minimum, IL2CPP and ARM64. No new APK or AAB was made. Publisher identity and signing still use project defaults. |
| 8 | Gallery and store kit | PASS | Checked the dimensions and links for 86 original Play Mode captures. Verified every file in the ZIP against its source, including a 512 × 512 icon, eight 1080 × 1920 screenshots and the listing. |
| 8 | Physical phone | UNTESTED | ADB returned no attached devices. Actual touch, notches, vibration, Android audio output and sustained low-end performance still need hardware. |

## First play and furniture

A separate test entered Play Mode again and finished the bedroom with no shop purchases, paid hints or keepsake. It observed the idle wiggle, the shirt folding and entering storage, three stars, the light transition, Pip’s jump and an object animation returning to rest. The collection run made 58 control presses, tested 48 tray colliders and checked 731 labels without overflow.

Fairy Lights, Cozy Rug and Art Poster retain their existing prices. Reading Chair costs 100 coins, Daisy Table 80 and Sunset Lamp 60. Purchased items appear after cleaning to keep the puzzle targets clear. Move them by opening **Room Comes Alive** on the win card. Each room remembers its own placement. Leaving an edited room refreshes its after photo.

## Scope and reproduction

V2 supplies the room order, My Rooms grid and visual direction. The existing Home is the first interactive screen. There is no separate custom splash sequence. Notification settings store a preference only. OS notification delivery and a store upload were outside this pass.

Use the Unity editor with the project closed. Run each method in a separate process with `-batchmode`, `-projectPath`, `-logFile` and `-executeMethod`. Omit `-quit` so the runner can enter Play Mode and exit after the tests.

1. `TidyRoom.Editor.RoomFlowCheck.CheckCollection` checks partial progress, timed restart, the return animation, chapter scrolling and a new profile after restarting Play Mode.
2. `TidyRoom.Editor.RoomFlowCheck.Run` validates both saved scenes and checks the full campaign, timeout, Daily Tidy, album, mission rewards and isolated reset.

The runner outputs PNGs under `Logs/PolishQA`. The gallery contains the verified captures from both runs. Neither method regenerates the scenes.
