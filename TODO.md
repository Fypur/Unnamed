# TODO

## Platformer cleanup
- [ ] Move the things that don't belong out of `Platformer.cs`. It is used from 29 files (`Platformer.GameCam` 59 times, `Platformer.Player` 36 times).
- [ ] Split the render pipeline out of `Platformer`. It's in `DrawGame` for now.

## Release
- [x] Release starts on the title screen.
- [x] The chapter exits use the level identifiers (`Lvl20`, `Lvl69`) and switch world at the end of the frame.
- [x] The jetpack pickup is loaded, so chapter 1 gives the jetpack in Release.
- [ ] The prerelease workflow checks out Fiourp's `main`, which is far behind the `clean` branch Unnamed is developed against. Merge `clean` or set `FIOURP_REF`, and push both repositories.
- [ ] No `global.json` pins the .NET SDK: local builds can use SDK 10 (C# 14) while the workflow installs 8, and the same code can behave differently (it reversed `Coroutine`'s order).
- [ ] Saves are written to `Saves/` inside the game folder (`Utility/Saving.cs`). In a macOS `.app` that folder can be read-only, so saving would fail. Move saves to the user's data folder (`Environment.SpecialFolder.ApplicationData`).
- [x] The game starts without a save file, with the default controls of `Player` (QWERTY). `Saves/save.json` is the developer's save and is only copied in Debug.
- [ ] Progress is only saved at chapter exits and by "Save & Exit to Menu", so closing the window loses what was done since.

## Level loading still to bring back
`LevelManager` only loads part of what the old `Levels.cs` did. The old code is in git: `git show 8414bd4:Utility/Levels.cs`.
- [x] `Key` is dropped from `World.ldtk`.
- [ ] `Cage` and `SwingAttachedPlatform` have no placements but are still defined in `World.ldtk`.
- [ ] `RAM` is deleted and the `Collectable` placements are gone from `World.ldtk`, so the `Collectable` base class is unused, and `GameState.CollectedEntityIids` is only read by `LevelManager.CanSpawn`. Remove them or add a new collectable.
- [ ] `CameraOffset` lost its `Override` option, which is still a field on the LDtk entity. All 34 placements have it off, so the field can be deleted.
- [x] The camera zooms back to 320 with each room change. Leaving a `CamZoom` zooms to its level's `CamWidth` (480 in `Boss3`, 320 elsewhere).
- [x] `FallingPlatform.Respawning` respawns the platform and its children, behind a `Wipe`.

## UI update
The UI system (`TextBox`, `WritingTextBox`, `UIElement`, `SubMenu`...) was removed from Fiourp in `68aa3b6`. The old code is in Fiourp's git: `git show 68aa3b6^:UI/TextBox.cs`.
- [x] Add a render pass in screen space: `UI.Render` in `Platformer.Draw`, in the 1280x720 units of `Fiourp/UI/Screen.cs`. It draws the list of `UIElement` by layer: the wipes of the game, then the menus. The texts in the world go under them.
- [x] Sharp text at every window size: `UI.DrawText` draws the `.ttf` files of `Content/Fonts` with FontStashSharp.
- [x] Black bars when the window isn't 16:9, and borderless full screen.
- [x] The wipes that start or leave the game are drawn over the menus (`ScreenWipe.StartOverMenus`).
- [x] `ScreenWipe` covers the screen on death and between chapters. It isn't in the map, so it survives changing chapter, and it stops while the game is paused.
- [x] Replace the UI system: a `Menu` describes its rows in `Build`, see `OptionsMenu`. The look is in `GameTheme` and the slides in `SlidingMenu`, F3 outlines the rows, and `dotnet watch` rebuilds the open menu when its code is saved.
- [x] `TextSpawn`: in LDtk, `{Jump}`, `{Jetpack}`, `{Swing}` and `{Move}` are replaced by the player's controls (`ControlNames`), and `MaxWidth` shrinks the text when they're too long for its screen.
- [x] "Chapter Finished!" between the chapters (`ChapterFinishedMenu`).
- [x] Main menu and chapter select (`TitleScreen`, `MainMenu`, `ChapterMenu`). The ending saves and returns to it.
- [x] Pause, options and controls menus.
- [x] Pause menu: "Save & Exit to Menu".
- [ ] The menus haven't been tried with a controller.
- [ ] Leaving full screen sometimes gives a window that is too short by its title bar (seen once, on Linux with Mutter).
- [x] `JetpackPickUp`: "Jetpack has been acquired", the wait to read it, and the tutorial of its room.
- [ ] The jetpack can be picked up again after "Save & Exit to Menu" in its room, as what was collected isn't saved.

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
- [x] `Coroutine` runs the IEnumerators it yields, and `WaitFrames` waits the number of frames given.
- [x] `Coroutine.WaitForSeconds` waits the time given instead of a frame more.
- [x] `CircleCollider` only draws in debug mode.
- [x] Sawblades spin around their center.
- [ ] The sawblade's sprite isn't scaled with its size: the 40 px one of `GraphicsTest` kills further than it's drawn.
- [ ] `FadeModes.Smooth` and `EndSmooth` overflow the alpha and flicker (`Fiourp/Particles/Particle.cs`): `* StartColor.A` is inside the easing's parentheses. Nothing uses them yet.
- [ ] `ParticleType.Copy` and `CopyFrom` don't copy `CustomRender` and `CustomUpdate`. Once they do, remove the workaround in `Ghost`.
- [ ] The white bar when leaving a swing sweeps the whole texture, so it's barely visible. Sweep only the rows the player fills, like `JetpackPickUp`.
- [ ] The jetpack particles' glow (`Particles.Jetpack.CustomRender`) is almost invisible with its alpha of 20.
- [ ] The dotted line from a swinging point to the player (`SwingingPoint.Render`) does a raycast every frame, even when the point is off screen. Cull it like the perimeter.

## Found by playing every room automatically
- [x] The lights are drawn at the right scale and place when the camera isn't 320 wide.
- [x] Tiles don't bleed while the camera zooms (`Fiourp/Utility/Camera.cs`).
- [x] The player's light stays on through room changes.
- [x] Respawning in `Boss3` doesn't put the player in the floor anymore.
- [ ] Going down to the next room can put the player in a wall (`Lvl30`, maybe `Lvl49`): since `85a767b` they are moved by their height instead of the trigger's.
- [ ] `GlassWall`: the break bar of a horizontal wall is empty or full, the `(int)` is on the clamp (`Lvl69`).
- [ ] Changing level with Alt + arrow keys (Debug) doesn't show all of the grid at first. Probably because `Grid.Render` culls around `GameCam.Pos`, which is still on its way from the previous room, while the view is already clamped to the new one (`InBoundsPos` in `GameCamera.LateUpdate`).
- [ ] `CameraLock` follows differently depending on the window's size, as its bounds use `Engine.ScreenSize`.
- [x] The saved screen size is applied.
- [x] Full screen is saved.
- [ ] Gravity, the swing and missile accelerations are per frame, so they are too strong during the boss's slow motion.
- [ ] `ParticleEmitter`'s `Color` field isn't read.
- [ ] Only in test rooms: `RailedPullBlock`'s velocity grows without limit, and `JetpackBooster` always shows the right arrow.

## Replace SpecialTrigger in LDtk
`SpecialTrigger` and its 41 placements are gone from `World.ldtk`.
- [x] Types 3, 6 and 7 (missiles, falling platforms, falling swing points): `ActivationTrigger`.
- [x] Type 5: `PushingFire`, also turned on by the boss when it breaks the exit.
- [x] Type 10: `Ghost`. To record one in Debug: place a `Ghost`, press G in its room, play, press G again.
- [x] Type 9: `JetpackPickUp`.
- [x] Types 4, 11 and 12: `ChaseBossTrigger` for the chases, `CutsceneTrigger` for the cutscenes. Only `JetpackStolen` doesn't play, see below.
- [x] Types 0, 1 and 100 were dead and are dropped.
- [ ] Consider renaming the C# `SpecialTrigger` class, which is a generic callback trigger used by `StreetLight`, `TriggeredDecal`, `FallingPlatform` and the closing gates.

## Chase boss and cutscenes
The old code is in git: `git show 8414bd4:Entities/Actors/Boss/ChaseBoss.cs` and `git show 8414bd4:Entities/Triggers/EndCinematic.cs`.
Where is in LDtk, what and when is in code:
- A chase is a `ChaseBossTrigger`: its `Path` is where the feet of the boss go (the start, then a peak and a landing for each jump) and its `Targets` are what the sequence acts on, by index. Points can't be out of the level, so those offsets are in the sequence.
- A new chase needs a value in LDtk's `ChaseSequence` and in `ChaseBoss.SequencesID`, a line in `LevelManager`'s switch and its method in `ChaseBoss.Sequences.cs`.
- A new cutscene needs a value in LDtk's `CutsceneType` and in `CutsceneTrigger.Types`, a line in `LevelManager`'s switch and its code. Animate the player with `Player.PlayOverState`.
- `dotnet watch run -- Lvl65` reloads the code of the sequences when they are saved, and saving in LDtk reloads the map.

- [x] Rework `ChaseBoss`, with the choreography of the six chases.
- [x] `Lvl71` can be played to the top.
- [x] `PushingFire` can change its speed, including for its particles.
- [x] Pass `CutsceneTrigger`'s `Positions` from LDtk to the cutscenes.
- [x] `Ending` (`Lvl72`): the player's run and jump, a fade to black, then the main menu.
- [x] `Ending`: the credits.
- [ ] "Continue" replays the ending once it's finished.
- [ ] `JetpackStolen` (`Lvl76`, chapter 1): uses the chase boss and needs text. Use its `Positions` instead of the old hardcoded `6330, -2172`.
- [ ] The gun of the chase boss aims at the player while its bullets follow an arc, except in `Lvl65`, like in the original. Decide whether to aim it along the bullets (`Shoot`'s `sweepGun`).
- [ ] If `Lvl71Top` starts before `Lvl71Middle` is done, the boss is replaced and the fire stays at half speed.
- [ ] Restart at the last chase in Debug: a reload of `Lvl71` restarts from the bottom.
- [ ] Saving a new field or enum value in LDtk crashes the running game, as the types are generated at build. `RefreshLDtk` could catch it.

## Fiourp independence from Unnamed
- [ ] The `Graphics/` and `Audio/Desktop` content layout is hardcoded.
- [ ] FMOD is mandatory in `Engine.Initialize`.
- [ ] `Engine.Cam` must be set by the game or `Input`, `Drawing` and `Sound3D` crash.
- [ ] `Map.Instantiate` and `Map.Destroy` use `Engine.CurrentMap` instead of `this`.
- [ ] `Options.cs` hardcodes a 320x180 base resolution, and `Screen.cs` a 1280x720 UI.
- [x] The README lists the UI system, which is back.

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
