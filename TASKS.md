# Tidy Room V2 verification

Unity 6000.7.1f1 on Windows, 22 December 2026. V2 replaces the winding map and tier order. PASS covers only the evidence named in its row. FAIL includes missing, partial and unverified work.

| Section | Check | Status | Evidence or gap |
|---|---|---|---|
| 0 | Scene references and level count | PASS | Batch regeneration validated both scenes and 24 assets. The generator moves old tier assets by GUID into numbered slots. |
| 0 | Results, Next Level and final room | PASS | Play Mode completed rooms 1–24 in sequence and verified that room 24 hides Next. |
| 0 | Completion rules | PASS | Test left stains until after placement, checked for premature results and pending bins, and skipped the optional memory in 23 rooms. |
| 1 | Home, Rooms, Intro, Start, Pause, Clues, win, Replay, timeout and Home | PASS | Automated button events and Back handler. Timer shortened in memory. |
| 1 | Splash and native Android Back | FAIL | No dedicated splash flow. Hardware Back untested. |
| 2 | Portrait layout | PASS | Review renders at 1080 × 1920, 1080 × 2340 and 1080 × 2400. Captures use an offscreen camera and a canvas at the reference width. |
| 2 | Typography and full UI polish | FAIL | Default TMP face remains. Some screens still use the earlier blue theme. No cutout or physical-screen checks. |
| 3 | Home and room selection | PASS | Home and chapter grid rendered. Checked room 1 unlocked and room 2 locked on fresh progress. |
| 3 | Collection states | PASS | Returned after a three-star win. Verified crown, check, next unlock, card scale change, pulsing play and scroll to Finale. Scroll set programmatically. The progress bar shows the best fraction cleaned in that room. |
| 3 | Pause and settings | FAIL | Pause, resume via Back, sound preference and settings open/close checked. Reset confirmation and full toggle coverage remain. |
| 3 | Daily reward guard | PASS | Injected daily context and replayed the same room. Total increase was 75 coins. |
| 3 | Calendar and missions | PASS | Forced previous week, checked reset, completed threshold and claimed each mission twice. Only first claim succeeded. |
| 3 | Other retention | FAIL | Real date rollover, first-launch streak on consecutive days, daily selector and persistent saves after app restart untested. |
| 3 | Shop | FAIL | Bought and unequipped fairy lights. Remaining purchases, feedback and decor placement need review. |
| 3 | Album and hidden items | PASS | Found the optional item in room 5. Comparison images existed on each win. Opened album from Home and captured both photos. Tests use in-memory photos. |
| 3 | Results polish | FAIL | Before/after mask verified at 33 percent. Star timing, coin flight and every failure state need review. |
| 4 | Drag, tray, undo and rotation | PASS | Sent screen coordinates through collider hit tests and drag methods. Verified at most six unique visible tray slots, undid first placement, used Rotate on sideways remotes. |
| 4 | Touch and feedback | FAIL | No physical gestures or haptics verified. Scrub steps were invoked directly. Teddy smile checked on first placement in each room. Fold, wiggle, sounds, effects and star boundaries need manual QA. |
| 5 | Room order and completion | PASS | All 24 numbered V2 rooms loaded and completed with automated valid placements. See Captures/PlayMode.txt. |
| 5 | Individual room polish | FAIL | Repeated props and shared mechanics remain. Garden and café use ordered drops. Mystery uses an ordered clue sequence. Old House changes to a restored bathroom. Free decorating is bounded to the room. |
| 6 | Original artwork | FAIL | See ART_NEEDED.md for low-resolution frames, reused sprites and remaining art prompts. |
| 6 | Sound | FAIL | No listening test. Some actions share sounds. |
| 7 | Android release configuration | FAIL | Unity reports API 26 minimum. API 24 unavailable. Default publisher identity and debug signing require release configuration. |
| 8 | Store files | PASS | Checked a 512 × 512 icon and eight 1080 × 1920 screenshots. Listing draft in Store/Description.md. |
| 8 | Device QA | FAIL | ADB returned no devices. No device installation, frame timing, signing or Play upload verified. |

## Android bundle

PASS for local build and archive inspection. Builds/TidyRoom.aab is 52,641,377 bytes and contains the Android manifest, classes.dex, libunity.so and libil2cpp.so for arm64-v8a. The build uses Unity's default debug signing and publisher information. Do not submit it as a production release.

## Reproduction

Close the project in the editor before launching a batch process. Run Unity with the project path, -batchmode and -executeMethod TidyRoom.Editor.RoomFlowCheck.RebuildAndRun. Omit -quit because the runner exits after the Play Mode checks. It regenerates the scenes and captures. The test uses an isolated in-memory save and synthetic input. Captures/Room00 is Home, Room99 is the collection, Room28 is the album and Room01–Room24 are gameplay.

For a local bundle use -batchmode -buildTarget Android -executeMethod TidyRoom.Editor.TidyRoomSceneBuilder.BuildAndroidBundle -quit with the same project path. The output location is Builds/TidyRoom.aab.
Run TidyRoom.Editor.RoomFlowCheck.CheckCollection separately for the three-star return and scroll test. Room30 and Room31 show the unlocked Kitchen and Finale.
