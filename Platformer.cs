using Fiourp;
using FMOD.Studio;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

namespace Unnamed
{
    public class Platformer : Game
    {
        public static Platformer Instance;
        public static GraphicsDeviceManager GraphicsManager;
        private static GameRenderer renderer;

        //The world stops during a pause and a freeze: only the camera, the UI and the audio keep running
        public static bool Paused { get; private set; }
        public static bool CanPause = true;
        private static float freezeTimeLeft;
        public static bool WorldStopped => Paused || freezeTimeLeft > 0;
        private static bool worldWasStopped;
        private static Input.State lastWorldInput;
        private static readonly ControlList pauseControls = new ControlList(Keys.Escape, Buttons.Start);

        public static Player Player;
        public static bool InGame => GameState.CurrentLevel != null;

        public static GameCamera GameCam;

        public static EventInstance Music;
        public static EventInstance WindAmbience;
        public static ParallaxBackground BackgroundTile;
        public static float TimeScale = 1;
        public static bool InputLocked = false;
        public static float Brightness = 1;
        public static Input.State? HeldInput;

        public static Vector2 GameDefaultSize = new Vector2(320, 180);

        public const int MaxWorlds = 3;
        public static string InitLevel; //Iid or identifier of the level
        public static int WorldsUnlocked = 0;
        public static SaveData Save;

        public Platformer()
        {
            Instance = this;
            GraphicsManager = new GraphicsDeviceManager(this);

            Content.RootDirectory = "Content";
            IsMouseVisible = true;
        }

        protected override void Initialize()
        {
            Engine.Initialize(GraphicsManager, Window, Content, 1280, 720, new RenderTarget2D(GraphicsDevice, 1280, 720, false, GraphicsDevice.PresentationParameters.BackBufferFormat, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents), "Utility/SpriteData.xml");

            LevelManager.LoadFile("Content/World.ldtk");

            base.Initialize();

            GameCam = new GameCamera(Vector2.Zero, Engine.RenderTarget.Width, Engine.RenderTarget.Height);
            renderer = new GameRenderer(GraphicsDevice, Content);

#if DEBUG
            InitLevel = DebugTools.StartLevel;
            WorldsUnlocked = 3;
            StartGame();
            DebugTools.Initialize();
#else
            TitleScreen.Open();
#endif
        }

        protected override void LoadContent()
        {
            Drawing.Init(new SpriteBatch(GraphicsDevice), Content.Load<SpriteFont>("font"));

            UI.Theme = new GameTheme();

            Engine.CurrentMap = new Map();

            Save = Saving.Load();
            LoadWorldSave(Save);
            LoadOptionsSave(Save);
        }

        protected override void Update(GameTime gameTime)
        {
            if (IsActive)
                Input.UpdateState();
            else
                Input.CurrentState = new Input.State();

            Engine.Deltatime = (float)gameTime.ElapsedGameTime.TotalSeconds * TimeScale;

            if (pauseControls.IsAnyDown())
                Pause();

            if (Input.GetKeyDown(Keys.F11))
            {
                Options.SetFullScreen(!Options.IsFullScreen);
                SaveOptions();
            }

            if (InGame && !Paused && freezeTimeLeft > 0)
                freezeTimeLeft -= Engine.Deltatime;

            bool worldRuns = InGame && !WorldStopped;
            if (worldRuns && worldWasStopped)
                Input.OldState = lastWorldInput;
            worldWasStopped = !worldRuns;

            Input.State currentState = Input.CurrentState;
            Input.State oldState = Input.OldState;

            if (InputLocked)
            {
                Input.CurrentState = new Input.State();
                Input.OldState = new Input.State();
            }

            if (HeldInput is Input.State held)
            {
                Input.CurrentState = held;
                Input.OldState = held;
            }

            if (worldRuns)
            {
                Engine.CurrentMap.Update();
                lastWorldInput = currentState;
            }

            if (InGame && !Paused)
                Platformer.GameCam.Update();

            if (worldRuns)
                Engine.CurrentMap.LateUpdate();

            Input.CurrentState = currentState;
            Input.OldState = oldState;

            UI.Update((float)gameTime.ElapsedGameTime.TotalSeconds, WorldStopped);
            GameState.ProcessPendingLoads();

            if (!Paused && InGame)
                Platformer.GameCam.LateUpdate();

#if DEBUG
            DebugTools.Update();
#endif

            if (IsActive)
                Input.UpdateOldState();
            else
                Input.OldState = new Input.State();


            Audio.Update();

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            if (InGame)
                renderer.Draw();

            GraphicsDevice.SetRenderTarget(null);
            GraphicsDevice.Clear(Color.Black);

            if (InGame)
                renderer.DrawToScreen(Brightness);

            UI.Render();


            Drawing.Begin(SpriteSortMode.BackToFront, BlendState.NonPremultiplied);

            Drawing.DebugString();

            Drawing.End();

            base.Draw(gameTime);
        }

