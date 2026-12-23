# Tidy Room placement audit

This records the first pass. [The follow-up visual pass](SURFACE_SCALE.md) updates sizing, mounting, controlled overlap, shelf calibration, tablet presentation and tests.

Unity 6000.7.1f1 • Android project • 23 furniture puzzles and one free packing room

## A. Findings and changes

The enabled scenes in `ProjectSettings/EditorBuildSettings.asset` are `Assets/_Project/Scenes/00_MainMenu.unity` and `01_Gameplay.unity`. The second scene reuses the 24 Level assets in `Assets/_Project/ScriptableObjects/Levels`. LevelManager creates the targets, pieces, stains, memories and bins. The project has no item prefab library to repair. Runtime SpriteRenderers and Collider2Ds handle drawing and picking. The puzzle does not use Rigidbody2D contacts or SortingGroups for support. Changing gravity or editing a physics material would leave the placement calculations untouched.

| Finding | Resolution |
|---|---|
| DropZone2D used the same rectangle for the player's gesture and for planning the final centers. A center in a shelf rectangle could be above or below the painted ledge. | Keep the gesture targets, dimensions and fit rules. Bind slots to 82 room/zone definitions, including containers and the shared board. Support a sloped edge, multiple rows and wall mounts. |
| Sprite bounds include transparent padding. Centered imports still had unequal margins, including roughly 18% below the bowl and 22% below the envelope. Folded and rotated pieces can have different footprints. | Measure opaque content offline. Project its bounds using the actual sprite pivot, final scale and rotation. Put the bottom midpoint on the support or the center on a mount. Check room containment and reserved footprints across targets before accepting. |
| The original edge shader could warp the painting inside the playable area when the camera fit changed. | Protect the central painting where the world coordinates land. Keep the orthographic camera, safe area and overlay HUD. |
| Pickup could trigger lift on a tap. Interrupted drags could retain temporary state and teardown could access a destroyed preview. | Preserve the grab point, require movement for lift, share the candidate between preview and release, and cancel safely on interruption. Keep the existing bounce, invalid return and undo. |
| Decor used nominal boxes and could be saved off its support or at the same depth as another piece. | Measure the visible art, enforce floor and wall regions, restore rejected moves and retain intentional rug and depth overlap. |
| The bin created a second visible sprite while the source was still shrinking. The previous bin picture was lost on undo. | Show the top stored item only after its original disappears. Track the stack through undo and discard. |
| Completed puzzle poses were absent from the progress record. | Save committed poses including identity, destination, position, scale, angle, order and storage state. Preserve distinct layouts and reuse identical snapshots. The existing album displays photos and a replay starts a new puzzle. |

No duplicate authored item or target IDs were found in the campaign. Different IDs can share a sprite. Scene-local registration now includes inactive instances before spawning. Conflicting saved decor records are retained and logged, and edits to an ambiguous ID are blocked. No profile cleanup or automatic deletion is performed.

## B. Change inventory

Paths below are relative to `Assets/_Project/Scripts`.

| File | Responsibility |
|---|---|
| Core/DragDrop/PlacementGeometry.cs | New shared sprite measurements, projections, support definitions, pointer plane, rectangle tests and render order constants. |
| Core/DragDrop/DropZone2D.cs | Bind support rows, apply category and zone permissions and check reservations. |
| Core/DragDrop/DraggableItem2D.cs | Drag lifecycle, live preview, folded and rotated contact, candidate search along the support and snapshot. |
| Core/DragDrop/PlacementAudit.cs | New Editor and development build diagnostics for identity, geometry, storage, previews, Z, HUD and ordering. |
| Core/UI/SafeAreaFitter.cs | Apply the shared HUD order. |
| Game/Gameplay/LevelManager.cs | Scene registration, spawning, event lifetime, metadata, validation, bin notification and completion record. |
| Game/Gameplay/DustbinController.cs | Sequence the contents display with the original animation and restore it on undo. |
| Game/Gameplay/RoomDecorDisplay.cs | Decor bounds, support checks, rendering, refresh and conflict protection. |
| Game/Gameplay/RoomComesAlive.cs | Post-win selection, invalid feedback, input cancellation and restoration. |
| Game/Data/PlayerSaveData.cs | Additive arrangement and item data for level progress. |
| Game/Gameplay/ProgressionManager.cs | Persist distinct arrangements alongside rewards and best scores. |
| Editor/PlacementGizmos.cs | New Scene view overlays and manual validation command. |
| Editor/TidyRoomLevelValidator.cs | Check IDs, support coverage, row counts and allowed categories. |
| Editor/RoomInteractionChecks.cs | Assert contacts, bounds, overlaps, previews, bin timing, invalid decor and saved poses. |
| Editor/RoomFlowCheck.cs | Advance the bin animation check over multiple frames during the campaign. |

Other paths are relative to the project root.

| File | Responsibility |
|---|---|
| Tools/MeasureRoomArt.ps1 | New offline PNG and prop atlas measurement tool. |
| Assets/_Project/Resources/Tidy/InkBounds.json | New normalized measurements for 64 item sprites and nine RoomGoods cells. |
| Assets/_Project/Resources/Tidy/Supports.json | New painted support lines and allowed categories by room and zone. |
| Assets/_Project/Resources/Tidy/RoomEdges.shader | Preserve registration when filling the screen edges. |
| PLACEMENT.md and PLACEMENT_AUDIT.md | Authoring notes and this report. |
| Captures/SupportAudit/Rooms0.png through Rooms3.png and PlayMode.txt | Contact sheets in campaign order and filtered Unity output. |

