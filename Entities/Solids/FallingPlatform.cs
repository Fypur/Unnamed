using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Unnamed
{
    public class FallingPlatform : Platform
    {
        private const float gravity = 9.81f * 60; //Tuned per frame at 60 fps
        private const float constGravityScale = 0.7f;
        private const float maxFallingSpeed = 160;
        private const float shakeTime = 0.5f;
        private const float respawnTime = 3f;
        private const float respawnWipeTime = 1f;
        private static readonly ParticleType Dust = Particles.NonFadingDust.Copy();

        private float gravityScale = 0;
        public bool Respawning;
        private Wipe wipe;
        public bool HasFallen;
        public bool HasFallenOnGround;
        private bool previousOnGround;
        private Vector2 initPos;

        private CallbackTrigger trig;

        public FallingPlatform(Vector2 position, int width, int height, bool respawning)
            : base(position, width, height)
        {
            trig = new CallbackTrigger(position - Vector2.UnitY, width, 1, null);
            trig.OnTriggerEnterAction = (entity) => { Fall(); trig.Active = false; };

            Dust.Acceleration = -Vector2.UnitY * 100;
            initPos = Pos;
            Respawning = respawning;
        }

        public override void Awake()
        {
            base.Awake();

            Engine.CurrentMap.Instantiate(trig);
        }

        public void Fall()
        {
            if (HasFallen)
                return;

            HasFallen = true;
            trig.Active = false;
            AddComponent(new SpriteShaker(shakeTime, 1.2f, Sprite));
            AddComponent(new Timer(shakeTime, null, () =>
            {
                gravityScale = constGravityScale;

                if (Respawning)
                    AddComponent(new Timer(respawnTime, null, StartRespawn));
            }));
        }

        private void StartRespawn()
        {
            Rectangle area = new Rectangle((initPos - Vector2.One).ToPoint(), (AABBCollider.Size + Vector2.One * 2).ToPoint());
            wipe = (Wipe)Engine.CurrentMap.Instantiate(new Wipe(area, respawnWipeTime, Color.White, CanRespawn, Respawn));
        }

        private bool CanRespawn()
        {
            Player player = Platformer.Player;
            if (CollideAt(player, initPos))
                return false;

            //Spikes and fire come back with the platform
            foreach (Entity child in Children)
            {
                if (child.GetComponent<HurtBox>() is HurtBox hurtBox)
                {
                    Rectangle respawnedBounds = hurtBox.Collider.Bounds;
                    respawnedBounds.Offset(initPos - Pos);
                    if (respawnedBounds.Intersects(player.AABBCollider.Bounds))
                        return false;
                }
            }

            return true;
        }

        private void Respawn()
        {
            //A teleport: Move would push or collide on the way
            foreach (Entity child in Children)
                child.Pos += initPos - Pos;

            ExactPos = initPos;
            Velocity = Vector2.Zero;
            gravityScale = 0;
            previousOnGround = false;
            HasFallenOnGround = false;
            HasFallen = false;

            trig.OnTriggerExit(Platformer.Player); //The trigger didn't see the player leave while inactive
            trig.Active = true;
        }

        public override void Update()
        {
            if (!CollideAt(new List<Kinematic>(ParentMap.NonActorKinematics), Pos + new Vector2(0, 1)))
                Velocity.Y += gravity * gravityScale * Engine.Deltatime;

            Action onCollision;
            if (!HasFallenOnGround)
            {
                onCollision = () =>
                {
                    Engine.CurrentMap.MiddlegroundSystem.Emit(Dust, 100, new Rectangle((int)Pos.X, (int)(Pos.Y + AABBCollider.Size.Y), AABBCollider.Width, 2), null, 0, Color.White);
                    Engine.CurrentMap.MiddlegroundSystem.Emit(Dust, 100, new Rectangle((int)Pos.X, (int)(Pos.Y + AABBCollider.Size.Y), AABBCollider.Width, 2), null, 180, Color.White);
                    HasFallenOnGround = true;

                    AddComponent(new Sound3D("SFX/FallingBlock/Impact", autoRemove: true));
                };
            }
            else
            {
                onCollision = null;
                if (!previousOnGround && CollideAt(new List<Kinematic>(ParentMap.NonActorKinematics), Pos + new Vector2(0, 1)))
                    HasFallenOnGround = true;
            }

            Velocity.Y = Math.Min(Velocity.Y, maxFallingSpeed);
            MoveCollideSolids(Velocity * Engine.Deltatime, null, onCollision);

            if (HasFallenOnGround)
            {
                previousOnGround = CollideAt(new List<Kinematic>(ParentMap.NonActorKinematics), Pos + new Vector2(0, 1));
            }

            base.Update();
        }

        public override void OnDestroy()
        {
            base.OnDestroy();

            Engine.CurrentMap.Destroy(trig);
            if (wipe != null)
                Engine.CurrentMap.Destroy(wipe);
        }
    }
}