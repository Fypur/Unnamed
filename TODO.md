# TODO

## Platformer cleanup
- [ ] Move the things that don't belong out of `Platformer.cs`. It is used from 29 files (`Platformer.GameCam` 59 times, `Platformer.Player` 36 times).
- [x] The render pipeline is in `GameRenderer`: the background, the world and its lights are composed, then go through a list of `PostEffect` (the vignette, then the bloom).
- [ ] The vignette was turned off while working on the camera zoom, as it didn't look right once zoomed. It's back on: check it in the rooms that zoom (`CamZoom`, `Boss3`).

## Release
- [x] Release starts on the title screen.
- [x] The chapter exits name the level to go to and switch world at the end of the frame.
- [x] The code refers to levels by iid, so renumbering them breaks nothing. The rooms it needs are in `LevelIids`, `ChapterTransition.ToLevel` holds an iid, and the world comes from the level.
  - A save or the command line can name a level by iid or identifier (`"CurrentLevel": "Lvl17"`). The save's `CurrentWorld` is gone.
  - A `Ghost` without `Replay` records to `Other/Ghost-<iid>.csv`, without the level identifier.
- [ ] The chase sequences still have the old names, in LDtk's `ChaseSequence` and in the code: `Lvl65`, `Lvl66`, `Lvl68` and `Lvl71...` are in `Lvl62`, `Lvl63`, `Lvl65` and `Lvl68`. They still work, only the names are misleading.
- [x] The jetpack pickup is loaded, so chapter 1 gives the jetpack in Release.
- [ ] The prerelease workflow checks out Fiourp's `main`, which is far behind the `clean` branch Unnamed is developed against. Merge `clean` or set `FIOURP_REF`, and push both repositories.
- [x] The C# version is the same with every .NET SDK (12, the one of SDK 8 that the workflow installs).
- [x] In Release, the save is in the user's data folder (`%AppData%\Unnamed`, `~/.config/Unnamed`, `~/Library/Application Support/Unnamed`).
- [x] The game starts without a save file, with the default controls of `Player` (QWERTY). `Saves/save.json` is the developer's save and is only copied in Debug.
- [x] Progress is saved in each new room.

## Level loading still to bring back
`LevelManager` only loads part of what the old `Levels.cs` did. The old code is in git: `git show 8414bd4:Utility/Levels.cs`.
- [x] `Key` is dropped from `World.ldtk`.
- [x] `Cage` is dropped from `World.ldtk`.
- [x] `SwingAttachedPlatform`, which had no placements, is dropped from `World.ldtk`.
- [ ] `RAM` is deleted and the `Collectable` placements are gone from `World.ldtk`, so the `Collectable` base class is unused. Remove it or add a new collectable.
- [x] `CameraOffset` lost its `Override` option, and the field is deleted from the LDtk entity.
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
- [x] The menus work with a controller. The controls are positions (`FaceButtons`): `Input` swaps A/B and X/Y of Nintendo controllers, which SDL maps by their labels, so every controller confirms with the bottom button, cancels with the right one and clears with the top one. The texts name the buttons like the controller does (`Fiourp/Utility/ButtonNames.cs`), and the controls menu shows every control as an icon of Kenney's Input Prompts, the face buttons by their position (`ControlIcons`).
- [ ] Leaving full screen sometimes gives a window that is too short by its title bar (seen once, on Linux with Mutter).
- [x] `JetpackPickUp`: "Jetpack has been acquired", the wait to read it, and the tutorial of its room.

## Children and parents
A parent calls `child.Move`, so each child moves like its own type: a plain entity ignores collisions, a collidable `Solid` pushes actors, an `Actor` stops at walls and can be left behind.
- [x] `Solid` and `Actor` move their children by the pixels they really moved (`Entity.MoveChildren`).
- [x] `TeleportWithChildren` sets the position and takes the children along, like `FallingPlatform.Respawn` does. Setting `Pos` or `ExactPos` still doesn't move them.
- [x] Parents don't check collisions for their children, so the spikes of a falling platform end up in the ground when it lands. That's intended.
- [x] Children are entities of the map like the others, that only move with their parent: that's intended. Destroying the parent destroys its children.
- [x] The jetpack boost bar shows again: `Player` draws it above itself while jetpacking, instead of a `BoostBar` child that nothing drew.
- [x] `Sawblade` isn't tagged `Attachable` in LDtk anymore, as `LevelManager` doesn't register it as a possible child.