Accompanying Unity .meta files identify the new scripts and resources. No scene, Level asset, source sprite, import pivot, animation, audio file, package or project sorting layer was replaced.

## C. Editor and authoring

No manual pivot, collider, Canvas or sorting changes are required for either current scene. Keep the Default sorting layer in TagManager, the HUD in Screen Space Overlay at order 300, and the authored 1080 × 1920 canvas reference. The paintings draw at −20 and −19, decor above them, targets and bins at 1 and 2, placed items below stains, preview at 28 and drag at 30. Tray colliders are for acquisition. Support uses the projected ink rectangle. Room 24 uses the existing shared 9 × 8 grid with occupied cell masks.

For future rooms, configure the item's ID, category, allowed zone IDs, rotation and packing shape in the Level asset. Add one Supports.json record per room number and zone ID. The mask combines 1 shifted left by each allowed ItemCategory value. Each support line has world XY endpoints in ascending X and a slot count. Counts follow the existing slot order. Use Wall for center mounting and Shelf, Table or Furniture for bottom contact. Containers and free grids use empty lines. Compare the lines with the actual painting at game scale. Run `Tools/MeasureRoomArt.ps1` from the root after changing the source PNGs. Unmeasured sprites fall back to their full bounds.

Run **Tidy Room → Validate All Levels**. In Play Mode in 01_Gameplay, enable Scene gizmos and **Tidy Room → Placement → Show placement gizmos**. Select a draggable to see permitted targets in green and disallowed targets in red. Gray shows sprite bounds, cyan shows ink, blue shows enabled box colliders, magenta marks pivots and yellow marks contact and support lines. Red ink flags conflicts. Live preview tests remaining capacity and occupancy. Run **Validate active room** after animations settle. Editor and development builds also check startup and completion. Search the Console for `[Placement]` for scene, room, object identity, position, bounds, expected support and issue.

## D. Executed verification

Unity batch Play Mode ran against the existing project with an isolated test profile. Both `TidyRoom.Editor.RoomFlowCheck.Run` and `TidyRoom.Editor.RoomFlowCheck.CheckCollection` exited 0. The final logs contained no placement warnings or compiler errors. [Filtered output](Captures/SupportAudit/PlayMode.txt) includes both runs.

* Passed both saved scene references and all 24 definitions. Solved every room, checked final visible contacts and snap centers within 0.001 world units, containment, overlap, ordering, preview cleanup and completed poses on disk. Exercised 36 alternate destinations, undo, visible bin handoff, storage, rotation and the final drop after cleaning.
* Passed small shelf items, larger surface objects, wall pieces, floor decor, invalid wall and floor moves, edge rejection, adjacency, a rotated bar, offset pivot, L-shaped hole, occupied cells and repositioning. Packing simulations used 720 × 1280, 1080 × 2400 and 1200 × 1600. Layout captures also covered 1080 × 1920, 2340 and 2520 heights and a simulated safe-area inset.
* Passed timed loss, retry, daily, replay, room transitions, purchases, decor restoration, progression reload, album, rewards and clean Play Mode restart. Campaign checks included 288 raycast-tested control presses, 180 tray colliders at three points and 1,517 label checks with zero text overflows. The editor measured zero managed bytes for 1,000 steady drag updates.
* Earlier checks caught incorrect test assumptions about a purchase and the profile path. Both were corrected. Visual review caught the extra towel row in room 22 even though it passed numerical validation. The final campaign reran with a single rail. The separate collection run covers the bedroom and restart and preceded this last room 22 data change.

Reviewed completed rooms [1–6](Captures/SupportAudit/Rooms0.png), [7–12](Captures/SupportAudit/Rooms1.png), [13–18](Captures/SupportAudit/Rooms2.png) and [19–24](Captures/SupportAudit/Rooms3.png).

## E. Remaining limits

* ADB listed no device or emulator. No new Android player build, native touch, rotation, device suspend, haptics or GPU checks were performed. Editor pointer simulation and safe-area tests cannot establish hardware behavior.
* Furniture is painted into a single image. A stool or bed edge cannot occlude a movable rug independently. For example, the rug can cover part of the painted stool in room 10. Accurate foreground clipping there would require an artist-approved mask or a foreground sprite. The optional decor uses broad wall and floor regions, without a per-pixel map of windows and furniture. Room 24 deliberately permits free packing.
* Alpha threshold 96 and projected rectangles approximate solid artwork. Irregular grid shapes use cell masks. Tests cover the authored solutions and individual alternatives, without exhausting every possible sequence. No corrupted user profile was injected. The manual Scene overlay was compiled but has not been visually checked in an interactive Editor.
* Existing saves remain valid. There is no mid-level resume or interactive restoration of historical puzzle snapshots. Distinct completed layouts grow the profile over time. No history is pruned.

## F. Status

**Partially verified.** The Unity Editor campaign and restart checks passed. Hardware validation and art-specific foreground occlusion remain open.
