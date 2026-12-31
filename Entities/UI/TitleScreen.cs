using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Unnamed
{
    public class TitleScreen : UIElement
    {
        private const float logoSlideTime = 0.7f;
        private static readonly Vector2 logoSlideFrom = new Vector2(900, 0);
        private static readonly Rectangle logoArea = new Rectangle(640, 316, 538, 275);
        private static readonly Rectangle screen = new Rectangle(Point.Zero, Screen.UISize.ToPoint());

        public override UILayer Layer => UILayer.Menus;

        private readonly ParticleSystem particles = new ParticleSystem();
        private readonly ParticleType fire;
        private readonly ParticleType wind;
        private float logoProgress;

        private TitleScreen()
        {
            fire = Particles.Fire.Copy();
            fire.Acceleration = -Vector2.UnitY * 100;
            fire.SpeedMin = 5;
            fire.SpeedMax = 200;
            fire.Size = 10;
            fire.SizeRange = 15;
            fire.Direction = -90;
            fire.DirectionRange = 90;
            fire.Color = new Color(fire.Color, 150);
            fire.Color2 = new Color(fire.Color2.Value, 150);

            wind = new ParticleType()
            {
                LifeMin = 1,
                LifeMax = 4,
                SpeedMin = 200,
                SpeedMax = 500,
                Size = 4,
                SizeRange = 3,
                SizeChange = ParticleType.FadeModes.EndSmooth,
                FadeMode = ParticleType.FadeModes.Linear,
                Acceleration = Vector2.UnitX * 200,
                Direction = 0,
                DirectionRange = 40,
                Color = new Color(Color.Gray, 100),
            };
        }

        public static void Open()
        {
            UI.Add(new TitleScreen());
            UI.Open(new MainMenu());
        }

        public static void StartNewGame(string level, GameWorld world)
        {
            Platformer.InitLevel = level;
            Platformer.InitWorld = (int)world;
            Platformer.Save.CanJetpack = false;
            StartGame();
        }

        public static void ContinueGame()
        {
            Platformer.LoadWorldSave(Platformer.Save);
            GameState.CollectedEntityIids = new HashSet<Guid>(Platformer.Save.CollectedEntities ?? Array.Empty<Guid>());
            StartGame();
        }

        private static void StartGame()
        {
            ScreenWipe.StartOverMenus(1.5f, Color.White, () =>
            {
                UI.CloseMenus();
                UI.Remove(UI.Get<TitleScreen>(UILayer.Menus));
                Platformer.StartGame();
            });
        }

        public override void Update()
        {
            bool logoVisible = UI.TopMenu is TitleMenu;
            logoProgress = MathHelper.Clamp(logoProgress + (logoVisible ? 1 : -1) * UI.Deltatime / logoSlideTime, 0, 1);

            particles.Emit(fire, new Rectangle(0, Screen.UIHeight, Screen.UIWidth, Screen.UIHeight), 2);
            particles.Emit(wind, screen, 2);
            particles.Update();
        }

        public override void Render()
        {
            UI.Draw(DataManager.Textures["bg/mainMenu"], screen, Color.White);

            foreach (Particle particle in particles.Particles)
                if (particle != null && particle.Visible)
                    UI.Draw(new Rectangle(particle.Pos.ToPoint(), new Point((int)Math.Ceiling(particle.Size))), particle.Color);

            Rectangle area = logoArea;
            area.Offset(logoSlideFrom * (1 - Ease.CubeInAndOut(logoProgress)));
            UI.Draw(DataManager.Textures["bg/Logo"], area, Color.White);
        }
    }
}