## Engine quirks
- [x] Moving entities start where they are placed on their path (`Lvl38`).

- [x] Children of moving platforms don't jitter: `Solid.Move` moves them by the whole pixels it moves, and `CycleMover` moves its entity from its exact position, so the platforms don't shake near the ends of their path either.

- [x] Lighting collision code fixes and cleanup (`Fiourp/Utility/Lighting.cs`, `FlushLights`).
- [x] Swinging point perimeter code fixes and cleanup (`Polygon.GetCircleVisibilityPolygon`, used by `SwingingPoint`).
- [x] The rope doesn't wrap around the wrong corners when starting to swing on a moving point.
- [x] `new Coroutine(a, b, c)` runs in order with every SDK.
- [x] `ParticleType.Copy` and `CopyFrom` copy `FadeMode`.
- [x] `Coroutine` runs the IEnumerators it yields, and `WaitFrames` waits the number of frames given.
- [x] `Coroutine.WaitForSeconds` waits the time given instead of a frame more.
- [x] `CircleCollider` only draws in debug mode.
- [x] Sawblades spin around their center.
- [x] The sawblade's sprite is scaled with its size, so a big one is drawn as far as it kills. The ones placed are all 16 px, the size of the texture.
- [x] `FadeModes.Smooth` fades over the whole lifetime and `EndSmooth` over its last quarter, without overflowing the alpha.
- [x] `ParticleType.Copy` and `CopyFrom` copy `CustomRender` and `CustomUpdate`, so the copies of `Explosion` have its glow too.
- [x] The white bar when leaving a swing is as visible as the one of `JetpackPickUp`.
- [x] The jetpack particles' glow is visible.
- [x] The dotted line from a swinging point to the player is only checked when the point's perimeter is on screen, and its raycast only when the player is in reach.

## Found by playing every room automatically
- [x] The lights are drawn at the right scale and place when the camera isn't 320 wide.
- [x] Tiles don't bleed while the camera zooms (`Fiourp/Utility/Camera.cs`).
- [x] The player's light stays on through room changes.
- [x] Respawning in `Boss3` doesn't put the player in the floor anymore.
- [x] Going down to the next room doesn't put the player in a wall (`Lvl27`, `Lvl49`).
- [x] Touching the border of a room where the next one is solid put the player in the wall, where the falling platforms of `Lvl36` and `Lvl64` were. `LevelTransition` only changes room if the player fits where they would arrive, otherwise the border is like a wall.
- [x] `GlassWall`: the break bar of a horizontal wall fills up like the others.
- [x] Changing level with Alt + arrow keys (Debug) shows the whole grid.
- [x] `CameraLock` follows the same way whatever the window's size.
- [x] The saved screen size is applied.
- [x] Full screen is saved.
- [x] The accelerations (gravity, the jetpack, the swing, missiles, falling platforms, `SwingTriggered` and `RailedPullBlock`) are per second, so they slow down with the boss's slow motion.
- [x] `ParticleEmitter`'s `Color` field, which wasn't read, is deleted.
- [ ] `RailedPullBlock`'s velocity grows without limit, and `JetpackBooster` always shows the right arrow. They were only in the test rooms, which are deleted, so nothing places them anymore: fix them or remove them.

## Replace SpecialTrigger in LDtk
`SpecialTrigger` and its 41 placements are gone from `World.ldtk`.
- [x] Types 3, 6 and 7 (missiles, falling platforms, falling swing points): `ActivationTrigger`.
- [x] Type 5: `PushingFire`, also turned on by the boss when it breaks the exit.
- [x] Type 10: `Ghost`. To record one in Debug: place a `Ghost`, press G in its room, play, press G again.
- [x] Type 9: `JetpackPickUp`.
- [x] Types 4, 11 and 12: `ChaseBossTrigger` for the chases, `CutsceneTrigger` for the cutscenes.
- [x] Types 0, 1 and 100 were dead and are dropped.
- [x] The C# `SpecialTrigger` class, a generic trigger calling back when the player enters it, is renamed `CallbackTrigger`.

