using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Unnamed
{
    public static class GameState
    {
        public static Level CurrentLevel { get; private set; }
        public static Grid CurrentGrid { get; private set; }
        public static bool ChangingLevel { get; private set; }

        public static HashSet<Guid> CollectedEntityIids = new();
        public static HashSet<Guid> PersistentEntityIids = new();
        public static HashSet<Guid> TriggeredDecalIids = new();
        private static List<Entity> keptUntilLevelChange = new();
        private static Action pendingLoad;

        public static void StartWorld(GameWorld world, string levelIdentifier)
        {
            LevelManager.LoadWorld(world);
            LoadGrid();

            CurrentLevel = LevelManager.GetLevel(levelIdentifier);

            if (CurrentLevel.PlayerSpawn is not Vector2 spawn)
                throw new Exception($"Level {levelIdentifier} has no InitPlayerSpawn or RespawnArea to start from");

            Engine.CurrentMap.Instantiate(new Player(spawn));
            CurrentLevel.Load();
            Engine.CurrentMap.ProcessEntityChanges();

            SetCameraBounds(CurrentLevel);
            Platformer.Player.MoveToGroundedRespawnPoint();
            Platformer.GameCam.Pos = Platformer.GameCam.InBoundsPos(Platformer.Player.MiddlePos);
        }

        public static void ReloadLevel(Action onLoaded = null)
        {
            pendingLoad += () =>
            {
                CurrentLevel.Unload();
                Engine.CurrentMap.ProcessEntityChanges();

                EnterRebuiltLevel(CurrentLevel.Identifier);
                onLoaded?.Invoke();
            };
        }

        public static void SwitchToLevel(string levelIdentifier, Action onLoaded = null)
        {
            pendingLoad += () =>
            {
                UnloadKeptEntities(new List<Entity>(keptUntilLevelChange));
                keptUntilLevelChange.Clear();
                CurrentLevel.Unload();
                Engine.CurrentMap.ProcessEntityChanges();

                EnterRebuiltLevel(levelIdentifier);
                SetCameraBounds(CurrentLevel);
                onLoaded?.Invoke();
            };
        }

        public static void ReloadWorld(Action onLoaded = null)
        {
            pendingLoad += () =>
            {
                string levelIdentifier = CurrentLevel.Identifier;

                CurrentLevel.Unload();
                Engine.CurrentMap.Destroy(CurrentGrid);
                Engine.CurrentMap.ProcessEntityChanges();

                LevelManager.LoadWorld(LevelManager.CurrentWorld);
                LoadGrid();
                EnterRebuiltLevel(levelIdentifier);
                SetCameraBounds(CurrentLevel);
                onLoaded?.Invoke();
            };
        }

        public static void RestartGame()
        {
            pendingLoad += () =>
            {
                Platformer.EndGame();
                Platformer.StartGame();
            };
        }

        public static void SaveAndExitToMenu()
        {
            pendingLoad += () =>
            {
                Saving.SaveAndLoad(new SaveData()
                {
                    CurrentLevel = CurrentLevel.Identifier,
                    CurrentWorld = (int)LevelManager.CurrentWorld,
                    WorldUnlocked = Platformer.WorldsUnlocked,
                    CanJetpack = Platformer.Player.CanJetpack,
                });

                Audio.GetBus("Sound effects").stopAllEvents(FMOD.Studio.STOP_MODE.IMMEDIATE);
                UI.CloseMenus();
                UI.Remove(UI.Get<ScreenWipe>(UILayer.Game)); //It would respawn a player that doesn't exist anymore
                Platformer.EndGame();
                TitleScreen.Open();
            };
        }

        public static Level BeginLevelChange(string levelIdentifier, out Action finish)
        {
            Level oldLevel = CurrentLevel;
            List<Entity> kept = new(keptUntilLevelChange);
            keptUntilLevelChange.Clear();

            ChangingLevel = true;
            CurrentLevel = LevelManager.GetLevel(levelIdentifier);
            CurrentLevel.Load();

            finish = () =>
            {
                ChangingLevel = false;
                UnloadKeptEntities(kept);
                oldLevel.Unload();
            };

            return CurrentLevel;
        }

        public static void KeepUntilLevelChange(Entity entity)
        {
            CurrentLevel.DontDestroyOnUnload(entity);
            keptUntilLevelChange.Add(entity);
        }

        public static Rectangle GetCameraBounds(Level level)
        {
            Vector2 size = level.Size;
            if (size.Y == 184)
                size.Y = 180;

            return new Rectangle(level.Pos.ToPoint(), size.ToPoint());
        }

        public static void SetCameraBounds(Level level)
            => Platformer.GameCam.Bounds = GetCameraBounds(level);

        public static void ProcessPendingLoads()
        {
            while (pendingLoad != null)
            {
                Action load = pendingLoad;
                pendingLoad = null;
                load();
            }
        }

        public static void Reset()
        {
            CurrentLevel = null;
            CurrentGrid = null;
            ChangingLevel = false;
            pendingLoad = null;
            keptUntilLevelChange.Clear();
            CollectedEntityIids.Clear();
            PersistentEntityIids.Clear();
            TriggeredDecalIids.Clear();
            Boss.Dead = false;
            ClosingGate.ClosedGates.Clear();
        }

        private static void LoadGrid()
        {
            CurrentGrid = LevelManager.BuildWorldGrid();
            Engine.CurrentMap.Instantiate(CurrentGrid);
        }

        private static void EnterRebuiltLevel(string levelIdentifier)
        {
            CurrentLevel = LevelManager.GetLevel(levelIdentifier);
            CurrentLevel.Load();
            Engine.CurrentMap.ProcessEntityChanges();
        }

        private static void UnloadKeptEntities(List<Entity> entities)
        {
            foreach (Entity entity in entities)
                Engine.CurrentMap.Destroy(entity);
        }
    }
}
