using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Unnamed
{
    public partial class ChaseBoss : Actor
    {
        #region constants

        private const int width = 24;
        private const int height = 16;

        private const float landSoundAdvance = 0.3f;
        private const float shootWindup = 0.2f; //Also the time the gun takes to turn towards where it shoots
        private const float gunReturnTime = 0.3f; //The time it takes to turn back to the player
        private const float timeBetweenBullets = 7 / 60f;

        private const float screamRingSpeed = 180;

        private const float backArmDirection = -3 * MathHelper.PiOver4;
        private const float frontArmDirection = -MathHelper.PiOver4;

        private static readonly Vector2 halfSize = new Vector2(width, height) / 2;

        #endregion

        public int Landings { get; private set; }

        private readonly SequencesID sequenceID;
        private readonly Vector2[] path;
        private readonly Entity[] targets;

        private int pathIndex = 1;
        private Player player;
        private BossCannon backCannon;
        private BossCannon cannon;
        private float shotAngleDeg;
        private bool shooting;
        private float gunOnShot; //0 when the gun aims at the player, 1 when it aims where it shoots
        private List<float> screamRings = new();
        private PushingFire slowedFire;
        private float fireSpeed;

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
            AimPlayer();

            Coroutine coroutine = (Coroutine)AddComponent(new Coroutine(PlaySequence()));
            coroutine.Update(); //A sequence can move its start, which has to be done before the boss is first drawn
        }

        public override void Update()
        {
            float turnTime = shooting ? shootWindup : gunReturnTime;
            gunOnShot = MathHelper.Clamp(gunOnShot + (shooting ? 1 : -1) * Engine.Deltatime / turnTime, 0, 1);
            AimPlayer();
            base.Update();

            for (int i = 0; i < screamRings.Count; i++)
                screamRings[i] += screamRingSpeed * Engine.Deltatime;
        }

        public override void Render()
        {
            Sprite.SpriteEffect = player.MiddlePos.X < MiddlePos.X ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            base.Render();

            foreach (float radius in screamRings)
            {
                int thickness = (int)(12 - 0.02f * radius);
                if (thickness > 0)
                    Drawing.DrawCircleEdge(MiddlePos, radius, 0.05f, Color.White, thickness);
            }
        }

        public override void OnDestroy()
        {
            Platformer.HeldInput = null;
            RestoreFireSpeed(); //The next chase can replace the boss before the end of its sequence
            base.OnDestroy();
        }

        private void AimPlayer()
        {
            float playerAngle = (player.MiddlePos - MiddlePos).ToAngleRad();
            float shotAngle = MathHelper.ToRadians(shotAngleDeg);
            float angle = playerAngle + MathHelper.WrapAngle(shotAngle - playerAngle) * Ease.CubeInAndOut(gunOnShot);
            Vector2 aimTarget = MiddlePos + VectorHelper.AngleToVectorRad(angle);
            backCannon.Aim(aimTarget);
            cannon.Aim(aimTarget);
        }

        private IEnumerator PlaySequence()
        {
            yield return GetSequence(sequenceID);

            if (pathIndex < path.Length)
                Debug.Log($"ChaseBoss {sequenceID}: the path has more jumps than the sequence");
        }

        #region Movement

        private IEnumerator Jump(float time, bool spinning = true, Vector2 peakOffset = default, Vector2 landingOffset = default)
        {
            if (pathIndex + 1 >= path.Length)
            {
                Debug.Log($"ChaseBoss {sequenceID}: the sequence has more jumps than the path");
                yield break;
            }

            Vector2 from = Pos;
            Vector2 peak = FeetToPos(path[pathIndex++]) + peakOffset;
            Vector2 to = FeetToPos(path[pathIndex++]) + landingOffset;
            float spin = !spinning ? 0 : Rand.NextDouble() < 0.5f ? MathHelper.TwoPi : -MathHelper.TwoPi;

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
            Velocity = Vector2.Zero;
            Sprite.Rotation = 0;
            Landings++;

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
            Velocity = (position - Pos) / Engine.Deltatime; //JumpThrus only let through what has an upwards velocity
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

        //The gun turns from the player to where it shoots during the windup, follows the bullets, then turns back to the player
        private IEnumerator Shoot(float fromAngleDeg, float toAngleDeg, int bullets)
        {
            cannon.Color = Color.Yellow;
            shotAngleDeg = fromAngleDeg;
            shooting = true;
            yield return Wait(shootWindup);

            for (int i = 0; i < bullets; i++)
            {
                float angle = BulletAngle(i);
                Entity bullet = Engine.CurrentMap.Instantiate(new MachineGunBullet(cannon.MuzzlePos, angle));
                GameState.CurrentLevel.DestroyOnUnload(bullet);

                Platformer.GameCam.Shake(0.3f, 0.7f);

                float nextAngle = BulletAngle(Math.Min(i + 1, bullets - 1));
                for (float timer = 0; timer < timeBetweenBullets; timer += Engine.Deltatime)
                {
                    shotAngleDeg = MathHelper.Lerp(angle, nextAngle, timer / timeBetweenBullets);
                    yield return null;
                }
            }

            shooting = false;
            cannon.Color = Color.White;

            float BulletAngle(int index)
                => MathHelper.Lerp(fromAngleDeg, toAngleDeg, index / Math.Max(bullets - 1f, 1));
        }

        private IEnumerator Scream(int times, float interval)
        {
            Platformer.GameCam.Shake(times * interval, 1);

            Audio.PlayEvent(times switch
            {
                <= 1 => "SFX/Boss/Scream/Short",
                <= 3 => "SFX/Boss/Scream/Med",
                _ => "SFX/Boss/Scream/Long",
            });

            for (int i = 0; i < times; i++)
            {
                screamRings.Add(1);
                yield return Wait(interval);
            }
        }

        private void Explode()
        {
            Visible = false;
            Platformer.GameCam.Shake(0.3f, 2);

            AddComponent(new Sound3D("SFX/Boss/HitFinal", autoRemove: true));
            AddComponent(new Sound3D("SFX/Boss/MissileExplode", autoRemove: true));

            ParticleType explosion = Particles.Explosion.Copy();
            explosion.Direction = -90;
            explosion.DirectionRange = 180;
            explosion.SpeedMin = 10;
            explosion.SpeedMax = 200;
            Engine.CurrentMap.MiddlegroundSystem.Emit(explosion, Collider.Bounds, 100);
        }

        #endregion

        #region Level

        private IEnumerator MoveCamBlock(CameraBlock block, Vector2 amount, float time)
        {
            if (block == null)
                yield break;

            Vector2 from = block.Pos;

            //On the block, as the next chase replaces the boss and the camera would stay stuck
            block.AddComponent(new Timer(time, (timer) => block.Pos = Vector2.Lerp(from, from + amount, Ease.CubeInAndOut(timer.AmountCompleted())), block.SelfDestroy));
            yield return Wait(time);
        }

        private void SlowFireDown()
        {
            slowedFire = Engine.CurrentMap.Data.GetEntity<PushingFire>();
            if (slowedFire == null)
                return;

            fireSpeed = slowedFire.Speed;
            slowedFire.ChangeSpeed(fireSpeed / 2);
        }

        private void RestoreFireSpeed()
        {
            slowedFire?.ChangeSpeed(fireSpeed);
            slowedFire = null;
        }

        private IEnumerator HoldInput(float maxTime, Func<bool> released)
        {
            Platformer.HeldInput = Input.CurrentState;

            for (float timer = 0; timer < maxTime && !released(); timer += Engine.Deltatime)
                yield return null;

            Platformer.HeldInput = null;
        }

        private T GetTarget<T>(int index) where T : Entity
        {
            if (index < targets.Length && targets[index] is T target)
                return target;

            Debug.Log($"ChaseBoss {sequenceID}: target {index} should be a {typeof(T).Name}");
            return null;
        }

        #endregion

        private static IEnumerator Wait(float time)
            => Coroutine.WaitSeconds(time);
    }
}
