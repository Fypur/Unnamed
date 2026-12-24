# TODO

## Platformer cleanup
- [ ] Move the things that don't belong out of `Platformer.cs`. It is used from about 25 files (`Platformer.GameCam` 88 times, `Platformer.Player` 43 times).
- [ ] Split the render pipeline out of `Platformer.Draw`.

## Level loading still to bring back
`LevelManager` only loads part of what the old `Levels.cs` did. The old code is in `uploaded-files/Utility/Levels.cs`.
- [ ] `Key` and `Cage` have no placements and can probably be dropped from `World.ldtk`.
- [ ] `RAM` is deleted, so the 6 `Collectable` placements in `World.ldtk`, the `Collectable` base class and `GameState.CollectedEntityIids` are unused. Remove them or add a new collectable.
- [ ] `CameraOffset` lost its `Override` option, which is still a field on the LDtk entity.
- [ ] Release has no way to start the game: `StartGame()` is only called in Debug, since the main menu is gone.
- [ ] Saves are written to `Saves/` inside the game folder (`Utility/Saving.cs`). In a macOS `.app` that folder can be read-only, so saving would fail. Move saves to the user's data folder (`Environment.SpecialFolder.ApplicationData`).

## UI update
The UI system (`TextBox`, `WritingTextBox`, `UIElement`, `SubMenu`...) was removed from Fiourp. The old code is in `uploaded-files-bc9f2d45/UI`.
- [ ] `TextSpawn` (7 placements): needs text drawn in screen space at full resolution that follows the world, and handles window resizing. The old class is in `uploaded-files/Entities/Triggers/TextSpawn.cs`.
- [ ] `ScreenWipe` draws in world space since it became a plain `Entity`, so the death and chapter wipes aren't visible. On death, the level disappears for about half a second while it reloads, which the wipe used to hide.
- [ ] `ChapterTransition` switches world directly: bring back the screen wipe and the "Chapter Finished!" menu.

## Engine quirks
- [ ] `CycleMover` finds the start point from the entity's center but then moves its top-left corner along the path. Entities placed off their path (the `Lvl41` platform) start slightly further along it than where they are placed.

- [ ] Children of platforms (and probably of other moving entities) jitter instead of moving smoothly with their parent. `Solid.Move` moves the parent by whole pixels and keeps the fraction in `xRemainder`/`yRemainder`, but passes the raw fractional amount to its children, and `Entity.Move` adds it straight to their position. Parent and child end up to 1 px out of step.

## Replace SpecialTrigger in LDtk
`SpecialTrigger` is no longer loaded, and the boss levels crash until TypeId 0 has a replacement. Create a dedicated LDtk entity for each type still wanted, then delete the `SpecialTrigger` entity and its 54 placements from `World.ldtk`.

The old behaviour is in `OldUnnamed/Utility/Levels.cs` (the `uploaded-files` folder). `Line` points to that file.

| TypeId | Placed | Line | What it created |
|---|---|---|---|
| 0 | 14 | 250 | `IdentifierTrigger`. **`Boss.cs:105` needs these: it reads `idTrigs[0]`, so it crashes without them.** |
| 1 | 0 | 253 | `JetpackActivator` (never placed, can be dropped) |
| 3 | 9 | 256 | `SpawnTrigger` spawning `ChaseMissile`s |
| 4 | 7 | 269 | `SpawnTrigger` spawning `ChaseBoss` (class deleted) |
| 5 | 8 | 273 | `SpawnTrigger` spawning `PushingFire` (class deleted), with variants per `Id` |
| 6 | 5 | 315 | Custom inline code |
| 7 | 3 | 341 | Custom inline code |
| 8 | 2 | 360 | `ClosingGate` |
| 9 | 2 | 382 | `JetpackPickUp` (class deleted) |
| 10 | 1 | 386 | `Ghost` |
| 11 | 1 | 389 | `EndCinematic` (class deleted) |
| 12 | 1 | 392 | Custom inline code |
| 100 | 1 | none | No case in the old switch, so it did nothing |

- [ ] Consider renaming the C# `SpecialTrigger` class, which is a generic callback trigger used by `StreetLight` and `FallingPlatform`. It has nothing to do with the LDtk entity of the same name.

## Fiourp independence from Unnamed
- [ ] The `Graphics/` and `Audio/Desktop` content layout is hardcoded.
- [ ] FMOD is mandatory in `Engine.Initialize`.
- [ ] `Engine.Cam` must be set by the game or `Input`, `Drawing` and `Sound3D` crash.
- [ ] `Map.Instantiate` and `Map.Destroy` use `Engine.CurrentMap` instead of `this`.
- [ ] `Options.cs:7` hardcodes a 320 px base resolution.
- [ ] The README still lists the UI system that was removed.

## Project cleanup
- [x] `.vscode/` still points to `Platformer.sln` and net6.0.
- [x] The `DefineConstants` lines in both csproj files miss a `;`, which produces `TRACETRACE`.
- [x] Remove `IsLinux`/`IsWindows`/`IsOSX` from `Unnamed.csproj` (never set) and the stale `Compile Remove` entries (`NewFolder`, `ltdk`, Fiourp's `Triggers`).
- [x] `Content/World/World.ldtk` is a second, different copy of `Content/World.ldtk`. Decide whether to keep it.
- [x] 10 content files aren't in `Content.mgcb` and have no direct code references: `Bold.spritefont`, `Boss/atlas`, `Objects/AllDirDecal`, `Objects/Screens`, `scenery/jetpackTransform`, `scenery/littleScreen`, `scenery/screen/glitch-two`, `Player/exampleswing`, `bg/bg.png`, `pillar`.
- [ ] About 330 lines of commented-out code in Unnamed and 160 in Fiourp.
