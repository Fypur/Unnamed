using Fiourp;
using FMOD.Studio;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.IO;
using Unnamed.Bloom;

namespace Unnamed
{
    public class Platformer : Game
    {
        public static Platformer Instance;
        public static GraphicsDeviceManager GraphicsManager;
        public static RenderTarget2D RenderTarget => Engine.RenderTarget;
        public static RenderTarget2D SecondRenderTarget;
        public static RenderTarget2D BgRenderTarget;
        public static RenderTarget2D FinalRenderTarget;

        public static bool Paused;
        private static readonly ControlList pauseControls = new ControlList(Keys.Escape, Buttons.Start);
        private static Input.State inputBeforePause;
        private static bool justUnpaused;

        public static Player Player;
        public static bool InGame => GameState.CurrentLevel != null;

        public static GameCamera GameCam;

        public static EventInstance Music;
        public static EventInstance WindAmbience;
        public static ParallaxBackground BackgroundTile;
        public static BloomFilter BloomFilter;
        public static float TimeScale = 1;
        public static bool CanPause = true;
        public static bool InputLocked = false;
        public static float Brightness = 1;
        public static Input.State? HeldInput;
        private static Timer freezeTimer;
        private static bool freezePaused;
        private static Input.State freezeState;

        public static Vector2 GameDefaultSize = new Vector2(320, 180);

#if DEBUG
        private FileSystemWatcher watcher;
        private volatile bool ldtkFileChanged;
        private bool waitRefresh;
#endif

        public const int MaxWorlds = 3;
        public static string InitLevel = "Lvl0";
        public static string LevelArgument;
        public static int InitWorld = 0;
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

            GameCam = new GameCamera(Vector2.Zero, RenderTarget.Width, RenderTarget.Height);