        public static void StartGame()
        {
            var map = new Map();
            Engine.CurrentMap = map;
            Platformer.GameCam.Size = GameDefaultSize;

            (GameWorld initWorld, Guid initLevel) = LevelManager.FindLevel(InitLevel);
            GameState.StartWorld(initWorld, initLevel);

            BackgroundTile = (ParallaxBackground)Engine.CurrentMap.Instantiate(new ParallaxBackground(new Sprite[] { new Sprite(DataManager.Textures["bg/bg2/Layer 1"]), new Sprite(DataManager.Textures["bg/bg2/Layer 2"]), new Sprite(DataManager.Textures["bg/bg2/Layer 3"]), new Sprite(DataManager.Textures["bg/bg2/Layer 4"]), new Sprite(DataManager.Textures["bg/bg2/Layer 5"]) }, new float[] { 0, 0.05f, 0.1f, 0.15f, 0.2f }));

#if RELEASE
            Player.CanJetpack = LevelManager.CurrentWorld == GameWorld.Boss || LevelManager.CurrentWorld == GameWorld.SwingJetpack || Save.CanJetpack.Value;
#endif

            WindAmbience = Audio.PlayEvent("Ambience/WindAmbience");

            if (LevelManager.CurrentWorld == GameWorld.Jetpack)
                Music = Audio.PlayEvent("Soundtrack/Music");
            else if (LevelManager.CurrentWorld == GameWorld.Swing)
                Music = Audio.PlayEvent("Soundtrack/MusicAtmo");
            else if (LevelManager.CurrentWorld == GameWorld.Boss)
            {
                if (initLevel == LevelIids.BossStart || initLevel == LevelIids.BeforeBoss)
                    Music = Audio.PlayEvent("Soundtrack/Prefight");
                else if (initLevel != LevelIids.Ending)
                    Music = Audio.PlayEvent("Soundtrack/Chase");

            }
        }

        public static void EndGame()
        {
            List<Entity> l = new(Engine.CurrentMap.Data.Entities.Items);

            foreach (Entity entity in l)
                entity.OnDestroy();

            Engine.CurrentMap.Data.Entities.ProcessChanges();

            Engine.CurrentMap.Data = new MapData(); //Need to clear mapdata so that this update cycle is not finished

            Engine.CurrentMap = new Map();
            Platformer.Player = null;

            GameState.Reset();

            Platformer.CanPause = true;
            freezeTimeLeft = 0;
            worldWasStopped = false;

            Audio.StopEvent(Music);
            Audio.StopEvent(WindAmbience);
        }

        public static void LoadWorldSave(SaveData save)
        {
            InitLevel = save.CurrentLevel;
            WorldsUnlocked = save.WorldUnlocked.Value;

            Save = save;
        }

        public static void LoadOptionsSave(SaveData save)
        {
            Options.SetSize(save.ScreenSize.Value);
            Options.SetFullScreen(save.FullScreen ?? false);
            Audio.SetMasterVolume(save.MasterVolume.Value / 10f);
            Audio.SetGroupVolume("Musics", save.MusicVolume.Value / 10f);
            Audio.SetGroupVolume("Sound effects", save.SFXVolume.Value / 10f);
            Audio.SetGroupVolume("Ambience", save.SFXVolume.Value / 10f);

            Player.JumpControls = new(save.jumpControls);
            Player.JetpackControls = new(save.jetpackControls);
            Player.SwingControls = new(save.swingControls);
            Player.UpControls = new(save.upControls);
            Player.DownControls = new(save.downControls);
            Player.LeftControls = new(save.leftControls);
            Player.RightControls = new(save.rightControls);
        }

        public static void SaveOptions()
        {
            Saving.Save(new SaveData()
            {
                ScreenSize = Options.Size,
                FullScreen = Options.IsFullScreen,
                MasterVolume = (int)Math.Round(Audio.GetMasterVolume() * 10),
                MusicVolume = (int)Math.Round(Audio.GetGroupVolume("Musics") * 10),
                SFXVolume = (int)Math.Round(Audio.GetGroupVolume("Sound effects") * 10),
                jumpControls = Player.JumpControls.Controls.ToArray(),
                jetpackControls = Player.JetpackControls.Controls.ToArray(),
                swingControls = Player.SwingControls.Controls.ToArray(),
                upControls = Player.UpControls.Controls.ToArray(),
                downControls = Player.DownControls.Controls.ToArray(),
                leftControls = Player.LeftControls.Controls.ToArray(),
                rightControls = Player.RightControls.Controls.ToArray(),
            });
        }

        public static void Pause()
        {
            if (Paused || !CanPause || !InGame)
                return;

            Paused = true;
            Audio.GetBus("Sound effects").setPaused(true);
            Input.IgnorePressedUntilReleased();
            UI.Open(new PauseMenu());
        }

        public static void Unpause()
        {
            Paused = false;
            Audio.GetBus("Sound effects").setPaused(false);
            Input.IgnorePressedUntilReleased();
        }

        protected override void EndRun()
        {
            Audio.Finish();
            renderer.Dispose();

            base.EndRun();
        }

        //Stops the world for a moment, the time of an impact
        public static void Freeze(float time)
            => freezeTimeLeft = time;
    }
}
