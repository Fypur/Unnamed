using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections;

namespace Unnamed
{
    public partial class ChaseBoss : Actor
    {
        #region constants

        private const int width = 24;
        private const int height = 16;

        private const float landSoundAdvance = 0.3f;
        private const float shootWindup = 0.2f;
        private const float timeBetweenBullets = 0.1f;

        private const float backArmDirection = -3 * MathHelper.PiOver4;
        private const float frontArmDirection = -MathHelper.PiOver4;

        private static readonly Vector2 halfSize = new Vector2(width, height) / 2;

        #endregion

        private readonly SequencesID sequenceID;
        private readonly Vector2[] path;
        private readonly Entity[] targets;

        private int pathIndex = 1;
        private Player player;
        private BossCannon backCannon;
        private BossCannon cannon;

        public ChaseBoss(SequencesID sequenceID, Vector2[] path, Entity[] targets) : base(FeetToPos(path[0]), new AABBCollider(Vector2.Zero, width, height), new Sprite(Color.White))
        {
            this.sequenceID = sequenceID;
            this.path = path;
            this.targets = targets;

            Sprite.Add(AnimData.All["Boss"]);
            Sprite.Origin = halfSize;
            Sprite.Offset = halfSize;

            AddComponent(new HurtBox(new AABBCollider(Vector2.Zero, width, height)));
            AddComponent(backCannon = new BossCannon(backArmDirection));
            AddComponent(cannon = new BossCannon(frontArmDirection));
        }

        public override void Awake()
        {
            base.Awake();

            player = Platformer.Player;
            FacePlayer();

            AddComponent(new Coroutine(PlaySequence()));
        }

        public override void Update()
        {
            FacePlayer();
            base.Update();
        }

        private void FacePlayer()
        {
            Sprite.SpriteEffect = player.MiddlePos.X < MiddlePos.X ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            backCannon.Aim(player.MiddlePos);
            cannon.Aim(player.MiddlePos);
        }

        private IEnumerator PlaySequence()
        {
            yield return GetSequence(sequenceID);

            if (pathIndex < path.Length)
                Debug.Log($"ChaseBoss {sequenceID}: the path has more jumps than the sequence");
        }

        #region Movement

        private IEnumerator Jump(float time)
        {
            if (pathIndex + 1 >= path.Length)
            {
                Debug.Log($"ChaseBoss {sequenceID}: the sequence has more jumps than the path");
                yield break;
            }

            Vector2 from = Pos;
            Vector2 peak = FeetToPos(path[pathIndex++]);
            Vector2 to = FeetToPos(path[pathIndex++]);
            float spin = Rand.NextDouble() < 0.5f ? MathHelper.TwoPi : -MathHelper.TwoPi;

            if (time > landSoundAdvance)
                AddComponent(new Timer(time - landSoundAdvance, null, () => AddComponent(new Sound3D("SFX/Boss/JumpLandSlam", autoRemove: true))));
            else
                AddComponent(new Sound3D("SFX/Boss/JumpLandSlamFast", autoRemove: true));

            for (float timer = 0; timer < time; timer += Engine.Deltatime)
            {
                MoveTo(GetArcPos(from, peak, to, timer / time));
                Sprite.Rotation = spin * timer / time;
                yield return null;
            }

            MoveTo(to);
            Sprite.Rotation = 0;

            Platformer.GameCam.LightShake();

            Rectangle feet = new Rectangle((int)Pos.X, (int)Pos.Y + height - 3, width, 3);
            Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Dust, 6, feet, null, 0, Particles.Dust.Color);
            Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Dust, 6, feet, null, 180, Particles.Dust.Color);
        }

        private static Vector2 GetArcPos(Vector2 from, Vector2 peak, Vector2 to, float amount)
        {
            float peakTime;
            if (Math.Min(from.X, to.X) < peak.X && peak.X < Math.Max(from.X, to.X))
                peakTime = (peak.X - from.X) / (to.X - from.X);
            else
            {
                //A peak that isn't between both ends can't be passed through at constant speed, so only its height is used
                float riseTime = (float)Math.Sqrt(Math.Abs(from.Y - peak.Y));
                float fallTime = (float)Math.Sqrt(Math.Abs(to.Y - peak.Y));
                peakTime = riseTime + fallTime == 0 ? 0.5f : riseTime / (riseTime + fallTime);
            }

            bool rising = amount < peakTime;
            float awayFromPeak = rising ? (peakTime - amount) / peakTime : (amount - peakTime) / (1 - peakTime);

            float x = MathHelper.Lerp(from.X, to.X, amount);
            float y = MathHelper.Lerp(peak.Y, rising ? from.Y : to.Y, awayFromPeak * awayFromPeak);

            return new Vector2(x, y);
        }

        void MoveTo(Vector2 position)
        {
            MoveX((float)Math.Floor(position.X) - Pos.X, OnCollision);
            MoveY((float)Math.Floor(position.Y) - Pos.Y, OnCollision);
        }

        void OnCollision(Kinematic collided)
        {
            if (collided is FallingPlatform falling)
                falling.Fall();
        }

        private static Vector2 FeetToPos(Vector2 feet)
            => feet - new Vector2(width / 2, height);

        #endregion

        #region Attacks

        private IEnumerator Shoot(float fromAngleDeg, float toAngleDeg, int bullets)
        {
            cannon.Color = Color.Yellow;
            yield return Wait(shootWindup);

            for (int i = 0; i < bullets; i++)
            {
                float angle = MathHelper.Lerp(fromAngleDeg, toAngleDeg, i / Math.Max(bullets - 1f, 1));
                Entity bullet = Engine.CurrentMap.Instantiate(new MachineGunBullet(cannon.MuzzlePos, angle));
                GameState.CurrentLevel.DestroyOnUnload(bullet);

                Platformer.GameCam.Shake(0.3f, 0.7f);
                yield return Wait(timeBetweenBullets);
            }

            cannon.Color = Color.White;
        }

        #endregion

        private static IEnumerator Wait(float time)
            => Coroutine.WaitSeconds(time);
    }
}
