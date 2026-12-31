using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections;

namespace Unnamed
{
    public class JetpackPickUp : PlayerTrigger
    {
        private const int triggerSize = 8;
        private const float barTop = 0.2f; //The player only fills the middle of its texture
        private const float barBottom = 0.8f;
        private static readonly Vector2 sparkleOffset = new Vector2(3);
        private static readonly ParticleType sparkles = new ParticleType()
        {
            LifeMin = 0.5f,
            LifeMax = 4,
            SpeedMin = 1,
            SpeedMax = 50,
            DirectionRange = 360,
            SizeChange = ParticleType.FadeModes.EndSmooth,
        };

        private readonly Guid iid;
        private readonly TextSpawn tutorial;
        private readonly string jetpackTutorial;
        private readonly CircleLight light;
        private bool collecting;

        public JetpackPickUp(Vector2 position, Guid iid, TextSpawn tutorial)
            : base(position - sparkleOffset, triggerSize, triggerSize, new Sprite(Color.White) { Offset = sparkleOffset })
        {
            this.iid = iid;
            this.tutorial = tutorial;

            if (tutorial != null)
            {
                jetpackTutorial = tutorial.Text;
                tutorial.Text = "Press {Jetpack} to pick up object";
            }

            light = (CircleLight)AddComponent(new CircleLight(sparkleOffset, 4, new Color(Color.White, 100), new Color(Color.White, 0)));
        }

        public override void Update()
        {
            base.Update();

            Player player = Platformer.Player;
            if (!collecting && Contains(player) && player.Safe && player.CanMove && Player.JetpackControls.IsDown())
                StartCollecting(player);
        }

        private void StartCollecting(Player player)
        {
            collecting = true;
            player.CanMove = false;
            player.CanAnimateSprite = true;
            player.PlayOverState("pickUp");
            AddComponent(new Coroutine(Collect(player)));
        }

        private IEnumerator Collect(Player player)
        {
            yield return new Coroutine.WaitForSeconds(1);

            Engine.CurrentMap.MiddlegroundSystem.Emit(sparkles, Pos + sparkleOffset, 25);
            RemoveComponent(light);
            Sprite.Visible = false;
            player.CanJetpack = true;
            GameState.PersistentEntityIids.Add(iid);

            player.Sprite.PixelShader = DataManager.PixelShaders["WhiteBar"];
            AddComponent(new Timer(0.5f,
                (timer) => player.Sprite.PixelShader?.Parameters["barLocation"].SetValue(MathHelper.Lerp(barTop, barBottom, Ease.CubeInAndOut(timer.AmountCompleted()))),
                () => player.Sprite.PixelShader = null));
            yield return new Coroutine.WaitForSeconds(1);

            FadingText message = new FadingText("Jetpack has been acquired", UI.Theme.TextSize, 0.5f, 2.5f);
            UI.Add(message);
            yield return new Coroutine.PausedUntil(() => message.FadingOut);

            if (tutorial != null)
                tutorial.Text = jetpackTutorial;

            player.PlayOverState("pickUpReverse");
            ReleasePlayer(player);
            SelfDestroy();
        }

        private void ReleasePlayer(Player player)
        {
            collecting = false;
            player.Velocity = Vector2.Zero; //A jump in progress keeps changing it
            player.CanMove = true;
            player.CanAnimateSprite = false;
            player.Sprite.PixelShader = null;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();

            if (collecting)
                ReleasePlayer(Platformer.Player);
        }
    }
}
