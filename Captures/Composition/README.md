# Tidy Room composition pass

## Images

The comparison images use the most recent saved Unity captures before this pass. No separate screenshot attachment was available. Each side uses the same center crop of the 1080 × 1920 render. The full portrait images show the actual completion UI.

| Bedroom | Comparison | Full portrait |
|---|---|---|
| 16 | [Before and after](Compare16.png) | [Updated](After16-1920.png) |
| 13 | [Before and after](Compare13.png) | [Updated](After13-1920.png) |
| 01 | [Before and after](Compare01.png) | [Updated](After01-1920.png) |

[Other rooms](OtherRooms.png) shows the living room, kitchen, bathroom, study and studio. [Portrait checks](Portrait.png) shows rooms 10, 12, 13 and 16 across the columns. Rows are 720 × 1280, 1080 × 1920, 1080 × 2400 with a simulated inset and 1200 × 1600.

## What changed

The largest bear sits slightly forward. Smaller bears flank it at different depths. The pillows lean against the headboard. The pink pieces are the original folded blankets, grouped on the other side of the mattress. All resting angles are authored, so a replay uses the same poses for the same slots.

Paths are under `Assets/_Project` unless otherwise stated.

| Changed file | Purpose |
|---|---|
| Scenes/01_Gameplay.unity | Stores the contact shadow tint and opacity on LevelManager. |
| Scripts/Game/Gameplay/LevelManager.cs | Passes the scene's contact shadow settings to puzzle items. |
| Scripts/Core/DragDrop/DraggableItem2D.cs | Aligns the folded or original art during preview and settling. Reuses the drag halo for a small surface-aligned contact shadow. Resets the shadow on undo and pickup. |
| Scripts/Core/DragDrop/PlacementGeometry.cs | Projects the measured lower silhouette for upright tilted artwork. Retains conservative top and side collision bounds. |
| Scripts/Editor/RoomInteractionChecks.cs | Verifies final angles, contact shadow visibility, mounted exceptions and undo cleanup. |
| Resources/Tidy/Supports.json | Stores the group positions, spacing, available size, supported art and front-to-back order. |
| Resources/Tidy/InkBounds.json | Records normalized lower contours from the original artwork. |
| Tools/MeasureRoomArt.ps1 at project root | Generates those contours offline from opaque pixel edges. No Android texture readback is needed. |

The following 17 files in `ScriptableObjects/Levels` have updated slot rotations.

| Setting | Files |
|---|---|
| Bedrooms | Level_01.asset, Level_13.asset, Level_16.asset |
| Living rooms | Level_04.asset, Level_19.asset, Level_23.asset |
| Kitchens | Level_02.asset, Level_07.asset |
| Bathrooms | Level_03.asset, Level_06.asset, Level_22.asset |
| Studies | Level_09.asset, Level_11.asset, Level_20.asset |
| Studios | Level_10.asset, Level_12.asset, Level_21.asset |

No prefabs exist in the project. The gameplay scene instantiates the level data. No source artwork, room dimensions, menu scene, save format or UI was changed. No manual Unity setup is required.

## Verification

The first outline-aware run exposed a blocked pillow in room 16. The adjusted depth and spacing passed the full campaign with the original overlap rules. See [Unity results](PlayMode.txt) for the individual checks. No physical Android device or emulator appeared in ADB. The screenshots are Editor renders. The existing flat room art still limits foreground masking, particularly where the optional rug meets the painted studio stool.