            BgRenderTarget = new RenderTarget2D(RenderTarget.GraphicsDevice, RenderTarget.Width, RenderTarget.Height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            SecondRenderTarget = new RenderTarget2D(RenderTarget.GraphicsDevice, 1280, 720, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            FinalRenderTarget = new RenderTarget2D(RenderTarget.GraphicsDevice, 1280, 720, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

            BloomFilter = new BloomFilter();
            BloomFilter.Load(Engine.Graphics.GraphicsDevice, Content, RenderTarget.Width, RenderTarget.Height);
            BloomFilter.BloomPreset = BloomFilter.BloomPresets.SuperWide;

#if DEBUG
            InitLevel = LevelArgument ?? "Lvl70";
            InitWorld = (int)LevelManager.FindWorld(InitLevel);
            WorldsUnlocked = 3;
            StartGame();

            string sourceContentDir = FindSourceContentDirectory();
            if (sourceContentDir != null)
            {
                watcher = new FileSystemWatcher(sourceContentDir);
                watcher.NotifyFilter = NotifyFilters.LastWrite;
                watcher.Filter = "*.ldtk";
                watcher.Changed += new FileSystemEventHandler((ev, eve) => ldtkFileChanged = true); //Runs on another thread
                watcher.EnableRaisingEvents = true;
            }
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
#if DEBUG
            /*if ((GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Input.GetKeyDown(Keys.Escape)))
                Exit();*/
#endif

            Engine.Deltatime = (float)gameTime.ElapsedGameTime.TotalSeconds * TimeScale;

            if (pauseControls.IsAnyDown())
                Pause();

            if (Input.GetKeyDown(Keys.F11))
            {
                Options.SetFullScreen(!Options.IsFullScreen);
                SaveOptions();
            }

#if DEBUG
            if (Input.GetKeyDown(Keys.F3))
                Debug.DebugMode = !Debug.DebugMode;
#endif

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

            if (!Paused && InGame)
            {
#if DEBUG
                GhostRecorder.Update();
#endif
                freezeTimer?.Update();

                if (!freezePaused)
                    Engine.CurrentMap.Update();

                Platformer.GameCam.Update();

                if (!freezePaused)
                    Engine.CurrentMap.LateUpdate();
            }

            Input.CurrentState = currentState;
            Input.OldState = oldState;

            UI.Update((float)gameTime.ElapsedGameTime.TotalSeconds, Paused || freezePaused);
            GameState.ProcessPendingLoads();

            if (!Paused && InGame)
                Platformer.GameCam.LateUpdate();

#if DEBUG
            if (Paused || !InGame)
                Input.CurrentState = new Input.State();

            //Debug.LogUpdate(Input.MousePosNoRenderTarget);

            /*if(Engine.Deltatime != 0)
                Debug.LogUpdate(1 / Engine.Deltatime);*/
            if (Input.GetKeyDown(Keys.B))
                Debug.Clear();

            if (Input.GetKeyDown(Keys.V))
                Player.ExactPos = Input.MousePos;

            //player.ExactPos = fixedpos;

            if (Input.GetKeyDown(Keys.R))
                GameState.ReloadLevel();

            if (Input.GetKeyDown(Keys.D2) || ldtkFileChanged)
            {
                ldtkFileChanged = false;
                RefreshLDtk();
            }


            if (Input.GetKey(Keys.P))
            {
                int camWidth = Platformer.GameCam.Width - 16;
                int camHeight = Platformer.GameCam.Height - 9;
                Platformer.GameCam.Pos += new Vector2(Platformer.GameCam.Width - camWidth, Platformer.GameCam.Height - camHeight) / 2;
                Platformer.GameCam.Size = new Vector2(camWidth, camHeight);
            }
            if (Input.GetKey(Keys.O))
            {
                int camWidth = Platformer.GameCam.Width + 16;
                int camHeight = Platformer.GameCam.Height + 9;
                Platformer.GameCam.Pos += new Vector2(Platformer.GameCam.Width - camWidth, Platformer.GameCam.Height - camHeight) / 2;
                Platformer.GameCam.Size = new Vector2(camWidth, camHeight);
            }


            /*if (Input.GetKey(Keys.W))
            {
                ParticleType PT = new ParticleType()
                {
                    Color = Color.LightSkyBlue,
                    Size = 2,
                    SizeRange = 0,
                    LifeMin = 0.5f,
                    LifeMax = 4f,
                    SpeedMin = 65,
                    SpeedMax = 70,
                    Direction = 0,
                    DirectionRange = 10,
                    Acceleration = Vector2.UnitY * 100,
                    Friction = 0.1f,
                    FadeMode = ParticleType.FadeModes.EndLinear,
                    SizeChange = ParticleType.FadeModes.EndSmooth,
                };

                Engine.CurrentMap.BackgroundSystem.Emit(PT, Input.MousePos, 3);
                IsMouseVisible = false;
                Debug.LogUpdate(Engine.CurrentMap.BackgroundSystem.Particles.Count);
            }
            else
                IsMouseVisible = true;*/

            if (Input.GetKey(Keys.LeftAlt))
            {
                List<LevelTransition> transitions = Engine.CurrentMap.Data.GetEntities<LevelTransition>(); ;

                void CheckTransitionsKey(Keys key, Direction dir)
                {
                    if (Input.GetKeyDown(key))
                        foreach (LevelTransition transition in transitions)
                            if (transition.Direction == dir)
                            { LevelTransition.InstaTransition(transition.ToLevel); break; }
                }

                CheckTransitionsKey(Keys.Up, Direction.Up);
                CheckTransitionsKey(Keys.Left, Direction.Left);
                CheckTransitionsKey(Keys.Right, Direction.Right);
                CheckTransitionsKey(Keys.Down, Direction.Down);
            }

            /*if (Input.GetKeyDown(Keys.P))
            {
                int lvlNumber = int.Parse(System.Text.RegularExpressions.Regex.Match(Levels.LastLDtkLevel.Identifier, @"\d+$").Value); //Funny regex to get number at end of string
                LevelManagerCurrentLevel.Unload();
                Level lvl = new Level(Levels.GetLevelData(lvlNumber + 1));
                lvl.LoadNoAutoTile();

                Vector2 size = lvl.Size;
                if (size.Y == 184)
                    size.Y = 180;
                Platformer.GameCam.SetBoundaries(lvl.Pos, size);

                player.Pos = ((RespawnTrigger)Engine.CurrentMap.Data.EntitiesByType[typeof(RespawnTrigger)][0]).RespawnPoint;
            }*/
#endif

            if (justUnpaused)
                Input.OldState = inputBeforePause; //To notice what was released during the pause
            else if (IsActive)
                Input.UpdateOldState();
            else
                Input.OldState = new Input.State();

            justUnpaused = false;


            Audio.Update();

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            if (InGame)
                DrawGame();

            GraphicsDevice.SetRenderTarget(null);
            GraphicsDevice.Clear(Color.Black);

            if (InGame)
                DrawGameOnScreen();

            UI.Render();


            Drawing.Begin(SpriteSortMode.BackToFront, BlendState.NonPremultiplied);

            Drawing.DebugString();

            Drawing.End();

            //Drawing.DrawCircle(Vector2.Zero, 10, 0.01f, Color.White);

            base.Draw(gameTime);
        }

        private void DrawGame()
        {
            Particles.WaterFall.Color = new Color(Color.LightSkyBlue * (40f / 255), 255);
            GraphicsDevice.SetRenderTarget(Engine.PrimitivesRenderTarget);
            GraphicsDevice.Clear(Color.Transparent);
            GraphicsDevice.SetRenderTarget(Engine.LightsRenderTarget);
            GraphicsDevice.Clear(Color.Transparent);
            GraphicsDevice.SetRenderTarget(RenderTarget);
            GraphicsDevice.Clear(Color.Transparent);
            GraphicsDevice.Clear(new Color(0, 0, 0, 0));
            //GraphicsDevice.Clear(new Color(255, 255, 255, 0));
            GraphicsDevice.SetRenderTarget(SecondRenderTarget);
            GraphicsDevice.Clear(Color.Transparent);
            GraphicsDevice.SetRenderTarget(FinalRenderTarget);
            GraphicsDevice.Clear(Color.Transparent);
            GraphicsDevice.SetRenderTarget(BgRenderTarget);
            GraphicsDevice.Clear(Color.Transparent);


            /*var non = new BlendState
            {
                ColorSourceBlend = Blend.One,
                ColorDestinationBlend = Blend.Zero,
                AlphaSourceBlend = Blend.SourceAlpha,
                AlphaDestinationBlend = Blend.Zero,
                BlendFactor = Color.White,
                AlphaBlendFunction = BlendFunction.Add,
                ColorBlendFunction = BlendFunction.Add
            };*/

            GraphicsDevice.SetRenderTarget(BgRenderTarget);
            Drawing.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, null, null, null, null);

            BackgroundTile?.Render();
            //Drawing.Draw(new Rectangle(0, 0, 480, 270), Color.Gray);

            Drawing.End();


            GraphicsDevice.SetRenderTarget(RenderTarget);
            Drawing.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, null, null, null, GameCam.ViewMatrix);


            Drawing.BeginPrimitives(Engine.PrimitivesRenderTarget);

            Engine.CurrentMap.Render();

            Drawing.EndPrimitives();

            Drawing.End();

            Drawing.BeginPrimitives(Engine.LightsRenderTarget, null, BlendState.Opaque, false, null);
            Lighting.FlushLights(GameState.CurrentGrid.GridCollider);
            Drawing.EndPrimitives();



            Drawing.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, null, null, null, GameCam.ViewMatrix);

