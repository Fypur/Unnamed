using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Unnamed
{
    public class Ghost : Entity
    {
        private static readonly ParticleType jetpackParticle = CreateJetpackParticle();
        private static readonly ParticleType dustParticle = CreateDustParticle();

        public readonly Vector2 StartPos;
        public readonly string ReplayPath;

        private readonly Sprite sprite;
        private GhostFrame[] frames;
        private float frameTime;

        private Rectangle Bounds => new Rectangle(Pos.ToPoint(), new Point(Player.PlayerWidth, Player.PlayerHeight));

        public Ghost(Vector2 startPos, string replayPath) : base(startPos)
        {
            StartPos = startPos;
            ReplayPath = replayPath;
            Layer = 1;

            sprite = (Sprite)AddComponent(new Sprite(Color.Green));
            sprite.Origin = Player.SpriteOrigin;
            sprite.Offset = Player.SpriteOffset;

            LoadReplay();
        }

        public void LoadReplay()
        {
            frames = GhostReplay.Load(ReplayPath);
            frameTime = 0;
            Active = Visible = frames.Length > 0;

            if (Active)
                ShowFrame(0);
        }

        public override void Awake()
        {
            base.Awake();

            if (Active)
                EmitDust();
        }

        public override void Update()
        {
            base.Update();

            frameTime += Engine.Deltatime * GhostReplay.FramesPerSecond;

            if (frameTime >= frames.Length)
                Restart();
            else
                Advance();
        }

        private void Restart()
        {
            EmitDust();
            frameTime = 0;
            ShowFrame(0);
            EmitDust();
        }

        private void Advance()
        {
            Vector2 previousMiddle = Pos + new Vector2(Player.PlayerWidth / 2, Player.PlayerHeight / 2);
            int index = (int)frameTime;
            ShowFrame(index);

            if (frames[index].Jetpacking)
                Engine.CurrentMap.BackgroundSystem.Emit(jetpackParticle, previousMiddle);
        }

        private void ShowFrame(int index)
        {
            GhostFrame frame = frames[index];

            Pos = StartPos + frame.Offset;
            sprite.Rotation = frame.Rotation;
            sprite.Texture = AnimData.All["Player"].Animations[frame.Animation].Frames[frame.AnimationFrame];
            sprite.SpriteEffect = frame.Flipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        }

        private void EmitDust()
            => Engine.CurrentMap.BackgroundSystem.Emit(dustParticle, Bounds, 15);

        private static ParticleType CreateJetpackParticle()
        {
            ParticleType particle = Particles.Jetpack.Copy();
            particle.Color = Color.Green;
            particle.CustomRender = Particles.Jetpack.CustomRender; //Not copied by Copy()
            return particle;
        }

        private static ParticleType CreateDustParticle()
        {
            ParticleType particle = Particles.NonFadingDust.Copy();
            particle.Color = Color.Green;
            return particle;
        }
    }
}
