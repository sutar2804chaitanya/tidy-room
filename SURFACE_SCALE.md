# Tidy Room visual placement pass

## Visual evidence

The three external screenshots were unavailable in this conversation. The comparisons use the project's previous 1080 × 1920 Unity captures and fresh Play Mode captures from the same rooms. Both sides show the same central square at the same magnification. The full updated phone captures include the HUD.

| Room | Comparison | Full portrait | Change |
|---|---|---|---|
| 16 | [Before and after](Captures/SurfaceScale/Compare16.png) | [Bedroom](Captures/SurfaceScale/After16-1920.png) | Pillows occupy the headboard row. Bears and folded blankets rest on the mattress in front. |
| 13 | [Before and after](Captures/SurfaceScale/Compare13.png) | [Bedroom](Captures/SurfaceScale/After13-1920.png) | Separate pillow and foreground rows with different capacity and clearance. |
| 10 | [Before and after](Captures/SurfaceScale/Compare10.png) | [Studio](Captures/SurfaceScale/After10-1920.png) | Paint jars stand on the shelf. Brushes hang on the pegboard. Palettes rest on the sloping desktop. Larger framed paintings occupy the easel. |
| 12 | [Before and after](Captures/SurfaceScale/Compare12.png) | [Studio](Captures/SurfaceScale/After12-1920.png) | Three pictures fit the slanted board. Palettes and paint jars share the worktop under the pegboard. |

The pink bedroom pieces are folded throw blankets in the shipped level data. Their source art and identity are unchanged.

## Root causes and implementation

The two scenes are 00_MainMenu and 01_Gameplay. LevelManager creates unparented puzzle pieces with SpriteRenderers and BoxCollider2Ds from Level_01 through Level_24. There are no project prefab assets to adjust. All 64 item PNG imports have centered pivots at 100 pixels per unit. Tray colliders handle touch acquisition. The orthographic camera, overlay Canvas and saved progression are separate from the furniture sizing calculation.

1. The old custom slot planner packed squares in the gesture rectangle, shrank them for unrelated neighbors, then moved them to a painted line without recalculating their size. Tray size, duplicate multipliers and transparent padding compounded the shrinkage. Painted surfaces now partition their own width. A single uniform factor fits the final rotated ink rectangle to its sprite target, 94% of the seat width and available height. The lower size limit rejects undersized candidates. Folded art uses its own measured bounds.
2. A category and zone match did not distinguish picture mounts from worktops or bedding rows. Each row can filter by original sprite name. Its anchor is either the visible center for a mount or the bottom midpoint for a standing piece. Both supported palette destinations lead to the same physical worktop. Reservations prevent double use. The preview shows the computed ink rectangle. The landing pulse preserves aspect ratio and contact.
3. Fixed slot order was unrelated to visual depth. Rows now specify draw order. Only rows explicitly marked layered on the same support can overlap, and the foreground must stay below the middle of the rear item. Other visible bounds remain disjoint. Room 24 retains cell occupancy and the container animation is unchanged.
4. On tablets the outermost strip of the painting stretched into unused width. The shader now preserves horizontal scale and shades the surplus space outside the painting. Ceiling and floor extensions remain outside the playable region.

## Files and authoring

All script paths below are under `Assets/_Project/Scripts`.

| File | Change |
|---|---|
| Core/DragDrop/PlacementGeometry.cs | Size catalog, row filters, clearance, mount mode, depth and permitted occlusion. |
| Core/DragDrop/DropZone2D.cs | Plan seats directly from supports, filter candidates, aim hints and position target glow. |
| Core/DragDrop/DraggableItem2D.cs | Uniform ink fit, support contact, preview rectangle and anchored landing animation. |
| Core/DragDrop/PlacementAudit.cs | Check scale, overhang, row membership and allowed depth overlap. |
| Game/Gameplay/LevelManager.cs | Bypass legacy square planning for painted supports and use the row for guidance. |
| Game/Gameplay/HintSystem.cs | Aim paid hints at an available compatible row and show its label. |
| Editor/PlacementGizmos.cs | Display individual placement envelopes, compatibility and depth-aware conflicts. |
| Editor/TidyRoomLevelValidator.cs | Require valid scale profiles, rows, clearance and draw orders. |
| Editor/RoomInteractionChecks.cs | Check landing contact, proportions, scale limits, containment, depth and completion captures. |
| Editor/RoomFlowCheck.cs | Verify projected aspect ratio and safe-area containment on resized displays. |

Under `Assets/_Project/Resources/Tidy`, `Supports.json` is the serialized room configuration for this pass. It contains 39 display size profiles and 82 zone records, including containers and free placement. `RoomEdges.shader` handles the extra tablet width. No scene, prefab, original art, Level asset or profile was rewritten by this pass. The earlier audit and placement guide link here.

To add a supported sprite, use its original sprite name for the size ID and set target and minimum longest visible edge in world units. Each line has X and Y endpoints, count, vertical clearance, depth, optional art names, optional hint label, mounted and layered flags. Row counts follow the authored slot count. Existing custom slot angles apply in row order. Run **Tidy Room → Validate All Levels** and inspect **Tidy Room → Placement → Show placement gizmos** in Play Mode. No current manual pivot, collider, sorting layer or Canvas edit is required.

## Verification and limitations

[Unity output with measured rectangles](Captures/SurfaceScale/PlayMode.txt) • [Portrait captures](Captures/SurfaceScale/Portrait.png)

* Unity 6000.7.1f1 ran RoomFlowCheck.Run against the existing scenes and returned 0. Both scene references, 24 level definitions, 24 solutions, 36 alternate destinations, 50 stain hits, 180 tray collider checks, 288 control presses and 1,553 label checks passed. No placement warning or shader error appeared. The run checked saved placements, profile reload, rewards, replay, timed loss, daily, preview cleanup, invalid return, rotation and packing. It did not exhaust all possible sequences.
* RoomFlowCheck.CheckCollection returned 0 including restart, inventory, decor movement, replay and disk reload. This ran before the final tablet-only shader adjustment. The full campaign ran again after that change. Intermediate failures exposed a room 13 bear clearance issue, an old animation test expecting stretched art, and a missing no-argument glow overload. Each was corrected before the passing runs.
* Portrait sheet columns show rooms 10, 12, 13 and 16. Rows show 720 × 1280, 1080 × 1920, 1080 × 2400 with simulated inset, and 1200 × 1600. The test checked projected bounds and aspect ratios. At 1080 × 1920 the room 10 jar group measures about 135 pixels wide, the palettes 164 pixels wide and the brushes 167 pixels tall. Room 16 pillows measure about 126 pixels across and the bears about 94 pixels high.
* ADB reported no device or emulator. Native touch, device GPU performance and an Android player build remain unverified. The Editor reported lifecycle analyzer warnings for PackingGrid and deprecated DEVELOPMENT_BUILD checks. No manual Scene view gizmo inspection was performed.
* The furniture remains painted into flat backgrounds. The optional post-win rug can cross the painted stool in room 10. A separate foreground cutout or occlusion mask would be needed to place the stool legs in front of that rug. Room 24 deliberately allows free placement. Existing album photos and saved arrangements were retained. New results use the revised layout.
