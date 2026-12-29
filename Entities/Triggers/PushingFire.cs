using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class PushingFire : Entity
    {
        private const float killDistance = 10; //Behind the front, so that the player is off screen when dying
        private const float sparksDistance = 8; //Behind the front
        private const float sparksPerSecond = 180;
        private const float acceleration = 105;
        private const float flamesPerSecond = 300;

        private readonly Vector2 size;
        private readonly Vector2 direction;
        private readonly Vector2 localFront;
        private readonly bool startActive;

        private readonly ParticleType sparks = Particles.Fire.Copy();
        private readonly ParticleType flames;
        private float sparksToEmit;
        private float flamesToEmit;

        private bool burning;
        private bool moving;

        public float Speed { get; private set; }

        private float Front => Vector2.Dot(Pos + localFront, direction);

        public PushingFire(Vector2 position, Vector2 size, Direction direction, float speed, bool startActive) : base(position)
        {
            this.size = size;
            this.direction = ToVector(direction);
            this.startActive = startActive;
            localFront = (size + this.direction * size) / 2;

            sparks.LifeMin = 1;
            sparks.Direction = this.direction.ToAngleDegrees();
            sparks.Acceleration = this.direction * acceleration;

            flames = sparks.Copy();
            flames.Size = 20;
            flames.LifeMax = 1.5f;
            ChangeSpeed(speed);

            HurtBox hurtBox = new HurtBox(new AABBCollider(-this.direction * killDistance, (int)size.X, (int)size.Y), instaDeath: true);
            hurtBox.DeathConditions = (player) => !GameState.ChangingLevel; //The player can't move during transitions
            AddComponent(hurtBox);

            Active = false;
            Visible = false;
        }

        public override void Awake()
        {
            base.Awake();

            if (startActive)
                Activate();
        }

        public void Activate()
        {
            Active = true;
            Visible = true;

            if (Engine.CurrentMap.Data.GetEntity<PushingFireSound>() == null)
                Engine.CurrentMap.Instantiate(new PushingFireSound());
        }

        public void ChangeSpeed(float speed)
        {
            Speed = speed;
            sparks.SpeedMin = flames.SpeedMin = speed;
            sparks.SpeedMax = flames.SpeedMax = speed * 2;
        }

        public override void Update()
        {
            if (GameState.ChangingLevel)
            {
                //The new room's fire is placed over the room we're leaving, so it can't burn yet
                if (!burning)
                    return;

                FollowScreen();
            }
            else
            {
                burning = true;

                if (!moving && Platformer.Player.Velocity != Vector2.Zero)
                    StartMoving();

                if (moving)
                {
                    Pos += direction * Speed * Engine.Deltatime;
                    FollowScreen();
                }
            }

            base.Update();
            EmitParticles();
        }

        private void StartMoving()
        {
            moving = true;
            AddComponent(new CameraPusher(localFront, direction));
        }

        //The fire never falls behind the screen
        private void FollowScreen()
        {
            float behind = Platformer.GameCam.GetBackEdge(direction) - Front;
            if (behind > 0)
                Pos += direction * behind;
        }

        private void EmitParticles()
        {
            //Not clipped to the room, as the screen shows two during transitions
            Rectangle area = new Rectangle(Pos.ToPoint(), size.ToPoint());
            Rectangle view = Engine.Cam.ViewBounds;
            Rectangle emitArea = direction.X != 0
                ? new Rectangle(area.X, view.Y, area.Width, view.Height)
                : new Rectangle(view.X, area.Y, view.Width, area.Height);

            Vector2 halfSize = emitArea.Size.ToVector2() / 2;
            Vector2 sparksCenter = emitArea.Location.ToVector2() + halfSize + direction * halfSize - direction * sparksDistance;
            Vector2 sparksHalfLine = new Vector2(direction.Y, direction.X) * halfSize;

            ParticleSystem particles = Engine.CurrentMap.MiddlegroundSystem;
            particles.Emit(sparks, sparksCenter - sparksHalfLine, sparksCenter + sparksHalfLine, AmountToEmit(ref sparksToEmit, sparksPerSecond), sparks.Direction);
            particles.Emit(flames, emitArea, AmountToEmit(ref flamesToEmit, flamesPerSecond));
        }

        //Keeps the fraction for the next frames, so that the amount doesn't depend on the framerate
        private static int AmountToEmit(ref float toEmit, float perSecond)
        {
            toEmit += perSecond * Engine.Deltatime;
            int amount = (int)toEmit;
            toEmit -= amount;
            return amount;
        }

        private static Vector2 ToVector(Direction direction) => direction switch
        {
            Direction.Up => -Vector2.UnitY,
            Direction.Down => Vector2.UnitY,
            Direction.Left => -Vector2.UnitX,
            Direction.Right => Vector2.UnitX,
            _ => throw new Exception("A PushingFire needs a direction")
        };
    }
}