## Chase boss and cutscenes
The old code is in git: `git show 8414bd4:Entities/Actors/Boss/ChaseBoss.cs` and `git show 8414bd4:Entities/Triggers/EndCinematic.cs`.
Where is in LDtk, what and when is in code:
- A chase is a `ChaseBossTrigger`: its `Path` is where the feet of the boss go (the start, then a peak and a landing for each jump) and its `Targets` are what the sequence acts on, by index. Points can't be out of the level, so those offsets are in the sequence.
- A new chase needs a value in LDtk's `ChaseSequence` and in `ChaseBoss.SequencesID`, a line in `LevelManager`'s switch and its method in `ChaseBoss.Sequences.cs`.
- A new cutscene needs a value in LDtk's `CutsceneType` and in `CutsceneTrigger.Types`, a line in `LevelManager`'s switch and its code. Animate the player with `Player.PlayOverState`.
- `dotnet watch run -- Lvl62` reloads the code of the sequences when they are saved, and saving in LDtk reloads the map.

- [x] Rework `ChaseBoss`, with the choreography of the six chases.
- [x] `Lvl68` can be played to the top.
- [x] `PushingFire` can change its speed, including for its particles.
- [x] Pass `CutsceneTrigger`'s `Positions` from LDtk to the cutscenes.
- [x] `Ending` (`Lvl69`): the player's run and jump, a fade to black, then the main menu.
- [x] `Ending`: the credits.
- [x] "Continue" doesn't replay the ending once it's finished.
- [x] `JetpackStolen` (`Lvl76`): the chase boss throws the player and the jetpack falls. Its `Positions` are the boss's path, as in a `ChaseBossTrigger` (the level makes one from it), then the player's feet once up and where the jetpack falls. It only plays once.
- [x] The gun of the chase boss follows the player, turns to where it shoots during the windup, follows its bullets, then turns back to the player.
- [x] The fire of `Lvl68` goes back to its speed when `Lvl71Top` starts before `Lvl71Middle` is done.
- [ ] Restart at the last chase in Debug: a reload of `Lvl68` restarts from the bottom.
- [ ] Saving a new field or enum value in LDtk crashes the running game, as the types are generated at build. `RefreshLDtk` could catch it.

## Fiourp independence from Unnamed
- [ ] The `Graphics/` and `Audio/Desktop` content layout is hardcoded.
- [ ] FMOD is mandatory in `Engine.Initialize`.
- [ ] `Engine.Cam` must be set by the game or `Input`, `Drawing` and `Sound3D` crash.
- [x] `Map.Instantiate` and `Map.Destroy` use their own map instead of `Engine.CurrentMap`.
- [ ] `Options.cs` hardcodes a 320x180 base resolution, and `Screen.cs` a 1280x720 UI.
- [x] The README lists the UI system, which is back.

## Project cleanup
- [x] `.vscode/` still points to `Platformer.sln` and net6.0.
- [x] The `DefineConstants` lines in both csproj files miss a `;`, which produces `TRACETRACE`.
- [x] Remove `IsLinux`/`IsWindows`/`IsOSX` from `Unnamed.csproj` (never set) and the stale `Compile Remove` entries (`NewFolder`, `ltdk`, Fiourp's `Triggers`).
- [x] `Content/World/World.ldtk` is a second, different copy of `Content/World.ldtk`. Decide whether to keep it.
- [x] 10 content files aren't in `Content.mgcb` and have no direct code references: `Bold.spritefont`, `Boss/atlas`, `Objects/AllDirDecal`, `Objects/Screens`, `scenery/jetpackTransform`, `scenery/littleScreen`, `scenery/screen/glitch-two`, `Player/exampleswing`, `bg/bg.png`, `pillar`.
- [x] The LDtk backups and generated types are out of git.
- [x] `LDtkTypes/` is generated from scratch at each build, as `ldtkgen` doesn't delete the types of removed entities.
- [x] The classes that nothing used are removed.
- [x] The commented-out code is removed, except debug switches that still work and what an open task needs.
