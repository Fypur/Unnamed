# TODO

## Platformer cleanup
- [ ] Move the things that don't belong out of `Platformer.cs`. It is used from 29 files (`Platformer.GameCam` 59 times, `Platformer.Player` 36 times).
- [ ] Split the render pipeline out of `Platformer.Draw`.

## Release
- [x] Release starts the game: `StartGame()` from the save, which is `Lvl0` by default.
- [x] The chapter exits use the level identifiers (`Lvl20`, `Lvl69`) and switch world at the end of the frame.
- [x] The jetpack pickup is loaded, so chapter 1 gives the jetpack in Release.
- [ ] The prerelease workflow checks out Fiourp's `main`, which is far behind the `clean` branch Unnamed is developed against. Merge `clean` or set `FIOURP_REF`, and push both repositories.
- [ ] No `global.json` pins the .NET SDK: local builds can use SDK 10 (C# 14) while the workflow installs 8, and the same code can behave differently (it reversed `Coroutine`'s order).
- [ ] Saves are written to `Saves/` inside the game folder (`Utility/Saving.cs`). In a macOS `.app` that folder can be read-only, so saving would fail. Move saves to the user's data folder (`Environment.SpecialFolder.ApplicationData`).
- [ ] The game crashes at startup without a save file (`Saving.Load` returns null to `LoadWorldSave`). Fix it before moving the saves.
- [ ] Progress is only saved at chapter exits, so quitting restarts the chapter.

## Level loading still to bring back
`LevelManager` only loads part of what the old `Levels.cs` did. The old code is in git: `git show 8414bd4:Utility/Levels.cs`.
- [x] `Key` is dropped from `World.ldtk`.
- [ ] `Cage` and `SwingAttachedPlatform` have no placements but are still defined in `World.ldtk`.
- [ ] `RAM` is deleted and the `Collectable` placements are gone from `World.ldtk`, so the `Collectable` base class is unused, and `GameState.CollectedEntityIids` is only read by `LevelManager.CanSpawn`. Remove them or add a new collectable.
- [ ] `CameraOffset` lost its `Override` option, which is still a field on the LDtk entity. All 34 placements have it off, so the field can be deleted.
- [ ] The `CamWidth` level field (480 in `Boss3`, 320 elsewhere) isn't read, and leaving a `CamZoom` always zooms to a hardcoded 480. Check the camera width in the rooms after the boss.
- [x] `FallingPlatform.Respawning` respawns the platform and its children, behind a `Wipe`.

## UI update
The UI system (`TextBox`, `WritingTextBox`, `UIElement`, `SubMenu`...) was removed from Fiourp in `68aa3b6`. The old code is in Fiourp's git: `git show 68aa3b6^:UI/TextBox.cs`.
- [ ] Add a render pass in screen space. The wipes and the texts need it.
- [ ] `ScreenWipe` draws in world space since it became a plain `Entity`, so the death and chapter wipes aren't visible. On death, the level disappears for about half a second while it reloads, which the wipe used to hide. Its second half also moves `Pos` without updating the sprite's `DestinationRectangle`.
- [ ] Bring back or replace the UI system.
- [ ] `TextSpawn` (7 placements): needs text drawn in screen space at full resolution that follows the world, and handles window resizing. The old class is in git: `git show 8414bd4:Entities/Triggers/TextSpawn.cs`.
- [ ] `ChapterTransition` switches world directly: bring back the screen wipe and the "Chapter Finished!" menu.
- [ ] Main menu, to choose between continuing and a new game.
- [ ] Pause and options menus: `Platformer.Pause` and `Unpause` are commented out, so Escape does nothing.
- [ ] `JetpackPickUp`: bring back "Jetpack has been acquired", the wait to read it, and the tutorial text change of its room.

## Children and parents
A parent calls `child.Move`, so each child moves like its own type: a plain entity ignores collisions, a collidable `Solid` pushes actors, an `Actor` stops at walls and can be left behind.
- [ ] Only `Solid` moves its children: the loop in `Actor.Move` is commented out.
- [ ] Setting `Pos` or `ExactPos` doesn't move the children, so each teleport has to move them by hand, like `FallingPlatform.Respawn`. Add a teleport that takes the children along.
- [ ] Parents don't check collisions for their children, so the spikes of a falling platform can end up in the ground when it lands.
- [ ] Children aren't instantiated, updated, rendered or destroyed with their parent: each has to be in the map by itself. Decide if that's intended.
- [ ] The jetpack `BoostBar` never shows: it's never instantiated, it wouldn't follow the player as it is an `Actor`, and its fill width `(int)(Value / 100f)` is always 0 since `Value` goes from 0 to 1.
- [ ] `Sawblade` is tagged `Attachable` in LDtk, but `LevelManager` doesn't register it as a possible child, so attaching one does nothing.

## Engine quirks
- [ ] `CycleMover` finds the start point from the entity's center but then moves its top-left corner along the path. Entities placed off their path (the `Lvl41` platform) start slightly further along it than where they are placed.

- [ ] Children of platforms (and probably of other moving entities) jitter instead of moving smoothly with their parent. `Solid.Move` moves the parent by whole pixels and keeps the fraction in `xRemainder`/`yRemainder`, but passes the raw fractional amount to its children, and `Entity.Move` adds it straight to their position. Parent and child end up to 1 px out of step.

- [x] Lighting collision code fixes and cleanup (`Fiourp/Utility/Lighting.cs`, `FlushLights`).
- [x] Swinging point perimeter code fixes and cleanup (`Polygon.GetCircleVisibilityPolygon`, used by `SwingingPoint`).
- [ ] Rope wrapping on moving grappling points: in `SwingingPoint.Update`, `if (!swinged) return;` exits before `previousExactPos = ExactPos;`, so `previousExactPos` isn't updated while the point isn't being swung. On the first frame of a swing, `AddGrapplingPoints` compares the current position with an old one and can wrap the rope around the wrong corners. Static points aren't affected.
- [x] `new Coroutine(a, b, c)` runs in order with every SDK.
- [x] `ParticleType.Copy` and `CopyFrom` copy `FadeMode`.
- [ ] `FadeModes.Smooth` and `EndSmooth` overflow the alpha and flicker (`Fiourp/Particles/Particle.cs`): `* StartColor.A` is inside the easing's parentheses. Nothing uses them yet.
- [ ] `ParticleType.Copy` and `CopyFrom` don't copy `CustomRender` and `CustomUpdate`. Once they do, remove the workaround in `Ghost`.
- [ ] The white bar when leaving a swing sweeps the whole texture, so it's barely visible. Sweep only the rows the player fills, like `JetpackPickUp`.
- [ ] The jetpack particles' glow (`Particles.Jetpack.CustomRender`) is almost invisible with its alpha of 20.
- [ ] The dotted line from a swinging point to the player (`SwingingPoint.Render`) does a raycast every frame, even when the point is off screen. Cull it like the perimeter.

## Replace SpecialTrigger in LDtk
`SpecialTrigger` and its 41 placements are gone from `World.ldtk`.
- [x] Types 3, 6 and 7 (missiles, falling platforms, falling swing points): `ActivationTrigger`.
- [x] Type 5: `PushingFire`, also turned on by the boss when it breaks the exit.
- [x] Type 10: `Ghost`. To record one in Debug: place a `Ghost`, press G in its room, play, press G again.
- [x] Type 9: `JetpackPickUp`.
- [x] Types 4, 11 and 12: `CutsceneTrigger`. Only `EndingIntro` (12) plays, see below.
- [x] Types 0, 1 and 100 were dead and are dropped.
- [ ] Consider renaming the C# `SpecialTrigger` class, which is a generic callback trigger used by `StreetLight`, `TriggeredDecal`, `FallingPlatform` and the closing gates.

## Chase boss and cutscenes
The old code is in git: `git show 8414bd4:Entities/Actors/Boss/ChaseBoss.cs` and `git show 8414bd4:Entities/Triggers/EndCinematic.cs`.
A new cutscene needs a value in LDtk's `CutsceneType` and in `CutsceneTrigger.Types`, a line in `LevelManager`'s switch and its code. Animate the player with `Player.PlayOverState`.
- [ ] Rework `ChaseBoss`, keeping its choreography: `ChaseLvl65`, `ChaseLvl66`, `ChaseLvl68`, `ChaseLvl71Bottom`, `ChaseLvl71Middle`, `ChaseLvl71Top`. One idea is to move it out of code with a step entity at each landing (jump time, height, wait, list of actions).
- [ ] `Lvl71` can't be played to the top: its `CamBlock` stops the camera at y = 1184 until `ChaseLvl71Middle` moves it.
- [ ] `ChaseLvl71Middle` halves the fire's speed, so `PushingFire` needs a way to change it, including for its particles.
- [ ] In the old `ChaseLvl71Middle` (`Room4`), the 1 second windup never waits, as its loop doesn't yield. Decide whether to keep it instant.
- [ ] `JetpackStolen` (`Lvl76`): uses the chase boss and needs text.
- [ ] `Ending` (`Lvl72`): the game has no ending until it's back. It needs the UI for the credits, and a main menu to return to.
- [ ] Pass `CutsceneTrigger`'s `Positions` from LDtk to the cutscenes, and use them instead of the old hardcoded world coordinates (`6330, -2172` in `JetpackStolen`, `-1305` in `ChaseLvl71Top`).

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
- [x] The LDtk backups and generated types are out of git.
- [ ] `ldtkgen` doesn't delete the types of removed entities, so their files in `LDtkTypes/` have to be deleted by hand.
- [ ] Remove the classes nothing uses: `IdentifierTrigger`, `JetpackActivator`, `JetpackRemove`, `SpawnTrigger`, `SafeTrigger`.
- [ ] About 330 lines of commented-out code in Unnamed and 160 in Fiourp.
- [ ] Remove the 3 unused fields the build warns about (CS0169): `JetpackRemove.positions`, `Platformer.PreviousPauseOldState`, `ParallaxBackground.OldCamSize`.
