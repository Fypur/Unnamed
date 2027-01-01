#if DEBUG
using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.IO;

namespace Unnamed
{
    public static class DebugTools
    {
        public static string LevelArgument; //The level given on the command line

        private static FileSystemWatcher watcher;
        private static volatile bool ldtkFileChanged; //Set from the watcher's thread
        private static bool waitingRefresh;

        public static string StartLevel => LevelArgument ?? LevelIids.DebugStart.ToString();

        public static void Initialize()
        {
            string sourceContentDir = FindSourceContentDirectory();
            if (sourceContentDir == null)
                return;

            watcher = new FileSystemWatcher(sourceContentDir);
            watcher.NotifyFilter = NotifyFilters.LastWrite;
            watcher.Filter = "*.ldtk";
            watcher.Changed += (sender, e) => ldtkFileChanged = true;
            watcher.EnableRaisingEvents = true;
        }

        public static void Update()
        {
            if (Input.GetKeyDown(Keys.F3))
                Debug.DebugMode = !Debug.DebugMode;

            if (ldtkFileChanged)
            {
                ldtkFileChanged = false;
                RefreshLDtk();
            }

            //The other shortcuts are for the game, not the menus
            if (Platformer.Paused || !Platformer.InGame)
                return;

            if (!Platformer.WorldStopped)
                GhostRecorder.Update();

            if (Input.GetKeyDown(Keys.B))
                Debug.Clear();

            if (Input.GetKeyDown(Keys.V))
                Platformer.Player.ExactPos = Input.MousePos;

            if (Input.GetKeyDown(Keys.R))
                GameState.ReloadLevel();

            if (Input.GetKeyDown(Keys.D2))
                RefreshLDtk();

            if (Input.GetKey(Keys.P))
                ZoomCamera(-1);
            if (Input.GetKey(Keys.O))
                ZoomCamera(1);

            if (Input.GetKey(Keys.LeftAlt))
            {
                TransitionWith(Keys.Up, Direction.Up);
                TransitionWith(Keys.Left, Direction.Left);
                TransitionWith(Keys.Right, Direction.Right);
                TransitionWith(Keys.Down, Direction.Down);
            }
        }

        //By 16x9 each frame, around the middle of the camera
        private static void ZoomCamera(int direction)
        {
            GameCamera camera = Platformer.GameCam;
            int width = camera.Width + 16 * direction;
            int height = camera.Height + 9 * direction;
            camera.Pos += new Vector2(camera.Width - width, camera.Height - height) / 2;
            camera.Size = new Vector2(width, height);
        }

        private static void TransitionWith(Keys key, Direction direction)
        {
            if (!Input.GetKeyDown(key))
                return;

            foreach (LevelTransition transition in Engine.CurrentMap.Data.GetEntities<LevelTransition>())
                if (transition.Direction == direction)
                {
                    LevelTransition.InstaTransition(transition.ToLevel);
                    return;
                }
        }

        //The Content folder of the project, where LDtk saves World.ldtk
        public static string FindSourceContentDirectory()
        {
            for (DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
                if (File.Exists(Path.Combine(dir.FullName, "Unnamed.csproj")))
                    return Path.Combine(dir.FullName, "Content");

            return null;
        }

        //LDtk saves in several writes: the file is copied 2 s after the first one, then the world is rebuilt
        private static void RefreshLDtk()
        {
            string sourceContentDir = FindSourceContentDirectory();
            if (Platformer.Player == null || sourceContentDir == null || waitingRefresh)
                return;

            waitingRefresh = true;

            Tile timerHolder = (Tile)Engine.CurrentMap.Instantiate(new Tile(Vector2.Zero, 0, 0, Sprite.None));
            timerHolder.AddComponent(new Timer(2, null, () =>
            {
                waitingRefresh = false;

                File.Copy(Path.Combine(sourceContentDir, "World.ldtk"), "Content/World.ldtk", true);
                LevelManager.LoadFile("Content/World.ldtk");

                GameState.ReloadWorld(() => Platformer.Player?.InstaDeath());
                timerHolder.SelfDestroy();
            }));
        }
    }
}
#endif
