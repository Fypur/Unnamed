using Fiourp;
using LDtk;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Unnamed
{
    public enum GameWorld { Jetpack, Swing, Boss, SwingJetpack }

    public static class LevelManager
    {
        private static LDtkFile file;
        private static LDtkWorld world;
        private static int gridSize;

        public static GameWorld CurrentWorld { get; private set; }

        public static void LoadFile(string path)
        {
            file = LDtkFile.FromFile(path);
        }

        public static void LoadWorld(GameWorld gameWorld)
        {
            CurrentWorld = gameWorld;
            world = file.LoadWorld(WorldIid(gameWorld));
            gridSize = world.LoadLevel(0).GetIntGrid("IntGrid").TileSize;
        }

        //A level can be written as its iid, which never changes, or as its identifier, which is easier to type in a save
        public static (GameWorld World, Guid Iid) FindLevel(string level)
        {
            bool isIid = Guid.TryParse(level, out Guid parsedIid);

            foreach (GameWorld gameWorld in Enum.GetValues<GameWorld>())
                foreach (LDtkLevel ldtkLevel in file.LoadWorld(WorldIid(gameWorld)).Levels)
                    if (isIid ? ldtkLevel.Iid == parsedIid : ldtkLevel.Identifier == level)
                        return (gameWorld, ldtkLevel.Iid);

            throw new Exception("No level with iid or identifier " + level + " found in any world");
        }

        private static Guid WorldIid(GameWorld gameWorld) => gameWorld switch
        {
            GameWorld.Jetpack => LDtkTypes.Worlds.Jetpack.Iid,
            GameWorld.Swing => LDtkTypes.Worlds.Swing.Iid,
            GameWorld.Boss => LDtkTypes.Worlds.Boss.Iid,
            GameWorld.SwingJetpack => LDtkTypes.Worlds.SwingJetpack.Iid,
            _ => throw new Exception("World does not exist: " + gameWorld)
        };

        public static Level GetLevel(Guid iid)
            => ConvertLevel(world.LoadLevel(iid));

        public static Grid BuildWorldGrid()
        {
            int minx = int.MaxValue;
            int maxx = int.MinValue;
            int miny = int.MaxValue;
            int maxy = int.MinValue;

            foreach (LDtkLevel level in world.Levels)
            {
                if (level.WorldX < minx)
                    minx = level.WorldX;
                if (level.WorldY < miny)
                    miny = level.WorldY;
                if (level.WorldX + level.PxWid > maxx)
                    maxx = level.WorldX + level.PxWid;
                if (level.WorldY + level.PxHei > maxy)
                    maxy = level.WorldY + level.PxHei;
            }
            bool[,] layout = new bool[(maxy - miny) / gridSize, (maxx - minx) / gridSize];

            foreach (LDtkLevel level in world.Levels)
            {
                LDtkIntGrid intg = level.GetIntGrid("IntGrid");
                for (int x = 0; x < level.PxWid / gridSize; x++)
                    for (int y = 0; y < level.PxHei / gridSize; y++)
                    {
                        if (intg.GetValueAt(x, y) != 0)
                            layout[(level.WorldY - miny) / gridSize + y, (level.WorldX - minx) / gridSize + x] = true;
                    }
            }

            Vector2 gridPos = new Vector2(minx, miny);

            Sprite[,] sprites = new Sprite[layout.GetLength(0), layout.GetLength(1)];
            foreach (LDtkLevel level in world.Levels)
            {
                foreach (LayerInstance l in level.LayerInstances)
                {
                    if (l._Type == LayerType.IntGrid && !l._Identifier.Contains("Decal") && !l._Identifier.Contains("Bg") && !l._Identifier.Contains("Tiles"))
                    {
                        Texture2D tileset = DataManager.Load(TilesetPath(l));

                        foreach (TileInstance t in l.AutoLayerTiles)
                        {
                            Sprite s = new Sprite(tileset);
                            s.SpriteEffect = (SpriteEffects)t.F;
                            s.SourceRectangle = new Rectangle(t.Src.X, t.Src.Y, l._GridSize, l._GridSize);

                            sprites[(t.Px.Y + l._PxTotalOffsetY + level.Position.Y - (int)gridPos.Y) / l._GridSize, (t.Px.X + l._PxTotalOffsetX + level.Position.X - (int)gridPos.X) / l._GridSize] = s;
                        }
                    }
                }
            }

            return new Grid(gridPos, new GridCollider(Vector2.Zero, gridSize, gridSize, layout), sprites);
        }

        private static Level ConvertLevel(LDtkLevel ldtkLevel)
        {
            List<Entity> entities = new();
            Dictionary<Guid, Entity> possibleChildren = new();
            LevelStaticLights lights = new LevelStaticLights();
            entities.Add(lights);

            T AddPossibleChild<T>(Guid iid, T entity) where T : Entity
            {
                possibleChildren[iid] = entity;
                entities.Add(entity);
                return entity;
            }

            void AttachChildren(Guid parentIid, EntityReference[] children)
            {
                foreach (EntityReference child in children)
                    if (possibleChildren.TryGetValue(child.EntityIid, out Entity childEntity))
                        possibleChildren[parentIid].AddChild(childEntity);
            }

            {
                //Platforms
                foreach (LDtkTypes.Platform platform in ldtkLevel.GetEntities<LDtkTypes.Platform>())
                    AddPossibleChild(platform.Iid, new Platform(platform.Position, platform.Width(), platform.Height(), AlignToCenter(platform.Positions), platform.TimeBetweenPositions, platform.GoingForwards));

                foreach (LDtkTypes.FallingPlatform fallingPlatform in ldtkLevel.GetEntities<LDtkTypes.FallingPlatform>())
                    AddPossibleChild(fallingPlatform.Iid, new FallingPlatform(fallingPlatform.Position, fallingPlatform.Width(), fallingPlatform.Height(), fallingPlatform.Respawning));

                foreach (LDtkTypes.InvisibleWall invisibleWall in ldtkLevel.GetEntities<LDtkTypes.InvisibleWall>())
                    entities.Add(new InvisibleWall(invisibleWall.Position + new Vector2(invisibleWall.OffsetX, invisibleWall.OffsetY), invisibleWall.Width(), invisibleWall.Height()));

                foreach (LDtkTypes.JumpThru jumpThru in ldtkLevel.GetEntities<LDtkTypes.JumpThru>())
                    AddPossibleChild(jumpThru.Iid, new JumpThru(jumpThru.Position, jumpThru.Width(), jumpThru.Height()));

                foreach (LDtkTypes.GlassWall glassWall in ldtkLevel.GetEntities<LDtkTypes.GlassWall>())
                    entities.Add(new GlassWall(glassWall.Position, glassWall.SolidInDirection is LDtkTypes.Direction dir ? dir.ToDirection() : null, glassWall.Width(), glassWall.Height(), glassWall.BreakVelocity));
            }

            {
                //Camera Triggers
                foreach (LDtkTypes.CamBlock camBlock in ldtkLevel.GetEntities<LDtkTypes.CamBlock>())
                    AddPossibleChild(camBlock.Iid, new CameraBlock(camBlock.Position, camBlock.Width(), camBlock.Height()));

                foreach (LDtkTypes.CamLock camLock in ldtkLevel.GetEntities<LDtkTypes.CamLock>())
                    entities.Add(new CameraLock(camLock.Position, camLock.Width(), camLock.Height()));

                foreach (LDtkTypes.CamOffset camOffset in ldtkLevel.GetEntities<LDtkTypes.CamOffset>())
                    entities.Add(new CameraOffset(camOffset.Position, camOffset.Width(), camOffset.Height(), camOffset.Offset - camOffset.Position - new Vector2(gridSize / 2) + new Vector2(camOffset.OffsetX, camOffset.OffsetY)));

                int levelCamWidth = ldtkLevel.GetCustomFields<LDtkTypes.LDtkLevelData>().CamWidth;
                foreach (LDtkTypes.CamZoom camZoom in ldtkLevel.GetEntities<LDtkTypes.CamZoom>())
                    entities.Add(new CameraZoom(camZoom.Position, camZoom.Width(), camZoom.Height(), camZoom.TargetCamWidth, levelCamWidth, camZoom.ZoomTime));
            }

            {
                //Killers
                foreach (LDtkTypes.Spike spike in ldtkLevel.GetEntities<LDtkTypes.Spike>())
                    AddPossibleChild(spike.Iid, new SpikeRow(spike.Position, spike.Width(), spike.Height(), spike.Direction.ToDirection()));

                foreach (LDtkTypes.Fire fire in ldtkLevel.GetEntities<LDtkTypes.Fire>())
                    AddPossibleChild(fire.Iid, new Fire(fire.Position, fire.Size, fire.Direction.ToDirection()));

                foreach (LDtkTypes.Sawblade sawblade in ldtkLevel.GetEntities<LDtkTypes.Sawblade>())
                    entities.Add(new Sawblade(sawblade.Position, sawblade.Size.X / 2, AlignToCenter(sawblade.Positions), sawblade.TimesBetweenPositions, sawblade.GoingForwards));

                foreach (LDtkTypes.DeathTrigger deathTrigger in ldtkLevel.GetEntities<LDtkTypes.DeathTrigger>())
                    entities.Add(new DeathTrigger(deathTrigger.Position, deathTrigger.Size));

                foreach (LDtkTypes.PushingFire pushingFire in ldtkLevel.GetEntities<LDtkTypes.PushingFire>())
                    entities.Add(new PushingFire(pushingFire.Position, pushingFire.Size, pushingFire.Direction.ToDirection(), pushingFire.Speed, pushingFire.StartActive));
            }

            AddNeighbourEntities(ldtkLevel, entities, lights);
            AddTileLayers(ldtkLevel, entities);
            AddLevelLights(ldtkLevel, lights);

            {
                //Swinging
                foreach (LDtkTypes.GrapplingPoint grappling in ldtkLevel.GetEntities<LDtkTypes.GrapplingPoint>())
                    AddPossibleChild(grappling.Iid, new SwingingPoint(grappling.Position, grappling.MaxSwingDistance, AlignToCenter(grappling.Positions), grappling.TimeBetweenPositions, grappling.GoingForwards, Ease.CubeInAndOut));

                foreach (LDtkTypes.RailedPulledBlock railPulled in ldtkLevel.GetEntities<LDtkTypes.RailedPulledBlock>())
                    entities.Add(new RailedPullBlock(railPulled.RailPositions, railPulled.MaxSwingDistance, railPulled.Position, railPulled.Width(), railPulled.Height()));

                foreach (LDtkTypes.SwingTriggered swingTriggered in ldtkLevel.GetEntities<LDtkTypes.SwingTriggered>())
                {
                    SwingTriggered.SpeedTypes speed = swingTriggered.Speed switch
                    {
                        LDtkTypes.Speed.Slow => SwingTriggered.SpeedTypes.Slow,
                        LDtkTypes.Speed.Normal => SwingTriggered.SpeedTypes.Normal,
                        LDtkTypes.Speed.Fast => SwingTriggered.SpeedTypes.Fast,
                        LDtkTypes.Speed.VeryFast => SwingTriggered.SpeedTypes.VeryFast,
                        _ => SwingTriggered.SpeedTypes.Normal
                    };

                    AddPossibleChild(swingTriggered.Iid, new SwingTriggered(swingTriggered.Positions, swingTriggered.MaxSwingDistance, swingTriggered.Position, swingTriggered.Width(), swingTriggered.Height(), speed));
                }
            }

            {
                //Jetpack stuff
                foreach (LDtkTypes.JetpackBooster jetpackBooster in ldtkLevel.GetEntities<LDtkTypes.JetpackBooster>())
                    entities.Add(new JetpackBooster(jetpackBooster.Position, jetpackBooster.Size, jetpackBooster.Direction.ToDirection()));

                foreach (LDtkTypes.Refill refill in ldtkLevel.GetEntities<LDtkTypes.Refill>())
                    entities.Add(new FuelRefill(refill.Position, refill.RespawnTime));
            }

            {
                foreach (LDtkTypes.StreetLight streetLight in ldtkLevel.GetEntities<LDtkTypes.StreetLight>())
                {
                    if (streetLight.TriggerTopLeft is Vector2 v)
                        entities.Add(new StreetLight(streetLight.Position, new Rectangle(streetLight.TriggerTopLeft.Value.ToPoint(), streetLight.TriggerBottomRight.Value.ToPoint() - streetLight.TriggerTopLeft.Value.ToPoint())));
                    else
                        entities.Add(new StreetLight(streetLight.Position));
                }

                foreach (LDtkTypes.HangingWire p in ldtkLevel.GetEntities<LDtkTypes.HangingWire>())
                    entities.Add(new HangingWire(p.ControlPoints.Prepend(p.Position).ToArray()));

                foreach (LDtkTypes.ParticleEmitter particleEmitter in ldtkLevel.GetEntities<LDtkTypes.ParticleEmitter>())
                {
                    if (!CanSpawn(particleEmitter.Iid))
                        continue;

                    ParticleType pT = particleEmitter.Type switch
                    {
                        LDtkTypes.ParticleTypes.Waterfall => Particles.WaterFall,
                        _ => Particles.Debug
                    };

                    entities.Add(new ParticleSoundEmitter(particleEmitter.Position, pT, particleEmitter.Amount, particleEmitter.Direction, pT.Color, particleEmitter.Iid));
                }
            }

            foreach (LDtkTypes.TriggeredDecal decal in ldtkLevel.GetEntities<LDtkTypes.TriggeredDecal>())
            {
                TriggeredDecal.Types type = decal.Type switch
                {
                    LDtkTypes.TrigDecalType.StreetLight => TriggeredDecal.Types.StreetLight,
                    LDtkTypes.TrigDecalType.FallingMachine => TriggeredDecal.Types.FallingMachine,
                    _ => throw new Exception("TriggeredDecal type does not exist: " + decal.Type)
                };

                entities.Add(new TriggeredDecal(decal.Position, decal.Width(), decal.Height(), type, new Rectangle(decal.Pos1.Value.ToPoint(), (decal.Pos2.Value - decal.Pos1.Value).ToPoint()), decal.Iid));
            }

            foreach (LDtkTypes.RespawnArea respawnArea in ldtkLevel.GetEntities<LDtkTypes.RespawnArea>())
                entities.Add(new RespawnTrigger(respawnArea.Position, respawnArea.Size, respawnArea.RespawnPoint));

            foreach (LDtkTypes.ChapterTransition chapterTransition in ldtkLevel.GetEntities<LDtkTypes.ChapterTransition>())
                entities.Add(new ChapterTransition(chapterTransition.Position, chapterTransition.Size, chapterTransition.ToLevel));

            foreach (LDtkTypes.Boss boss in ldtkLevel.GetEntities<LDtkTypes.Boss>())
                entities.Add(new Boss(boss.Position, AlignToCenter(boss.JumpPos)));

            foreach (LDtkTypes.Ghost ghost in ldtkLevel.GetEntities<LDtkTypes.Ghost>())
            {
                string replay = string.IsNullOrEmpty(ghost.Replay) ? $"Other/Ghost-{ghost.Iid}.csv" : ghost.Replay;
                entities.Add(new Ghost(ghost.Position - ghost.Size * ghost.Pivot, replay));
            }

            foreach (LDtkTypes.CutsceneTrigger cutscene in ldtkLevel.GetEntities<LDtkTypes.CutsceneTrigger>())
            {
                CutsceneTrigger.Types type = cutscene.Type switch
                {
                    LDtkTypes.CutsceneType.JetpackStolen => CutsceneTrigger.Types.JetpackStolen,
                    LDtkTypes.CutsceneType.EndingIntro => CutsceneTrigger.Types.EndingIntro,
                    LDtkTypes.CutsceneType.Ending => CutsceneTrigger.Types.Ending,
                    _ => throw new Exception("CutsceneTrigger type does not exist: " + cutscene.Type)
                };

                entities.Add(new CutsceneTrigger(cutscene.Position, cutscene.Size, type, cutscene.Positions, cutscene.Iid));
            }

            foreach (LDtkTypes.TextSpawn text in ldtkLevel.GetEntities<LDtkTypes.TextSpawn>())
                AddPossibleChild(text.Iid, new TextSpawn(text.Position, text.Size, text.Text, text.TextPos + new Vector2(text.XOffset, text.YOffset), text.Color, text.MaxWidth ?? float.PositiveInfinity));

            foreach (LDtkTypes.JetpackPickUp pickUp in ldtkLevel.GetEntities<LDtkTypes.JetpackPickUp>())
            {
                if (!CanSpawn(pickUp.Iid))
                    continue;

                TextSpawn tutorial = pickUp.Tutorial == null ? null : possibleChildren[pickUp.Tutorial.EntityIid] as TextSpawn;
                entities.Add(new JetpackPickUp(pickUp.Position, pickUp.Iid, tutorial));
            }

            foreach (LDtkTypes.ClosingGate closingGate in ldtkLevel.GetEntities<LDtkTypes.ClosingGate>())
                AddClosingGate(closingGate, entities);

            foreach (LDtkTypes.Platform platform in ldtkLevel.GetEntities<LDtkTypes.Platform>())
                AttachChildren(platform.Iid, platform.Children);

            foreach (LDtkTypes.FallingPlatform fallingPlatform in ldtkLevel.GetEntities<LDtkTypes.FallingPlatform>())
                AttachChildren(fallingPlatform.Iid, fallingPlatform.Children);

            //Not added to the entities, missiles are spawned by their ActivationTrigger
            foreach (LDtkTypes.ChaseMissile missile in ldtkLevel.GetEntities<LDtkTypes.ChaseMissile>())
                possibleChildren[missile.Iid] = new ChaseMissile(missile.ControlPoints.Prepend(missile.Position).ToArray(), missile.Time);

            foreach (LDtkTypes.ActivationTrigger activationTrigger in ldtkLevel.GetEntities<LDtkTypes.ActivationTrigger>())
            {
                List<Entity> children = new();

                foreach (EntityReference child in activationTrigger.Children)
                    if (possibleChildren.TryGetValue(child.EntityIid, out Entity childEntity))
                        children.Add(childEntity);

                entities.Add(new ActivationTrigger(activationTrigger.Position, activationTrigger.Size, children, activationTrigger.WaitForMovement));
            }

            foreach (LDtkTypes.ChaseBossTrigger chase in ldtkLevel.GetEntities<LDtkTypes.ChaseBossTrigger>())
            {
                ChaseBoss.SequencesID sequenceID = chase.Sequence switch
                {
                    LDtkTypes.ChaseSequence.Lvl65 => ChaseBoss.SequencesID.Lvl65,
                    LDtkTypes.ChaseSequence.Lvl66 => ChaseBoss.SequencesID.Lvl66,
                    LDtkTypes.ChaseSequence.Lvl68 => ChaseBoss.SequencesID.Lvl68,
                    LDtkTypes.ChaseSequence.Lvl71Bottom => ChaseBoss.SequencesID.Lvl71Bottom,
                    LDtkTypes.ChaseSequence.Lvl71Middle => ChaseBoss.SequencesID.Lvl71Middle,
                    LDtkTypes.ChaseSequence.Lvl71Top => ChaseBoss.SequencesID.Lvl71Top,
                    _ => throw new Exception("ChaseBoss sequence does not exist: " + chase.Sequence)
                };

                //These don't throw, as saving an unfinished trigger in LDtk reloads the running game
                if (chase.Path.Length % 2 == 0)
                {
                    Debug.Log($"ChaseBossTrigger {sequenceID}: the path needs a start, then a peak and a landing for each jump");
                    continue;
                }

                if (chase.Targets.Any((target) => target == null || !possibleChildren.ContainsKey(target.EntityIid)))
                {
                    Debug.Log($"ChaseBossTrigger {sequenceID}: a target is missing or can't be a target");
                    continue;
                }

                Entity[] targets = chase.Targets.Select((target) => possibleChildren[target.EntityIid]).ToArray();
                Vector2[] path = chase.Path.Select((point) => point + new Vector2(0, gridSize / 2)).ToArray();
                entities.Add(new ChaseBossTrigger(chase.Position, chase.Size, sequenceID, path, targets));
            }

            return new Level(ldtkLevel.Iid, ldtkLevel.Identifier, ldtkLevel.Position.ToVector2(), ldtkLevel.Size.ToVector2(), entities, GetPlayerSpawn(ldtkLevel));
        }

        private static void AddClosingGate(LDtkTypes.ClosingGate closingGate, List<Entity> entities)
        {
            bool alreadyClosed = ClosingGate.ClosedGates.ContainsKey(closingGate.Iid);
            ClosingGate gate = new ClosingGate(closingGate.Position, closingGate.Width(), closingGate.Height(), closingGate.Iid);

            Vector2 triggerPos = closingGate.TriggerTopLeft - new Vector2(gridSize / 2);
            CallbackTrigger trigger = new CallbackTrigger(triggerPos, closingGate.TriggerBottomRight - closingGate.TriggerTopLeft, null);
            trigger.OnTriggerEnterAction = (player) =>
            {
                gate.Close();
                Engine.CurrentMap.Data.GetEntity<Boss>()?.Start(alreadyClosed);
                trigger.SelfDestroy();
            };

            entities.Add(gate);
            entities.Add(trigger);
        }

        private static bool CanSpawn(Guid iid)
            => !GameState.CollectedEntityIids.Contains(iid) && !GameState.PersistentEntityIids.Contains(iid);

        private static Vector2? GetPlayerSpawn(LDtkLevel ldtkLevel)
        {
            foreach (LDtkTypes.InitPlayerSpawn initPlayerSpawn in ldtkLevel.GetEntities<LDtkTypes.InitPlayerSpawn>())
                return initPlayerSpawn.Position;

            foreach (LDtkTypes.RespawnArea respawnArea in ldtkLevel.GetEntities<LDtkTypes.RespawnArea>())
                return respawnArea.RespawnPoint;

            return null;
        }

        private static void AddNeighbourEntities(LDtkLevel level, List<Entity> entities, LevelStaticLights lights)
        {
            const int transitionThickness = 2;
            int right = level.WorldX + level.Size.X;
            int bottom = level.WorldY + level.Size.Y;
            List<LDtkLevel> levelsBelow = new();

            foreach (NeighbourLevel neighbourRef in level._Neighbours)
            {
                LDtkLevel neighbour = world.LoadLevel(neighbourRef.LevelIid);

                if (neighbour.Identifier.Contains("Filler"))
                    continue;

                AddLevelLights(neighbour, lights);

                foreach (LDtkTypes.StreetLight streetLight in neighbour.GetEntities<LDtkTypes.StreetLight>())
                    if (streetLight.TriggerTopLeft == null)
                        lights.Add(StreetLight.CreateLight(streetLight.Position));

                int top = Math.Max(level.WorldY, neighbour.WorldY);
                int height = Math.Min(bottom, neighbour.WorldY + neighbour.Size.Y) - top;
                int left = Math.Max(level.WorldX, neighbour.WorldX);
                int width = Math.Min(right, neighbour.WorldX + neighbour.Size.X) - left;

                switch (neighbourRef.Dir)
                {
                    case "w":
                        entities.Add(new LevelTransition(new Vector2(level.WorldX - 1, top), new Vector2(transitionThickness, height), neighbour.Iid, Direction.Left));
                        break;
                    case "e":
                        entities.Add(new LevelTransition(new Vector2(right - 1, top), new Vector2(transitionThickness, height), neighbour.Iid, Direction.Right));
                        break;
                    case "n":
                        entities.Add(new LevelTransition(new Vector2(left, level.WorldY - 1), new Vector2(width, transitionThickness), neighbour.Iid, Direction.Up));
                        break;
                    case "s":
                        entities.Add(new LevelTransition(new Vector2(left, bottom - 1), new Vector2(width, transitionThickness), neighbour.Iid, Direction.Down));
                        levelsBelow.Add(neighbour);
                        break;
                }
            }

            int x = level.WorldX;
            foreach (LDtkLevel below in levelsBelow.OrderBy((l) => l.WorldX))
            {
                if (below.WorldX > x)
                    entities.Add(FallDeathTrigger(x, below.WorldX, bottom));

                x = Math.Max(x, below.WorldX + below.Size.X);
            }

            if (x < right)
                entities.Add(FallDeathTrigger(x, right, bottom));
        }

        private static void AddTileLayers(LDtkLevel level, List<Entity> entities)
        {
            //LDtk lists layers from top to bottom, and the first entity added draws at the back
            for (int i = level.LayerInstances.Length - 1; i >= 0; i--)
            {
                LayerInstance l = level.LayerInstances[i];

                switch (l._Identifier)
                {
                    case "BgTiles":
                        AddTiles(l, l.AutoLayerTiles, level, entities, -3);
                        break;
                    case "DecalIntGrid":
                        AddTiles(l, l.AutoLayerTiles, level, entities, -2);
                        break;
                    case "Tiles":
                        AddTiles(l, l.GridTiles, level, entities, -2);
                        break;
                    case "AnimatedTiles":
                        AddAnimatedTiles(l, level, entities, -1);
                        break;
                    case "Lights":
                        AddTiles(l, l.GridTiles, level, entities, -1);
                        break;
                }
            }
        }

        private static void AddTiles(LayerInstance l, TileInstance[] tiles, LDtkLevel level, List<Entity> entities, int layer)
        {
            Texture2D tileset = DataManager.Load(TilesetPath(l));

            foreach (TileInstance t in tiles)
            {
                Sprite s = new Sprite(tileset);
                s.SpriteEffect = (SpriteEffects)t.F;
                s.SourceRectangle = new Rectangle(t.Src.X, t.Src.Y, l._GridSize, l._GridSize);

                entities.Add(new Tile(TileWorldPos(l, t, level), l._GridSize, l._GridSize, s) { Layer = layer });
            }
        }

        private static void AddAnimatedTiles(LayerInstance l, LDtkLevel level, List<Entity> entities, int layer)
        {
            TileCustomMetadata[] animations = file.Defs.Tilesets.First((tileset) => tileset.Uid == l._TilesetDefUid).CustomData;

            foreach (TileInstance t in l.GridTiles)
            {
                TileCustomMetadata animation = animations.FirstOrDefault((a) => a.TileId == t.T);
                if (animation == null)
                    continue;

                Sprite s = new Sprite();
                s.Add(AnimData.All[animation.Data]);

                entities.Add(new Tile(TileWorldPos(l, t, level), l._GridSize, l._GridSize, s) { Layer = layer });
            }
        }

        private static void AddLevelLights(LDtkLevel level, LevelStaticLights lights)
        {
            foreach (LDtkTypes.Light p in level.GetEntities<LDtkTypes.Light>())
            {
                Color color = new Color(p.Color, p.Opacity);
                Color transparent = new Color(p.Color, 0);

                Light light = p.Range == 360
                    ? new CircleLight(p.Position, p.Length, color, transparent)
                    : new ArcLight(p.Position, p.Direction, p.Range, p.Length, color, transparent);
                light.CollideWithWalls = p.CollideWithWalls;

                lights.Add(light, p.BlinkTime);
            }

            foreach (LayerInstance l in level.LayerInstances)
                if (l._Identifier == "AnimatedTiles" || l._Identifier == "Lights")
                    AddSliceLights(l, level, lights);
        }

        private static void AddSliceLights(LayerInstance l, LDtkLevel level, LevelStaticLights lights)
        {
            List<Animation.Slice> slices = DataManager.LoadAseprite(TilesetPath(l)).Slices;

            foreach (TileInstance t in l.GridTiles)
            {
                Rectangle tileRect = new Rectangle(t.Src.X, t.Src.Y, l._GridSize, l._GridSize);

                foreach (Animation.Slice slice in slices)
                    if (tileRect.Contains(slice.Rect.Location))
                        lights.Add(CreateSliceLight(slice, TileWorldPos(l, t, level) + (slice.Rect.Location - t.Src).ToVector2()));
            }
        }

        private static Light CreateSliceLight(Animation.Slice slice, Vector2 position)
        {
            float direction = SliceValue(slice.Name, 'D');
            float length = SliceValue(slice.Name, 'L');
            float range = SliceValue(slice.Name, 'R');

            Color transparent = new Color(slice.Color, 0);

            if (range == 360)
                return new CircleLight(position, length, slice.Color, transparent) { CollideWithWalls = false };

            if (slice.Name[0] == 'F')
                return new QuadPointLight(position + new Vector2(slice.Rect.Width, 0), position + new Vector2(0, slice.Rect.Height), direction, range, length, slice.Color, transparent);

            return new QuadPointLight(position, position + slice.Rect.Size.ToVector2(), direction, range, length, slice.Color, transparent);
        }

        private static float SliceValue(string sliceName, char key)
        {
            int start = sliceName.LastIndexOf(key) + 1;
            int end = sliceName.IndexOf(' ', start);
            string value = end == -1 ? sliceName.Substring(start) : sliceName.Substring(start, end - start);
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        private static string TilesetPath(LayerInstance l)
            => System.IO.Path.ChangeExtension(l._TilesetRelPath, null);

        private static Vector2 TileWorldPos(LayerInstance l, TileInstance t, LDtkLevel level)
            => new Vector2(t.Px.X + l._PxTotalOffsetX + level.Position.X, t.Px.Y + l._PxTotalOffsetY + level.Position.Y);

        private static DeathTrigger FallDeathTrigger(int fromX, int toX, int levelBottom)
            => new DeathTrigger(new Vector2(fromX, levelBottom + 10), new HurtBox(new AABBCollider(Vector2.Zero, toX - fromX, gridSize), instaDeath: true));

        private static int Width(this ILDtkEntity ldtkEntity)
            => (int)ldtkEntity.Size.X;
        private static int Height(this ILDtkEntity ldtkEntity)
            => (int)ldtkEntity.Size.Y;
        private static Vector2[] AlignToCenter(Vector2[] positions)
        {
            if (positions == null) return null;

            return positions.Select((position) => position - new Vector2(gridSize / 2)).ToArray();
        }
        private static Direction ToDirection(this LDtkTypes.Direction ldtkDirection)
        {
            switch (ldtkDirection)
            {
                case LDtkTypes.Direction.Up:
                    return Direction.Up;
                case LDtkTypes.Direction.Down:
                    return Direction.Down;
                case LDtkTypes.Direction.Left:
                    return Direction.Left;
                case LDtkTypes.Direction.Right:
                    return Direction.Right;
                default:
                    return Direction.Null;
            }
        }
    }
}
