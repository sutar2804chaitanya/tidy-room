# Tidy Room: Production Upgrade Checklist

- [x] Audit existing scripts, `LevelData` assets, and art folders
- [x] Fix core gameplay & visual issues:
  - [x] Replace colored rectangle dustbin & stains with `ui_dustbin.png` and organic stain splats
  - [x] Multi-slot placement in `DropZone2D` so items in the same zone never overlap
  - [x] Responsive aspect-ratio camera (`CameraController2D`) + background scaling (no side margins)
  - [x] Align all drop zones to room art
- [x] Add production features & juice:
  - [x] Undo last placement (`Undo` button + `LevelManager.UndoLastPlacement`)
  - [x] Pause menu (`Pause` button + `PausePanel` with Resume/Restart/Home)
  - [x] Tutorial onboarding on Level 1 (`TutorialHandPointer`)
  - [x] Sparkles on placement/stain clean + Confetti burst on win + `CanvasGroup` fade transitions (`JuiceEffects`)
  - [x] Procedural relaxing WAV SFX & music clips in `Assets/_Project/Audio/` (`ProceduralAudioGenerator`)
  - [x] Android PlayerSettings (API 24+, IL2CPP, ARM64, Portrait, AAB)
- [x] Expand content to **24 Levels across 8 Environments** (3 progressive tiers per room, 8 to 20 items, clues, hidden stories)
- [x] Upgrade UI to **TextMeshPro** with glossy rounded casual style, Goal Cards at top, Coin & Star bar, 24-Level Map with locks
- [x] Add Editor level validator (`TidyRoomLevelValidator`) and non-destructive setup menu
- [x] Document optional extra art in `ART_NEEDED.md`
- [ ] Verify in Unity 6.7 (`6000.7.1f1`) batch mode: 0 compile errors, generate 24 levels + scenes, run validator
