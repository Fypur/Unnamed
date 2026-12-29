using Fiourp;
using FMOD.Studio;
using Microsoft.Xna.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Unnamed
{
    public class Boss : Actor
    {
        #region constants

        public enum States { Cinematic, Waiting, Jumping, MachineGun, EnergyBeam, Missile, Hit, Dead }

        private const int width = 24;
        private const int height = 16;

        private const int initHealth = 4;
        private const int playerFightHealth = 3;
        private const float invincibilityTime = 2;

        private const float closeDistance = 30; //The boss doesn't shoot when the player is closer than this
        private const float safeJumpDistance = 40; //The boss doesn't jump closer than this to the player
        private const float landSoundAdvance = 0.3f;

        private const int screamRingCount = 5;
        private const float screamRingInterval = 0.5f;
        private const float screamEndTime = 2;
        private const float screamRingSpeed = 180;

        private const int machineGunBulletCount = 3;
        private const float machineGunRange = 10;
        private const float timeBetweenBullets = 7 / 60f;

        private const int beamThickness = 5;
        private const float beamLength = 1000;

        private static readonly Vector2 halfSize = new Vector2(width, height) / 2;
        private static readonly Vector2 introJumpOffset = new Vector2(120, -208);
        private static readonly Vector2 bossScreenPos = new Vector2(211, 120); //Relative to the level
        private static readonly Vector2 playerScreenPos = new Vector2(218, 162);

        private static readonly States[][] attackSequences = new States[][]
        {
            new States[] { States.MachineGun, States.MachineGun, States.EnergyBeam, States.Missile },
            new States[] { States.Missile, States.EnergyBeam, States.MachineGun, States.MachineGun },
            new States[] { States.EnergyBeam, States.Missile, States.Missile, States.MachineGun },
        };

        private static readonly ParticleType beamFire = CreateBeamFire();

        #endregion

        public static bool Dead = false;

        public int Health = initHealth;
        public BossCannon Cannon;

        private Player player;
        private BoxCollider boxCollider;
        private StateMachine<States> stateMachine;
        private Coroutine stateCoroutine;

        private JumpPoint rightFloor;
        private JumpPoint leftFloor;
        private JumpPoint centerFloor;
        private JumpPoint[] attackPoints;

        private States[] attackSequence;
        private int attackIndex;
        private bool clockWise;
        private bool recovering;

        private LineRenderer beam;
        private Sound3D chargeSound;
        private Timer slowMotion;
        private List<float> screamRings = new();

        private Tile bossScreen;
        private Tile playerScreen;

        private bool CanBeHit => !recovering && !stateMachine.Is(States.Cinematic) && !stateMachine.Is(States.Jumping) && !stateMachine.Is(States.Hit) && !stateMachine.Is(States.Dead);
        private bool PlayerIsClose => Vector2.DistanceSquared(MiddlePos, player.MiddlePos) < closeDistance * closeDistance;

        //Multiplies the time taken by attacks
        private float AttackTimeScale => Health switch
        {
            1 => 0.5f,
            2 => 0.7f,
            _ => 1
        };

        private struct JumpPoint
        {
            public Vector2 Pos;
            public float Rotation;

            public JumpPoint(Vector2 pos, float rotation)
            {
                Pos = pos;
                Rotation = rotation;
            }
        }

        public Boss(Vector2 position, Vector2[] jumpPositions) : base(position, new BoxCollider(Vector2.Zero, width, height, 0, halfSize), new Sprite(Color.White))
        {
            boxCollider = (BoxCollider)Collider;

            if (jumpPositions != null)
            {
                //The boss rotates around its center, so it has to be moved to touch the walls when it's on its side
                Vector2 wallOffset = new Vector2((width - height) / 2, 0);

                //Same order as the points placed in LDtk
                rightFloor = new JumpPoint(jumpPositions[0], 0);
                leftFloor = new JumpPoint(jumpPositions[1], 0);
                JumpPoint leftWall = new JumpPoint(jumpPositions[2] - wallOffset, MathHelper.PiOver2);
                JumpPoint ceiling = new JumpPoint(jumpPositions[3], MathHelper.Pi);
                JumpPoint rightWall = new JumpPoint(jumpPositions[4] + wallOffset, -MathHelper.PiOver2);
                centerFloor = new JumpPoint(jumpPositions[5], 0);

                attackPoints = new JumpPoint[] { rightFloor, leftFloor, leftWall, ceiling, rightWall };
            }

            Sprite.Add(AnimData.All["Boss"]);
            Sprite.Origin = halfSize;
            Sprite.Offset = halfSize;

            AddComponent(Cannon = new BossCannon());
        }

        public override void Awake()
        {
            base.Awake();

            player = Platformer.Player;
            Visible = false;

            stateMachine = new StateMachine<States>(States.Cinematic);
            SetStateRoutine(States.Waiting, Waiting);
            SetStateRoutine(States.Jumping, Jumping);
            SetStateRoutine(States.MachineGun, MachineGun);
            SetStateRoutine(States.EnergyBeam, EnergyBeam);
            SetStateRoutine(States.Missile, Missile);
            SetStateRoutine(States.Hit, TakeHit);
            SetStateRoutine(States.Dead, Dying);
            AddComponent(stateMachine);

            if (!Dead)
                player.Health = playerFightHealth;

            bossScreen = AddScreen(bossScreenPos, 34, 19);
            playerScreen = AddScreen(playerScreenPos, 22, 14);
            UpdateBossScreen(Dead ? 0 : Health);
            UpdatePlayerScreen(player.Health);

            if (Dead)
            {
                OpenExit();
                SelfDestroy();
                return;
            }

            ChooseAttackSequence();

            player.OnDamage += UpdatePlayerScreen;
            player.OnDeath += EndSlowMotion;
        }

        public void Start(bool skipEntrance)
        {
            if (Dead)
                return;

            Visible = true;
            AddComponent(new Coroutine(Intro(skipEntrance)));
        }

        public override void Update()
        {
            base.Update();

            if (!stateMachine.Is(States.EnergyBeam) && !stateMachine.Is(States.Dead))
                Cannon.Aim(player.MiddlePos);

            for (int i = 0; i < screamRings.Count; i++)
                screamRings[i] += screamRingSpeed * Engine.Deltatime;

            if (Collider.Collide(player.Collider))
                Hit();
        }

        public override void Render()
        {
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
            player.OnDamage -= UpdatePlayerScreen;
            player.OnDeath -= EndSlowMotion;

            EndSlowMotion();
            Platformer.InputLocked = false;

            base.OnDestroy();
        }

        #region States

        private void SetStateRoutine(States state, Func<IEnumerator> routine)
            => stateMachine.SetStateFunctions(state, () => AddComponent(stateCoroutine = new Coroutine(routine())), null, StopStateRoutine);

        //States can be interrupted at any point by a hit, so everything they leave behind is cleaned up here
        private void StopStateRoutine()
        {
            if (stateCoroutine?.ParentEntity != null)
                stateCoroutine.SelfDestroy();

            chargeSound?.Stop();
            chargeSound = null;

            FadeBeam(0.5f);
            Cannon.Color = Color.White;
        }

        private void ChooseAttackSequence()
        {
            attackSequence = attackSequences[Rand.NextInt(0, attackSequences.Length)];
            attackIndex = 0;
        }

        private void EndAttack()
        {
            attackIndex++;
            stateMachine.Switch(attackIndex < attackSequence.Length ? States.Waiting : States.Jumping);
        }

        private IEnumerator Waiting()
        {
            bool onWall = Math.Abs(Math.Sin(Rotation)) > 0.5f;
            Sprite.Play(onWall ? "wallRight" : "idle");

            yield return null;

            stateMachine.Switch(attackSequence[attackIndex]);
        }

        #endregion

        #region Movement

        private IEnumerator Jumping()
        {
            JumpPoint floor = ChooseFloorPoint();
            JumpPoint target = ChooseAttackPoint(floor);

            AddComponent(new Sound3D("SFX/Boss/Jump", autoRemove: true));

            IEnumerator jump = JumpTo(floor, 0.4f, Ease.CubicIn);
            while (jump.MoveNext())
                yield return jump.Current;

            jump = JumpTo(target, 0.5f, Ease.CubicOut);
            while (jump.MoveNext())
                yield return jump.Current;

            ChooseAttackSequence();
            stateMachine.Switch(States.Waiting);
        }

        private JumpPoint ChooseFloorPoint()
        {
            JumpPoint floor = MiddlePos.X - GameState.CurrentLevel.Pos.X < GameState.CurrentLevel.Size.X / 2 ? leftFloor : rightFloor;

            if (Pos == leftFloor.Pos)
                floor = rightFloor;
            else if (Pos == rightFloor.Pos)
                floor = leftFloor;

            return IsSafe(floor) ? floor : centerFloor;
        }

        private JumpPoint ChooseAttackPoint(JumpPoint floor)
        {
            JumpPoint[] possible = attackPoints.Where((point) => point.Pos != Pos && point.Pos != floor.Pos && IsSafe(point)).ToArray();
            return possible[Rand.NextInt(0, possible.Length)];
        }

        private bool IsSafe(JumpPoint point)
            => Vector2.DistanceSquared(player.Pos, point.Pos) > safeJumpDistance * safeJumpDistance;

        private IEnumerator JumpTo(JumpPoint target, float time, Func<float, float> verticalEase)
        {
            float jumpHeight = 0;
            if ((Pos == leftFloor.Pos && target.Pos == rightFloor.Pos) || (Pos == rightFloor.Pos && target.Pos == leftFloor.Pos))
            {
                jumpHeight = 200;
                verticalEase = Ease.None;
            }

            RotateTo(target.Rotation, time);
            AddComponent(new Timer(time - landSoundAdvance, null, () => AddComponent(new Sound3D("SFX/Boss/JumpLandSlam", autoRemove: true))));

            IEnumerator jump = BezierJump(target.Pos, time, jumpHeight, verticalEase);
            while (jump.MoveNext())
                yield return jump.Current;

            SetRotation(target.Rotation);
            Land();
        }

        private IEnumerator BezierJump(Vector2 to, float time, float jumpHeight, Func<float, float> verticalEase)
        {
            Vector2 from = Pos;
            Vector2[] controlPoints = new Vector2[] { from, new Vector2((from.X + to.X) / 2, from.Y - jumpHeight), to };

            for (float timer = 0; timer < time; timer += Engine.Deltatime)
            {
                Pos.X = MathHelper.Lerp(from.X, to.X, timer / time);
                Pos.Y = Bezier.Quadratic(controlPoints, verticalEase(timer / time)).Y;
                yield return null;
            }

            Pos = to;
        }

        private void Land()
        {
            Platformer.GameCam.LightShake();

            boxCollider.RefreshVertices();
            Vector2 feet1 = boxCollider.WorldVertices[2];
            Vector2 feet2 = boxCollider.WorldVertices[3];
            float direction = MathHelper.ToDegrees(Rotation);

            Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Dust, feet1, feet2, 30, direction);
            Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Dust, feet1, feet2, 30, direction + 180);
        }

        private void SetRotation(float rotation)
        {
            Rotation = rotation;
            boxCollider.Rotation = rotation;
            Sprite.Rotation = rotation;
        }

        private void RotateTo(float target, float time)
            => Rotate(MathHelper.WrapAngle(target - Rotation), time);

        private void Rotate(float amount, float time)
        {
            float from = Rotation;
            AddComponent(new Timer(time, (timer) => SetRotation(from + amount * timer.AmountCompleted()), () => SetRotation(from + amount)));
        }

        #endregion

        #region Attacks

        private IEnumerator MachineGun()
        {
            Cannon.Color = Color.Yellow;
            clockWise = !clockWise;

            yield return new Coroutine.WaitForSeconds(1 * AttackTimeScale);
            yield return new Coroutine.PausedUntil(() => !PlayerIsClose);

            int sign = clockWise ? 1 : -1;
            float initAngle = (player.MiddlePos - Cannon.MuzzlePos).ToAngleDegrees() - machineGunRange / 2 * sign;

            for (int i = 0; i < machineGunBulletCount; i++)
            {
                Shoot(new MachineGunBullet(Cannon.MuzzlePos, initAngle + i * machineGunRange / machineGunBulletCount * sign));
                Platformer.GameCam.Shake(0.3f, 0.7f);
                yield return new Coroutine.WaitForSeconds(timeBetweenBullets);
            }

            EndAttack();
        }

        private IEnumerator Missile()
        {
            Cannon.Color = Color.Orange;

            yield return new Coroutine.WaitForSeconds(0.7f * AttackTimeScale);
            yield return new Coroutine.PausedUntil(() => !PlayerIsClose);

            Shoot(new HomingMissile(Cannon.MuzzlePos));
            Cannon.Color = Color.White;

            yield return new Coroutine.WaitForSeconds(1 * AttackTimeScale);

            EndAttack();
        }

        private IEnumerator EnergyBeam()
        {
            IEnumerator charge = ChargeBeam(() => player.MiddlePos);
            while (charge.MoveNext())
                yield return charge.Current;

            yield return new Coroutine.WaitForSeconds(0.3f * AttackTimeScale);
            yield return new Coroutine.PausedUntil(() => !PlayerIsClose);

            IEnumerator fire = FireBeam();
            while (fire.MoveNext())
                yield return fire.Current;

            EndAttack();
        }

        private void Shoot(Entity projectile)
        {
            Engine.CurrentMap.Instantiate(projectile);
            GameState.CurrentLevel.DestroyOnUnload(projectile);
        }

        private IEnumerator ChargeBeam(Func<Vector2> target)
        {
            Cannon.Color = Color.Green;
            Cannon.Aim(target());

            beam = (LineRenderer)AddComponent(new LineRenderer(Cannon.MuzzlePos, BeamEnd(target()), null, 1, Color.LightCoral));
            chargeSound = (Sound3D)AddComponent(new Sound3D("SFX/Boss/ChargeBeam", autoRemove: true));

            for (float timer = 0.7f * AttackTimeScale; timer >= 0; timer -= Engine.Deltatime)
            {
                Cannon.Aim(target());
                beam.Positions[0] = Cannon.MuzzlePos;
                beam.Positions[1] = BeamEnd(target());
                yield return null;
            }
        }

        private IEnumerator FireBeam()
        {
            chargeSound.Stop();
            AddComponent(new Sound3D("SFX/Boss/BeamExplode", autoRemove: true));

            Vector2 start = beam.Positions[0];
            Vector2 end = beam.Positions[1];
            float side1 = VectorHelper.Normal(start - end).ToAngleDegrees();
            float side2 = VectorHelper.Normal2(start - end).ToAngleDegrees();

            bool thick = false;
            for (float timer = 0.5f; timer >= 0; timer -= Engine.Deltatime)
            {
                thick = !thick;
                beam.Thickness = thick ? beamThickness + 1 : beamThickness;

                Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Dust, start, 4);
                Engine.CurrentMap.MiddlegroundSystem.Emit(beamFire, start, end, 1, side1);
                Engine.CurrentMap.MiddlegroundSystem.Emit(beamFire, start, end, 1, side2);

                if (Collision.LineBoxCollision((AABBCollider)player.Collider, start, end))
                    player.Damage();

                Platformer.GameCam.LightShake();
                yield return null;
            }

            FadeBeam(0.3f);
            yield return new Coroutine.WaitForSeconds(0.3f);
        }

        private void FadeBeam(float time)
        {
            if (beam == null)
                return;

            LineRenderer faded = beam;
            int thickness = faded.Thickness;
            beam = null;

            AddComponent(new Timer(time, (timer) => faded.Thickness = (int)(thickness * timer.Value / timer.MaxValue), () => RemoveComponent(faded)));
        }

        private Vector2 BeamEnd(Vector2 target)
        {
            Vector2 end = Cannon.MuzzlePos + (target - Cannon.MuzzlePos).Normalized() * beamLength;
            return Raycast.FastRay(Cannon.MuzzlePos, end, GameState.CurrentGrid.GridCollider).EndPoint;
        }

        private static ParticleType CreateBeamFire()
        {
            ParticleType fire = Particles.Fire.Copy();
            fire.SpeedMin = 10;
            fire.SpeedMax = 20;
            fire.Acceleration = Vector2.Zero;
            return fire;
        }

        #endregion

        #region Health

        public void Hit()
        {
            if (!CanBeHit)
                return;

            recovering = true;
            AddComponent(new Timer(invincibilityTime, null, () => recovering = false));

            //The interrupted routine must not run anymore, it could switch to another state
            StopStateRoutine();
            stateMachine.Switch(States.Hit);
        }

        private IEnumerator TakeHit()
        {
            Health--;
            UpdateBossScreen(Health);

            AddComponent(new Sound3D(Health <= 0 ? "SFX/Boss/HitFinal" : "SFX/Boss/Hit", autoRemove: true));

            Sprite.Play("hit");
            Sprite.Origin = new Vector2(Sprite.Width, Sprite.Height) / 2;
            Sprite.OnChange = () =>
            {
                Sprite.Origin = halfSize;
                Sprite.OnChange = null;
            };

            Platformer.Freeze(0.2f);
            Platformer.GameCam.Shake(0.4f, 2);

            yield return new Coroutine.WaitForSeconds(0.4f);

            slowMotion = (Timer)AddComponent(new Timer(0.3f, (timer) => Platformer.TimeScale = 0.2f + timer.AmountCompleted() * 0.7f, EndSlowMotion));
            AddComponent(new Timer(0.2f, (timer) => Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Spark, Collider.Bounds, 3)));
            AddComponent(new Timer(1, (timer) => Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Fire, Collider.Bounds, 1)));

            Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Explosion, Collider.Bounds, 20);
            Platformer.GameCam.LightShake();

            stateMachine.Switch(Health <= 0 ? States.Dead : States.Jumping);
        }

        private void EndSlowMotion()
        {
            if (slowMotion == null)
                return;

            slowMotion.Paused = true;
            slowMotion = null;
            Platformer.TimeScale = 1;
        }

        private Tile AddScreen(Vector2 levelPosition, int width, int height)
        {
            Tile screen = new Tile(GameState.CurrentLevel.Pos + levelPosition, width, height, new Sprite()) { Layer = -1 };
            Engine.CurrentMap.Instantiate(screen);
            GameState.CurrentLevel.DestroyOnUnload(screen);
            return screen;
        }

        private void UpdateBossScreen(int health)
            => bossScreen.Sprite.Texture = DataManager.Objects["scenery/bossScreen" + (initHealth - health + 1)];

        private void UpdatePlayerScreen(int health)
            => playerScreen.Sprite.Texture = DataManager.Objects["scenery/playerHealth" + (health + 1)];

        #endregion

        #region Cinematics

        private IEnumerator Intro(bool skipEntrance)
        {
            if (!skipEntrance)
            {
                Vector2 landPos = Pos;
                Pos += introJumpOffset;

                IEnumerator jump = BezierJump(landPos, 0.4f, 0, Ease.CubicIn);
                while (jump.MoveNext())
                    yield return jump.Current;

                Land();
                yield return new Coroutine.WaitForSeconds(1);
            }

            player.Velocity += (player.MiddlePos - MiddlePos).Normalized() * 300 + new Vector2(0, -200);
            Platformer.InputLocked = true;

            PlayChaseMusic();
            Audio.PlayEvent("SFX/Boss/Scream/Long");
            Platformer.GameCam.Shake(screamRingCount * screamRingInterval, 1);

            for (int i = 0; i < screamRingCount; i++)
            {
                screamRings.Add(1);
                yield return new Coroutine.WaitForSeconds(screamRingInterval);
            }

            yield return new Coroutine.WaitForSeconds(screamEndTime);

            screamRings.Clear();
            Platformer.InputLocked = false;
            stateMachine.Switch(States.Jumping);
        }

        private static void PlayChaseMusic()
        {
            Platformer.Music.getPlaybackState(out PLAYBACK_STATE state);
            Platformer.Music.getDescription(out EventDescription description);
            description.getPath(out string path);

            if (state == PLAYBACK_STATE.PLAYING && path != null && path.Contains("Chase"))
                return;

            Audio.StopEvent(Platformer.Music);
            Platformer.Music = Audio.PlayEvent("Soundtrack/Chase");
        }

        private IEnumerator Dying()
        {
            Dead = true;
            Vector2 exitPos = GetExits().First().MiddlePos;

            if (Pos != leftFloor.Pos)
            {
                AddComponent(new Sound3D("SFX/Boss/Jump", autoRemove: true));
                RotateTo(leftFloor.Rotation, 0.5f);
                AddComponent(new Timer(0.5f - landSoundAdvance, null, () => AddComponent(new Sound3D("SFX/Boss/JumpLandSlam", autoRemove: true))));

                IEnumerator jump = BezierJump(leftFloor.Pos, 0.5f, 50, Ease.None);
                while (jump.MoveNext())
                {
                    Cannon.Aim(exitPos);
                    yield return jump.Current;
                }

                Land();
            }

            for (float timer = 1.5f; timer >= 0; timer -= Engine.Deltatime)
            {
                Cannon.Aim(exitPos);
                yield return null;
            }

            IEnumerator charge = ChargeBeam(() => exitPos);
            while (charge.MoveNext())
                yield return charge.Current;

            yield return new Coroutine.WaitForSeconds(0.7f);

            OpenExit();
            player.Health = 1;
            UpdatePlayerScreen(player.Health);

            IEnumerator fire = FireBeam();
            while (fire.MoveNext())
                yield return fire.Current;

            Cannon.Color = Color.White;
            yield return new Coroutine.WaitForSeconds(1);

            AddComponent(new Sound3D("SFX/Boss/Jump", autoRemove: true));

            Rotate(MathHelper.TwoPi, 1);

            Vector2 outsidePos = new Vector2(GameState.CurrentLevel.Pos.X + GameState.CurrentLevel.Size.X + width, exitPos.Y);
            IEnumerator leave = BezierJump(outsidePos, 1, 220, Ease.None);
            while (leave.MoveNext())
            {
                Cannon.Aim(outsidePos);
                yield return leave.Current;
            }

            SelfDestroy();
        }

        private static IEnumerable<Platform> GetExits()
            => GameState.CurrentLevel.EntityData.OfType<Platform>();

        private static void OpenExit()
        {
            foreach (Platform exit in GetExits())
                exit.SelfDestroy();

            Engine.CurrentMap.Data.GetEntity<PushingFire>()?.Activate();
        }

        #endregion
    }
}