            Drawing.DebugPoint(1, 1);

            Drawing.DebugEvents();

            Drawing.End();


            GraphicsDevice.SetRenderTarget(FinalRenderTarget);
            Drawing.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, null, null, null, null);

            Drawing.Draw(BgRenderTarget, Vector2.Zero, null, Color.White, 0, Vector2.Zero, Vector2.One * FinalRenderTarget.Width / BackgroundTile.Width, SpriteEffects.None, 0);
            Drawing.Draw(RenderTarget, Vector2.Zero, new Rectangle(0, 0, Platformer.GameCam.Width, Platformer.GameCam.Height), Color.White, 0, Vector2.Zero, new Vector2(FinalRenderTarget.Width, FinalRenderTarget.Height) / Platformer.GameCam.Size, SpriteEffects.None, 0);
            Drawing.Draw(Engine.PrimitivesRenderTarget, Vector2.Zero, new Rectangle(0, 0, Platformer.GameCam.Width, Platformer.GameCam.Height), Color.White, 0, Vector2.Zero, new Vector2(FinalRenderTarget.Width, FinalRenderTarget.Height) / Platformer.GameCam.Size, SpriteEffects.None, 0);

            Drawing.End();


            Drawing.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp, null, null, null, GameCam.ViewMatrix * Matrix.CreateScale((float)FinalRenderTarget.Width / Platformer.GameCam.Width));
            Lighting.DrawAllLights();
            Drawing.End();


            //VIGNETTE
            GraphicsDevice.SetRenderTarget(SecondRenderTarget);
            GraphicsDevice.Clear(Color.Transparent);

            DataManager.PixelShaders["Vignette"].Parameters["extent"].SetValue(0.4f);
            DataManager.PixelShaders["Vignette"].Parameters["strength"].SetValue(25f);

            //Drawing.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, DataManager.PixelShaders["Vignette"], null);
            Drawing.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, null);

            Drawing.Draw(FinalRenderTarget, Vector2.Zero, Color.White);

            Drawing.End();



            //BLOOM
            //BloomFilter.BloomThreshold = 0.8f;
            BloomFilter.BloomThreshold = 0.4f;
            BloomFilter.BloomStreakLength = 0.4f;
            //BloomFilter.BloomStreakLength = 0.4f;
            BloomFilter.BloomStrengthMultiplier = 0.55f;
            //BloomFilter.BloomStrengthMultiplier = 0.4f;

            GraphicsDevice.SetRenderTarget(FinalRenderTarget);
            GraphicsDevice.Clear(Color.Transparent);

            Drawing.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp, null, null, null, null);

            Texture2D bloomTexture = BloomFilter.Draw(SecondRenderTarget, SecondRenderTarget.Width, SecondRenderTarget.Height);
            GraphicsDevice.SetRenderTarget(FinalRenderTarget); //For some damn reason man don't change back the render target
            Drawing.Draw(bloomTexture, Vector2.Zero);
            Drawing.Draw(SecondRenderTarget, Vector2.Zero, Color.White);



            Drawing.End();
        }

        private void DrawGameOnScreen()
        {
            Drawing.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, null, null, null, null);

            Drawing.Draw(FinalRenderTarget, Screen.Bounds, Color.Lerp(Color.Black, Color.White, Brightness));
            //Drawing.Draw(BgRenderTarget, Vector2.Zero, new Rectangle(0, 0, Platformer.GameCam.Width, Platformer.GameCam.Height), Color.White, 0, Vector2.Zero, Engine.ScreenSize / Platformer.GameCam.Size, SpriteEffects.None, 0);
            //Drawing.Draw(RenderTarget, Vector2.Zero, null, Color.White, 0, Vector2.Zero, Engine.ScreenSize / Platformer.GameCam.Size, SpriteEffects.None, 0);
            //Drawing.Draw(RenderTarget, Vector2.Zero, new Rectangle(0, 0, Platformer.GameCam.Width, Platformer.GameCam.Height), Color.White, 0, Vector2.Zero, Engine.ScreenSize / Platformer.GameCam.Size, SpriteEffects.None, 0);
            //Drawing.Draw(Engine.LightsRenderTarget, new Rectangle(new Point(0, 0), new Point(3000, 3000)), Color.White);

            Drawing.End();
        }

        public static void StartGame()
        {
            var map = new Map();
            Engine.CurrentMap = map;
            Platformer.GameCam.Size = GameDefaultSize;

            GameState.StartWorld((GameWorld)InitWorld, InitLevel);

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
                if (int.TryParse(InitLevel.Substring(InitLevel.Length - 2), out int last) && (last == 69 || last == 70 || last == 72))
                {
                    if (last != 72)
                        Music = Audio.PlayEvent("Soundtrack/Prefight");
                }
                else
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
            /*Platformer.GameCam.SetBoundaries(Rectangle.Empty);
            Platformer.GameCam.Pos = Vector2.Zero;*/
            Platformer.Player = null;

            GameState.Reset();

            Platformer.CanPause = true;
            freezePaused = false;
            freezeTimer = null;
            justUnpaused = false;

            Audio.StopEvent(Music);
            Audio.StopEvent(WindAmbience);
        }

        public static void LoadWorldSave(SaveData save)
        {
            InitLevel = save.CurrentLevel;
            InitWorld = save.CurrentWorld.Value;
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
            inputBeforePause = Input.OldState;
            Audio.GetBus("Sound effects").setPaused(true);
            Input.IgnorePressedUntilReleased();
            UI.Open(new PauseMenu());
        }

        public static void Unpause()
        {
            Paused = false;
            justUnpaused = true;
            Audio.GetBus("Sound effects").setPaused(false);
            Input.IgnorePressedUntilReleased();
        }

        protected override void EndRun()
        {
            Audio.Finish();
            BloomFilter.Dispose();

            base.EndRun();
        }

        public static void Freeze(float time)
        {
            freezePaused = true;
            freezeTimer = new Timer(time, null, () =>
            {
                freezePaused = false;
                Input.OldState = freezeState;
            }, false);
            freezeState = Input.CurrentState;
        }

#if DEBUG
        public static string FindSourceContentDirectory()
        {
            for (DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
                if (File.Exists(Path.Combine(dir.FullName, "Unnamed.csproj")))
                    return Path.Combine(dir.FullName, "Content");

            return null;
        }

        private void RefreshLDtk()
        {
            string sourceContentDir = FindSourceContentDirectory();
            if (Platformer.Player == null || sourceContentDir == null)
                return;

            if (waitRefresh)
                return;

            waitRefresh = true;

            Tile t = (Tile)Engine.CurrentMap.Instantiate(new Tile(Vector2.Zero, 0, 0, Sprite.None));
            t.AddComponent(new Timer(2, null, () =>
            {
                waitRefresh = false;

                File.Copy(Path.Combine(sourceContentDir, "World.ldtk"), "Content/World.ldtk", true);
                LevelManager.LoadFile("Content/World.ldtk");

                GameState.ReloadWorld(() => Platformer.Player?.InstaDeath());
                t.SelfDestroy();
            }));
        }
#endif
    }
}
