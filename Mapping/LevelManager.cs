using Fiourp;
using LDtk;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using System.Linq;

namespace Unnamed
{
    public static class LevelManager
    {
        private static LDtkFile file;
        private static LDtkWorld world;

        public static Grid CurrentGrid;

        public static void LoadLDtkFile(string path)
        {
            file = LDtkFile.FromFile(path);
        }

        public static void LoadLDtkWorld(int worldID)
        {
            world = file.Worlds[worldID];

            CurrentGrid = LoadWorldGrid();
        }

        private static Grid LoadWorldGrid()
        {
            int minx = int.MaxValue;
            int maxx = int.MinValue;
            int miny = int.MaxValue;
            int maxy = int.MinValue;
            int gridSize = world.LoadLevel(0).GetIntGrid("IntGrid").TileSize;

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
                        string tileSet = System.IO.Path.ChangeExtension(l._TilesetRelPath, null);
                        if (!DataManager.Textures.ContainsKey(tileSet))
                            DataManager.Textures[tileSet] = DataManager.Load(tileSet);

                        foreach (TileInstance t in l.AutoLayerTiles)
                        {
                            Sprite s = new Sprite(DataManager.Textures[tileSet]);
                            s.SpriteEffect = (SpriteEffects)t.F;
                            s.SourceRectangle = new Rectangle(t.Src.X, t.Src.Y, l._GridSize, l._GridSize);

                            sprites[(t.Px.Y + l._PxTotalOffsetY + level.Position.Y - (int)gridPos.Y) / l._GridSize, (t.Px.X + l._PxTotalOffsetX + level.Position.X - (int)gridPos.X) / l._GridSize] = s;
                        }
                    }
                }
            }

            return new Grid(gridPos, new GridCollider(Vector2.Zero, gridSize, gridSize, layout), sprites);
        }

        public static void LoadLDtkLevel(LDtkLevel ldtkLevel)
        {
            List<Entity> entities = new();

            {
                //Platforms
                foreach (LDtkTypes.FallingPlatform fallingPlatform in ldtkLevel.GetEntities<LDtkTypes.FallingPlatform>())
                    entities.Add(new FallingPlatform(fallingPlatform.Position, fallingPlatform.Width(), fallingPlatform.Height(), fallingPlatform.Respawning));

                foreach (LDtkTypes.InvisibleWall invisibleWall in ldtkLevel.GetEntities<LDtkTypes.InvisibleWall>())
                    entities.Add(new InvisibleWall(invisibleWall.Position, invisibleWall.Width(), invisibleWall.Height()));

                foreach (LDtkTypes.JumpThru jumpThru in ldtkLevel.GetEntities<LDtkTypes.JumpThru>())
                    entities.Add(new JumpThru(jumpThru.Position, jumpThru.Width(), jumpThru.Height()));

                foreach (LDtkTypes.GlassWall glassWall in ldtkLevel.GetEntities<LDtkTypes.GlassWall>())
                    entities.Add(new GlassWall(glassWall.Position, glassWall.SolidInDirection is LDtkTypes.Direction dir ? dir.ToDirection() : null, glassWall.Width(), glassWall.Height(), glassWall.BreakVelocity));
            }

            {
                //Camera Triggers
                foreach (LDtkTypes.CamBlock camBlock in ldtkLevel.GetEntities<LDtkTypes.CamBlock>())
                    entities.Add(new CameraBlock(camBlock.Position, camBlock.Width(), camBlock.Height()));

                foreach (LDtkTypes.CamLock camLock in ldtkLevel.GetEntities<LDtkTypes.CamLock>())
                    entities.Add(new CameraLock(camLock.Position, camLock.Width(), camLock.Height()));

                foreach (LDtkTypes.CamOffset camOffset in ldtkLevel.GetEntities<LDtkTypes.CamOffset>())
                    entities.Add(new CameraOffset(camOffset.Position, camOffset.Width(), camOffset.Height(), camOffset.Offset));

                foreach (LDtkTypes.CamZoom camZoom in ldtkLevel.GetEntities<LDtkTypes.CamZoom>())
                    entities.Add(new CameraZoom(camZoom.Position, camZoom.Width(), camZoom.Height(), camZoom.TargetCamWidth, camZoom.ZoomTime));
            }

            {
                //Killers
                foreach (LDtkTypes.Spike spike in ldtkLevel.GetEntities<LDtkTypes.Spike>())
                    entities.Add(new SpikeRow(spike.Position, spike.Width(), spike.Height(), spike.Direction.ToDirection()));

                foreach (LDtkTypes.Fire fire in ldtkLevel.GetEntities<LDtkTypes.Fire>())
                    entities.Add(new Fire(fire.Position, fire.Size, fire.Direction.ToDirection()));

                foreach (LDtkTypes.Sawblade sawblade in ldtkLevel.GetEntities<LDtkTypes.Sawblade>())
                    entities.Add(new Sawblade(sawblade.Position, sawblade.Size.X / 2, AlignToCenter(sawblade.Positions), sawblade.TimesBetweenPositions, sawblade.GoingForwards));

                foreach (LDtkTypes.DeathTrigger deathTrigger in ldtkLevel.GetEntities<LDtkTypes.DeathTrigger>())
                    entities.Add(new DeathTrigger(deathTrigger.Position, deathTrigger.Size));

                {
                    //Automatic downwards death trigger
                    PriorityQueue<int, int> downNeighbourBegin = new();
                    PriorityQueue<int, int> downNeighbourEnd = new();
                    foreach (NeighbourLevel neighbourLevelId in ldtkLevel._Neighbours)
                    {
                        LDtkLevel neighbourLevel = Platformer.World.LoadLevel(neighbourLevelId.LevelIid);
                        downNeighbourBegin.Enqueue(neighbourLevel.WorldX, neighbourLevel.WorldX);
                        downNeighbourEnd.Enqueue(neighbourLevel.WorldX + neighbourLevel.Size.X, neighbourLevel.WorldX + neighbourLevel.Size.X);
                    }

                    if (downNeighbourBegin.Count == 0)
                        entities.Add(new DeathTrigger(ldtkLevel.Position.ToVector2() + new Vector2(0, ldtkLevel.Size.Y + 10), new Vector2(ldtkLevel.Size.X, CurrentGrid.GridCollider.TileHeight)));
                    else
                    {
                        while (downNeighbourBegin.Count > 0)
                        {
                            int begin = downNeighbourBegin.Dequeue();
                            int end = downNeighbourEnd.Dequeue();
                            entities.Add(new DeathTrigger(new Vector2(begin, ldtkLevel.Position.Y + ldtkLevel.Size.Y + 10), new Vector2(end - begin, CurrentGrid.GridCollider.TileHeight)));
                        }
                    }
                }
            }


            {
                //Swinging
                foreach (LDtkTypes.GrapplingPoint grappling in ldtkLevel.GetEntities<LDtkTypes.GrapplingPoint>())
                    entities.Add(new SwingingPoint(grappling.Position, grappling.MaxSwingDistance, AlignToCenter(grappling.Positions), grappling.TimeBetweenPositions, grappling.GoingForwards));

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

                    entities.Add(new SwingTriggered(swingTriggered.Positions, swingTriggered.MaxSwingDistance, swingTriggered.Position, swingTriggered.Width(), swingTriggered.Height(), speed));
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
                {
                    p.ControlPoints.Prepend(p.Position);
                    entities.Add(new HangingWire(p.ControlPoints));
                }

                foreach (LDtkTypes.ParticleEmitter particleEmitter in ldtkLevel.GetEntities<LDtkTypes.ParticleEmitter>())
                {
                    /*if (LevelManager.NonRespawnEntityIIds.Contains(particleEmitter.Iid))
                        continue;*/

                    ParticleType pT = particleEmitter.Type switch
                    {
                        LDtkTypes.ParticleTypes.Waterfall => Particles.WaterFall,
                        _ => Particles.Debug
                    };

                    entities.Add(new ParticleSoundEmitter(particleEmitter.Position, pT, particleEmitter.Amount, particleEmitter.Direction, pT.Color, particleEmitter.Iid));
                }

                /*foreach (LDtkTypes.Collectable p in ldtkLevel.GetEntities<LDtkTypes.Collectable>())
                    if ((!NonRespawnEntityIIds.Contains(p.Iid))
                        && (!Engine.CurrentMap.Data.EntitiesByType.ContainsKey(typeof(RAM)) ||
                            Engine.CurrentMap.Data.GetEntities<RAM>().TrueForAll((collected) => ((RAM)collected).iid != p.Iid)))
                        entities.Add(new RAM(p.Position, p.Iid));*/
            }

            {
                if (Platformer.Player == null)
                    foreach (LDtkTypes.InitPlayerSpawn initPlayerSpawn in ldtkLevel.GetEntities<LDtkTypes.InitPlayerSpawn>())
                        Engine.CurrentMap.Instantiate(new Player(initPlayerSpawn.Position));

                foreach (LDtkTypes.RespawnArea respawnArea in ldtkLevel.GetEntities<LDtkTypes.RespawnArea>())
                    entities.Add(new RespawnTrigger(respawnArea.Position, respawnArea.Size, respawnArea.RespawnPoint));
            }


            {
                foreach (LDtkTypes.Boss boss in ldtkLevel.GetEntities<LDtkTypes.Boss>())
                    entities.Add(new Boss(boss.Position));
            }

            {

            }
        }

        public static void ReloadCurrentLevel()
        {

        }



        private static int Width(this ILDtkEntity ldtkEntity)
            => (int)ldtkEntity.Size.X;
        private static int Height(this ILDtkEntity ldtkEntity)
            => (int)ldtkEntity.Size.Y;
        private static Vector2[] AlignToCenter(Vector2[]? positions)
        {
            if (positions == null) return null;

            for (int i = 0; i < positions.Length; i++)
                positions[i] -= new Vector2(CurrentGrid.GridCollider.TileWidth, CurrentGrid.GridCollider.TileHeight);
            return positions;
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
