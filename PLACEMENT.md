# Tidy Room placement

## Existing levels

See [the visual scale pass](SURFACE_SCALE.md) for current support authoring, screenshots and depth rules. It supersedes the earlier square sizing and uniform overlap rules in the original audit.

Rooms 1–23 use furniture targets. The drop rectangle selects a target and the support lines in `Supports.json` define contact with the painting. The planner uses available slots and measured sprite bounds. A full target rejects the drop. Containers still fold or shrink items into storage. Undo releases the reservation before rebuilding the tray. See [the placement audit](PLACEMENT_AUDIT.md) for authoring and diagnostics.

Room 24 uses a single 9 × 8 board across its categories. Its width comes from the gameplay camera's design width. The cell under the dragged item determines the target. Occupied cells reject the drop. Use Undo to return the last item to the tray and try another position.

## Authoring a packing puzzle

1. For a packing box, set a surface zone's position and size in world units and set its **Grid Size** to positive column and row counts. All pieces that can collide in that box should share the same zone. Keep separate boxes disjoint. For one room-wide board, set the level's **Room Grid** instead. That option overrides individual grids. Choose an aspect ratio that fits between the HUD and tray.
2. Set each item's valid zone IDs. Leave **Footprint** empty for one cell. Otherwise list each occupied integer cell once, measured from the lower left of the upright artwork. A horizontal three-cell bar uses (0,0), (1,0), (2,0). An L uses (0,0), (1,0), (0,1). The top-right cell remains available.
3. Match the artwork's full sprite rectangle to the footprint bounds. Leave unoccupied cells transparent. Use a full-rect sprite without extra outer padding. Multi-cell pieces fit their full rectangle to the rotated cell extent. The mask is authored explicitly and is not inferred from opaque pixels. Use square grid cells for undistorted quarter turns.
4. Enable rotation for pieces that can turn. Grid pieces rotate in 90-degree steps. Existing room puzzles that require straightening an item retain that rule.

The drag uses a ray through the active camera onto the item's plane. The grip offset is relative to the sprite centre. In a regular grid, the candidate origin is the nearest integer cell origin to the dragged bounding rectangle's lower-left corner. The preview reads occupancy without claiming it. Release repeats the check, reserves all cells together and aligns the rotated sprite centre to the target. Green marks a valid drop and red marks rejection. The tray collider is a touch target. It does not determine grid occupancy.

## Verification

Run the existing Unity batch methods `TidyRoom.Editor.RoomFlowCheck.Run` and `TidyRoom.Editor.RoomFlowCheck.CheckCollection` separately without `-quit`. The fixture creates test pieces in Play Mode and discards them. The campaign compares preview and release centres, then verifies the actual visible sprite bounds after the win transition. The shipped rooms contain single-cell or single-slot items, so their final overlap test uses bounding rectangles. The separate irregular-shape test checks cell occupancy, including the empty corner of an L.

[Play Mode summaries](Captures/Placement/PlayMode.txt) · [Drag and completed rooms](Captures/Placement/Review.png)
