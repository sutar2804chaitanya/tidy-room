# Keepsill · Unity setup

Open this existing project in Unity 6000.7.1f1. Select Assets/_Project/Scenes/00_MainMenu.unity and press Play. Use a portrait Game view. There is no setup or regeneration step for normal play.

## Data and editing

- 00_MainMenu and 01_Gameplay are the saved scenes. LevelManager spawns items from the 24 existing LevelData files in Assets/_Project/ScriptableObjects/Levels.
- Edit Resources/Tidy/Supports.json under Assets/_Project for furniture contacts. Run Tidy Room → Placement → Sync authored furniture after reviewing capacity. It can reduce repeated template items in narrow spaces. Keep backups of authored level changes.
- After changing item art run Tools/MeasureRoomArt.ps1 from the project root. The free decorating grid in the finale allows placements away from painted supports.
- Use Tidy Room → Placement → Show placement gizmos or Validate active room in development. Fill all 24 rooms and capture runs in Play Mode with an isolated profile. Review Logs/PolishQA and the Console. Full scene generation is a separate authoring tool and can overwrite scene edits.

## New-player and campaign checks

Use Settings → Replay tutorial to see Pip again without receiving another welcome gift. For a genuinely fresh profile use the batch entry point TidyRoom.Editor.RoomFlowCheck.CheckCollection. RoomFlowCheck.Run covers all rooms, alternate destinations, storage, optional memories, visits, rewards, resets and daily play. Both run with Unity -batchmode -projectPath and -executeMethod, without -quit. Use distinct log paths. Close a running editor before starting another instance on the same project.

## Android

Use the Android module with SDK, NDK and OpenJDK. TidyRoom.Editor.TidyRoomSceneBuilder.BuildEmulator creates the ARM64 test APK under a separate application ID. BuildAndroidBundle writes Builds/Keepsill.aab for ARM64, IL2CPP, portrait, minimum API 26. Check the application ID, publisher, signing and build number before distribution. An unprovisioned developer build is for local QA only.

Read [the active design](GAME_SPEC_V2.md), [asset register](LICENSES.md) and [social limitations](SOCIAL.md) before preparing a release.
