# Keepsill · Room Stories

[Visual gallery](index.html) · [Campaign results](Campaign.txt) · [Fresh profile results](Tutorial.txt) · [Asset register](../../LICENSES.md)

## Decision

Suitable for internal playtesting. Hold public distribution. The build uses a debug certificate and the default publisher identity. The previous application ID, com.DefaultCompany.TidyRoom, is pinned to keep existing Android installations on the same save path. The QA APK runs separately as local.keepsill.playcheck. Signing keys and publisher details were not provisioned.

Keepsill is a proposed product name. A limited exact-name search found no matching game. This does not establish trademark availability, originality of every legacy asset, or worldwide clearance. The wordmark uses Baloo 2 and the new icon represents a letter on a windowsill at sunset. The old internal namespace, folder, development menus and historical captures remain.

## Implementation

| Area | Files and changes |
| --- | --- |
| New players | Game/UI/PipGuide.cs follows the current item, actual target and actual stain using LevelManager and TutorialHandPointer. The guide only intercepts Skip. It reacts to valid placements, tolerates mistakes and lets players finish independently. GameHUD.cs displays the free hint state, then 20 coins. |
| Tutorial state | Game/Data/PlayerSaveData.cs and Game/Gameplay/ProgressionManager.cs persist guide stage, contextual tips, hint use and gift claim. Profiles predating the guide are treated as returning players. The level 1 win grants 50 extra coins even if guidance was skipped. Settings replay keeps the claim and hint state. Resetting the entire profile starts a new profile. |
| Saves | Core/Save/SaveManager.cs writes through a temporary file, retains a backup, quarantines malformed JSON and attempts recovery. Windows retains the previous Tidy Room data directory when an existing save is present. Existing level IDs and arrangements are used. |
| Win and memories | ResultsUI.cs animates the new badges and coins toward the totals. Players can tap a discovered keepsake in Room Comes Alive to recall the room's own story. MainMenuUI.cs adds replay and daily help. RoomComesAlive.cs and RoomDecorDisplay.cs vary the light, order of furniture arrival and floor defaults. Saved decor positions retain priority. |
| Depth | BeforeAfterController.cs, LevelManager.cs and Resources/Tidy/ForegroundBands.json reuse narrow strips of the original paintings over placed artwork in rooms 10, 12 and 17. This addresses selected easel and display edges. Other painted furniture still has no independent foreground. Room 24 remains free decorating. |
| UI | RoomSprites.cs and RoomArt.cs resolve both currencies centrally. RoomTextureImport.cs imports single sprites. HomeNavigation.cs uses the badges in Profile. LevelSelectUI.cs fades unearned stars and limits reveal time steps. The existing shop, home, missions, win and gameplay HUD use shared artwork. The unused old atlas cells remain in the source sheet. |
| Android | ProjectSettings.asset, 00_MainMenu.unity, TidyRoomSceneBuilder.cs and KeepsillLauncher.cs update branding, Android launcher layers, fallback and the isolated build entry point. The two original scenes and the LevelData spawning architecture remain. No full project generation or prefab migration was performed. |
| Tests | RoomFlowCheck.cs and RoomInteractionChecks.cs exercise profiles, guide stages, UI raycasts, restored memories, foreground presence, progress, capture and restart. Release builds exclude these Editor tests. |
| Store and records | PLAY_STORE_LISTING.md, Store/Description.md, Icon.png, eight screenshots and the store archive have been refreshed. GAME_SPEC_V2.md is current. GAME_SPEC.md is historical. UNITY_SETUP_GUIDE.md describes this actual project. LICENSES.md indexes all 160 art, sound and font files. |

## Test evidence

The campaign exercised two saved scenes, 24 levels, 15 alternate destinations, 50 stain hits, adjacent and rotated shapes, tray hits, mistakes, undo, hints, clue panels, all optional memories, timeouts, replay, purchases, album, shop, daily and weekly rewards, profile reset and save reload. Each room was photographed. The capacity view includes temporary alternate previews. It does not put objects back on screen after they have been stored.

The fresh-profile suite tested the moving hand, wardrobe fold, stain-first completion, Hint, Undo, first gift, Skip, Settings replay, gift deduplication, restart, unlock animation and daily preferences. A deliberately truncated fixture recovered the backup. That test emits an expected invalid-save warning for repair-fixture.json. No existing player save was used as a fixture.

On the Android 17 API 37 emulator, the 1080 × 2400 screen displayed Home and the bedroom story. ADB sent taps and swipes through Android input. The player could retry a bad drop, fold a shirt, scrub, request the free hint, find the ticket, place the remaining seven items, open the restored memory and advance to the kitchen. After force-stop and launch, three stars, 215 coins and room 2 remained. The balance was 115 starting coins including login, 50 room coins and 50 welcome coins. The first pass included the cold relaunch. After the hand timing, foreground, landing and packaging fixes, a second clean emulator session ran the rebuilt APK from home through the bedroom, memory recall and the kitchen unlock. The dark startup screen persisted for over ten seconds under emulation. Check cold start on physical devices.

During development the run exposed a premature bin expectation when cleaning first, a slow-frame journal reveal, overlapping chair and table defaults, memory caption overflow and a stock Android launcher fallback. These were corrected. [Launcher images extracted from the AAB](Launcher.png) show the actual layers and fallback.

The local social suite passed streak, ranking, tie, scope, invite and cap checks using an in-memory service. There is no public scoring service. Public invitations, competition, showcases, seasonal rooms and live events are outside this build.

## Open checks

- No physical Android handset was connected. ARM64 translation and software graphics in the emulator cannot establish a phone frame rate. Confirm 60 FPS, thermal behavior, memory, gesture feel, haptics, battery, audio and real cutouts on target devices.
- All 17 WAV files were scanned for silence and full-scale samples. None were silent or contained full-scale samples. Listening and similarity clearance remain outstanding. The font notices are included. Confirm rights for 108 inherited files and 18 generated derivatives with legacy references. No player interviews, paired playtests or comprehensive third-party comparison were performed.
- The same purchased furnishings are shared between rooms. The reveal varies without replacing owned furniture. Some narrow slots still require smaller props than the tray. Storage uses the existing peek animation. Hand-painted doors and drawer states are not supplied. Free decorating can still place an object away from furniture.
- Test upgrading a real prior installation, interruption while writing, full storage, Android release signing and store upload separately. Backup recovery was tested on a deliberately damaged fixture only.
- The editor logs reported a Unity licensing access-token refresh issue. Local builds and Play Mode continued. The active social prototype still accepts client-originated scores. Keep it offline until the backend can verify results.
