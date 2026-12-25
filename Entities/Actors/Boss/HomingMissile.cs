using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class HomingMissile : Actor
    {
        private const float acceleration = 6f;
        private const float maxSpeed = 200f;

        private Player player;
        private Boss boss;
        private TrailRenderer trail;

        private bool canHitBoss;
        private BoxCollider boxColl;

        public HomingMissile(Vector2 position) : base(position, new BoxCollider(-new Vector2(5, 2.5f), 10, 5, 0, Vector2.Zero), new Sprite(DataManager.Objects["boss/missile"]))
        {
            boxColl = (BoxCollider)Collider;

            Sprite.Origin = new Vector2(boxColl.Width, boxColl.Height) / 2;

            AddComponent(new Timer(1, null, () => canHitBoss = true));
            AddComponent(new Timer(5, null, SelfDestroy));

            trail = (TrailRenderer)AddComponent(new TrailRenderer(Particles.FireTrail, Vector2.Zero, 0.01f, 5));
        }

        public override void Awake()
        {
            base.Awake();

            Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Dust, Pos, 4);

            player = Platformer.Player;
            boss = Engine.CurrentMap.Data.GetEntity<Boss>();

            AddComponent(new Sound3D("SFX/Boss/Missile"));
        }

        public override void Update()
        {
            Vector2 rotVec = player.MiddlePos - MiddlePos;
            if (rotVec != Vector2.Zero)
            {
                rotVec.Normalize();
                Rotation = VectorHelper.ToAngleRad(rotVec);
            }

            boxColl.Rotation = Rotation;
            Sprite.Rotation = Rotation;

            Velocity += rotVec * acceleration;

            float vLen = Velocity.Length();
            if (vLen > maxSpeed)
                Velocity = Velocity / vLen * maxSpeed;

            base.Update();


            MoveX(Velocity.X * Engine.Deltatime, (k) => SelfDestroy());
            MoveY(Velocity.Y * Engine.Deltatime, (k) => SelfDestroy());

            trail.LocalPosition = (boxColl.WorldVertices[3] + boxColl.WorldVertices[0]) / 2;
            trail.LocalPosition += (MiddlePos - trail.LocalPosition) / 3 - Pos;

            if (Collider.Collide(player.Collider))
            {
                player.Damage();
                SelfDestroy();
            }

            if (boss != null && canHitBoss && Collider.Collide(boss.Collider))
            {
                boss.Hit();
                SelfDestroy();
            }
        }

        public override void Render()
        {
            base.Render();
        }

        public override void OnDestroy()
        {
            //The collider can't be used anymore once it's removed from the entity
            Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Explosion, boxColl.Bounds, 100);

            base.OnDestroy();

            Platformer.GameCam.Shake(0.4f, 1);

            AddComponent(new Sound3D("SFX/Boss/MissileExplode", autoRemove: true));

            /*if (Vector2.DistanceSquared(MiddlePos, player.MiddlePos) < 25 * 25)
                player.Damage();*/
        }
    }
}
