using Fiourp;
using FMOD.Studio;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

namespace Unnamed
{
    public class Player : Actor
    {
        #region constants

        public enum States { Idle, Running, Jumping, Ascending, Falling, Dashing, Swinging, WallSliding, Pulling, Jetpack, Dead, Damaged }

        public const int PlayerWidth = 8;
        public const int PlayerHeight = 13;
        public static readonly Vector2 SpriteOrigin = Vector2.One * 8;
        public static readonly Vector2 SpriteOffset = Vector2.One * 5;

        private const float maxSpeed = 90;
        private const float maxFallingSpeed = 260;
        private const float maxFallSlidingSpeed = 150; //Max Falling Speed while Wall Sliding
        private const float dashSpeed = 200;

        private const float jetpackPowerX = 20;
        private const float jetpackPowerY = 20;
        private const float maxJetpackSpeedX = 170;
        private const float maxJetpackSpeedY = 120;
        private const float maxJetpackTime = 0.5f;
        private const float maxPotentialFallingSpeed = 400;
        private const int initHealth = 1;
        private const float invicibilityTime = 2;

        private const float acceleration = 1500f;
        private const float airAcceleration = 900f;
        private const float swingAcceleration = 3f; //Swing accel is very low since friction isn't applied
        private const float friction = 1200;
        private const float airFriction = 480;

        private const float wallJumpSideForce = 160f;
        private const float jumpForce = 200f;
        private const float constGravityScale = 1.2f;

        private const float maxJumpTime = 0.4f;
        private const float dashTime = 0.2f;
        private const float unstickTime = 0.1f;
        private const float safeTime = 1.0f;

        private const float coyoteTime = 0.07f;
        private const float jumpGraceTime = 0.1f;
        private const float swingGraceTime = 0.1f;
        //Can wall jump if wall is this far away from the wall in pixels
        private const float wallJumpPixelGap = 4;
        private const int maxBonkOffset = 3;

        public static readonly ParticleType Dust = Particles.NonFadingDust.Copy();

        #endregion

        #region variables

        private readonly StateMachine<States> stateMachine;
        public AABBCollider AABBCollider => (AABBCollider)Collider;

        public bool CanMove = true;
        public bool CanDie = true;
        public bool Safe = true;
        public bool Jetpacking;
        public bool CanJetpack = true;
        public bool CanWallJump = true;
        public Vector2 JetpackPowerCoef = Vector2.One;
        public Vector2 JetpackDirectionalPowerCoef = Vector2.Zero;
        public Vector2 RespawnPoint;
        public event Action OnDeath = delegate { };
        public event Action<int> OnDamage = delegate { };
        public event Action OnDeathTransition = delegate { };
        public Vector2 PrevVelocity;
        public int Health = initHealth;
        public bool CanAnimateSprite = false;
        private Vector2 previousExactPos;

        private bool onGround;
        private bool previousOnGround = true;
        private bool onWall;
        private bool onFarWall;
        private bool onRightWall;
        private bool onRightFarWall;
        private bool collisionX;
        private bool collisionY;
        private bool couldMove = true;
        private bool invincible;

        private float xMoving;
        private float yMoving;
        private int xMovingRaw;
        private int yMovingRaw;
        public int Facing = 1;
        public bool IsFlipped => stateMachine.Is(States.WallSliding) ? onRightWall : Facing == -1;

        private bool normalMouvement = true;
        private bool cancelJump;
        private bool hasDashed;
        private bool isUnsticking;
        private bool canUnstick;
        private bool inCoyoteTime;
        private float potentialFallingSpeed;
        private float gravityScale = constGravityScale;
        //private bool inSwingGraceTime;
        private bool heldSwing;

        private float jetpackTime;
        private BoostBar boostBar;

        private float totalRopeLength;
        private Kinematic grappledSolid;
        public List<Vector2> SwingPositions = new List<Vector2>();
        public List<int> SwingPositionsSign = new List<int>() { 0 };
        private bool isAtSwingEnd;

        private List<Kinematic> wallJumpableKinematics;

        //Controls
        public static ControlList LeftControls = new ControlList(Keys.Left, Buttons.LeftThumbstickLeft, Buttons.DPadLeft);
        public static ControlList RightControls = new ControlList(Keys.Right, Buttons.LeftThumbstickRight, Buttons.DPadRight);
        public static ControlList UpControls = new ControlList(Keys.Up, Buttons.LeftThumbstickUp, Buttons.DPadUp);
        public static ControlList DownControls = new ControlList(Keys.Down, Buttons.LeftThumbstickDown, Buttons.DPadDown);
        public static ControlList JumpControls = new ControlList(Keys.C, Buttons.A, Buttons.B);
        public static ControlList JetpackControls = new ControlList(Keys.X, Buttons.X, Buttons.Y);
        public static ControlList SwingControls = new ControlList(Keys.Z, Buttons.LeftTrigger, Buttons.RightTrigger);
        private Input.State canMoveState;

        private Sound3D jetpackAudio;
        private Sound3D swingAudio;

        #endregion

        public Player(Vector2 position) : base(position, new AABBCollider(Vector2.Zero, PlayerWidth, PlayerHeight), new Sprite(Color.White))
        {
            Sprite.Add(AnimData.All["Player"]);

            Sprite.Play("idle");
            //Sprite.Offset = new Vector2(-3, -3);

            Sprite.Origin = SpriteOrigin;
            Sprite.Offset = SpriteOffset;
            //Sprite.Origin = HalfSize;

            stateMachine = new StateMachine<States>(States.Idle);

            bool startRun = false;
            stateMachine.SetStateFunctions(States.Running, () => { Sprite.Play("run"); Audio.PlayEvent("SFX/Player/FootStep"); startRun = true; }, () =>
            {
                if (Rand.NextDouble() < 0.1f)
                    Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.LightBigDust, new Rectangle(AABBCollider.Bounds.X + (Facing == 1 ? 2 : 3), AABBCollider.Bounds.Bottom - 2, 3, 3), 1);

                Sprite.OnFrameChange = () =>
                {
                    if ((!startRun && Sprite.CurrentFrame == 1) || Sprite.CurrentFrame == 3)
                        AddComponent(new Sound3D("SFX/Player/FootStep", true));

                    startRun = false;
                };
            }, () => Sprite.OnFrameChange = null);

            stateMachine.SetStateFunctions(States.Jumping, () => Sprite.Play("jump"), null, null);
            stateMachine.SetStateFunctions(States.Ascending, () => Sprite.Play("ascend"), () => { if (Velocity.Y >= 0) stateMachine.Switch(States.Falling); }, null);
            stateMachine.SetStateFunctions(States.Falling, () => Sprite.Play("fall"), null, null);
            stateMachine.SetStateFunctions(States.Idle, () => Sprite.Play("idle"), null, null);
            stateMachine.SetStateFunctions(States.WallSliding, () => Sprite.Play("wallSlide"), () => { if (!onWall) stateMachine.Switch(States.Ascending); }, null);
            stateMachine.SetStateFunctions(States.Jetpack, () => Sprite.Play("ascend"), () => { if (Velocity.Y >= 0) stateMachine.Switch(States.Falling); }, null);

            TrailRenderer trail = new TrailRenderer(Particles.Trail, AABBCollider.HalfSize, 0.03f, Math.Max(PlayerWidth, PlayerHeight) / 2);
            trail.Condition = () => Velocity.Length() > 210;

            stateMachine.SetStateFunctions(States.Swinging, () =>
                {
                    Sprite.Play("swing");
                    AddComponent(trail);

                    if (grappledSolid is ISwinged swinged)
                        swinged.OnSwing(this, () => isAtSwingEnd);
                }, null,
                        () =>
                {
                    if (grappledSolid is ISwinged swinged)
                        swinged.OnStopSwing(this);
                    if (Sprite.Rotation != 0)
                    {
                        float initRot = Sprite.Rotation;
                        //Debug.Log(Sprite.Rotation);
                        if (initRot > (float)Math.PI / 2)
                        {
                            float val = 0.5f;
                            AddComponent(new Timer(val + 0.2f, (timer) =>
                            {
                                if (timer.Value <= val)
                                    ShowWhiteBar(Ease.Reverse(timer.Value / val));
                            }, HideWhiteBar));
                        }

                        AddComponent(new Timer(0.25f, (timer) =>
                        {
                            if (onGround)
                                timer.TimeScale = 4;

                            if (initRot > (float)Math.PI / 2 && initRot < (float)Math.PI)
                                Sprite.Rotation = initRot + Ease.Reverse(timer.Value / timer.MaxValue) * (2 * (float)Math.PI - initRot);
                            else
                                Sprite.Rotation = initRot * (timer.Value / timer.MaxValue);
                        }, () => Sprite.Rotation = 0));
                    }
                    ResetSwing();
                    RemoveComponent(trail);
                });

            AddComponent(stateMachine);

            RespawnPoint = position;
            Layer = 2;

            jetpackTime = maxJetpackTime;
            boostBar = (BoostBar)AddChild(new BoostBar(Pos + new Vector2(1, -5), AABBCollider.Width - 1, 1, 0.5f));

            previousExactPos = ExactPos;
        }

        public override void Awake()
        {
            base.Awake();

            Platformer.Player = this;

            swingAudio = (Sound3D)AddComponent(new Sound3D("SFX/Player/Swing"));
            swingAudio.Sound.stop(STOP_MODE.IMMEDIATE);
            jetpackAudio = (Sound3D)AddComponent(new Sound3D("SFX/Player/Jetpack"));
            jetpackAudio.Sound.stop(STOP_MODE.IMMEDIATE);

            AddComponent(new CircleLight(AABBCollider.HalfSize, 40, new Color(Color.White, 5), new Color(Color.White, 0)));
        }

        public override void Update()
        {
            if (!CanMove)
            {
                if (couldMove)
                    canMoveState = Input.OldState;
                /*swingPositions.Clear();
                swingPositionsSign = new List<int> { 0 };
                if (stateMachine.Is(States.Swinging))
                    stateMachine.Switch(States.Ascending);*/
                isAtSwingEnd = false;

                Jetpacking = false;
                heldSwing = false;

                if (jetpackAudio.Sound.isValid())
                    Audio.StopEvent(jetpackAudio.Sound);


            }

            Sprite.Active = CanAnimateSprite || CanMove;

            PrevVelocity = Velocity;

            wallJumpableKinematics = new List<Kinematic>(ParentMap.NonActorKinematics);
            wallJumpableKinematics.RemoveAll((k) => k is JumpThru);

            onGround = CollisionCheck(Pos + new Vector2(0, 1), true, out Kinematic onGroundEntity);
            onRightWall = CollisionCheck(Pos + new Vector2(1, 0), false);
            onWall = onRightWall || CollisionCheck(Pos + new Vector2(-1, 0), false);

            if (onWall)
            {
                onFarWall = true;
                onRightFarWall = onRightWall;
            }
            else
            {
                onRightFarWall = CollisionCheck(Pos + new Vector2(wallJumpPixelGap, 0), false);
                onFarWall = onRightFarWall || CollisionCheck(Pos + new Vector2(-wallJumpPixelGap, 0), false);
            }

            if (!CanWallJump)
            {
                onWall = false;
                onFarWall = false;
            }

            couldMove = CanMove;

            base.Update();

            if (!CanMove)
                return;
            else if (!couldMove)
            {
                Input.State state = Input.OldState;
                Input.OldState = canMoveState;
                canMoveState = state;
            }

            {
                xMoving = yMoving = 0;
                if (RightControls.Is() && !Input.GetButton(Buttons.LeftThumbstickRight)) xMoving = 1;
                if (LeftControls.Is() && !Input.GetButton(Buttons.LeftThumbstickLeft)) xMoving = -1;
                if (!((RightControls.Is() && !Input.GetButton(Buttons.LeftThumbstickRight)) ^ LeftControls.Is() && !Input.GetButton(Buttons.LeftThumbstickLeft))) xMoving = 0; //Using ^ which means XOR

                if (UpControls.Is() && !Input.GetButton(Buttons.LeftThumbstickUp)) yMoving = -1;
                if (DownControls.Is() && !Input.GetButton(Buttons.LeftThumbstickDown)) yMoving = 1;
                if (!((UpControls.Is() && !Input.GetButton(Buttons.LeftThumbstickUp)) ^ (DownControls.Is() && !Input.GetButton(Buttons.LeftThumbstickDown)))) yMoving = 0;

                if (Input.GamePadConnected)
                {
                    if (xMoving == 0)
                        xMoving = Input.GetLeftThumbstick().X;
                    if (yMoving == 0)
                        yMoving = -Input.GetLeftThumbstick().Y;
                    xMovingRaw = xMoving > 0.3f ? 1 : xMoving < -0.3f ? -1 : 0;
                    yMovingRaw = yMoving > 0.4f ? 1 : yMoving < -0.2f ? -1 : 0;
                }
                else
                {
                    xMovingRaw = (int)xMoving;
                    yMovingRaw = (int)yMoving;
                }
            }

            if (onGround && stateMachine.Is(States.Swinging))
            {
                //if (Sprite.Rotation == (swingPositions[swingPositions.Count - 1] - MiddlePos).ToAngle() + (float)Math.PI / 2)
                //Sprite.Rotation = 0;
                stateMachine.Switch(States.Idle);
            }

            if (onGround && xMoving == 0 && normalMouvement && !stateMachine.Is(States.Swinging) && !stateMachine.Is(States.Jumping) && !stateMachine.Is(States.Jetpack))
                stateMachine.Switch(States.Idle);
            else if (onGround && !stateMachine.Is(States.Swinging) && !stateMachine.Is(States.Jumping) && !stateMachine.Is(States.Jetpack) && normalMouvement)
                stateMachine.Switch(States.Running);

            //Velocity calculation and clamping

            if (normalMouvement && onGround)
                Velocity.X = VelocityApproach(acceleration, friction);
            else if (normalMouvement && isAtSwingEnd)
                Velocity.X += xMoving * swingAcceleration;
            else if (normalMouvement && !onWall)
                Velocity.X = VelocityApproach(airAcceleration, airFriction);

            float VelocityApproach(float acceleration, float friction)
            {
                if (xMoving != 0 && (xMoving >= 0 ? Velocity.X <= maxSpeed : Velocity.X >= -maxSpeed))
                {
                    //Debug.LogUpdate("accel");
                    return Approach(Velocity.X, (xMoving > 0.3f ? 1 : xMoving < -0.3f ? -1 : xMoving) * maxSpeed, acceleration * Engine.Deltatime);
                }
                //Debug.LogUpdate("fric");
                return Approach(Velocity.X, 0, friction * Engine.Deltatime);
            }

            float Approach(float value, float approached, float move)
            {
                if (value < approached)
                    return Math.Min(value + move, approached);
                return Math.Max(value - move, approached);
            }

            //CanJetpack = false;

            //Celeste code this is inspired from
            /*if (Math.Abs(Speed.X) > max && Math.Sign(Speed.X) == moveX)
                Speed.X = Calc.Approach(Speed.X, max * moveX, RunReduce * mult * Engine.DeltaTime);  //Reduce back from beyond the max speed
            else
                Speed.X = Calc.Approach(Speed.X, max * moveX, RunAccel * mult * Engine.DeltaTime);   //Approach the max speed*/

            /*if (normalMouvement && !stateMachine.Is(States.Swinging) && !Jetpacking)
                Velocity.X = Math.Clamp(Velocity.X, -maxSpeed, maxSpeed);*/


            if (Velocity.X <= 1 && Velocity.X >= -1)
                Velocity.X = 0;

            Safe = onGround;

            {
                if (previousOnGround && !onGround)
                {
                    inCoyoteTime = true;
                    AddComponent(new Timer(coyoteTime, null, () => inCoyoteTime = false));
                }


                if (onWall && !onGround && !stateMachine.Is(States.Swinging))
                    WallSlide();
                else
                {
                    gravityScale = constGravityScale;
                    isUnsticking = false;
                }

                if (JumpControls.IsDown() && !stateMachine.Is(States.Jumping))
                {
                    bool TryJump()
                    {
                        if (!CanMove)
                            return false;

                        if (onGround || inCoyoteTime)
                        {
                            Jump();
                            return true;
                        }
                        else if (onFarWall)
                        {
                            if (!onWall)
                                onRightWall = onRightFarWall;

                            WallJump();
                            return true;
                        }

                        return false;
                    }

                    //Take the jump if on the ground, else wait for jump grace period
                    if (!TryJump())
                    {
                        AddComponent(new Timer(jumpGraceTime, (timer) =>
                        {
                            if (TryJump())
                                RemoveComponent(timer);
                        }, () =>
                        {
                            TryJump();
                        }));
                    }
                }

                if (onGround)
                {
                    if (Velocity.Y > 0)
                        Velocity.Y = 0;
                }
                else
                    Velocity.Y += 9.81f * gravityScale;

                if (stateMachine.Is(States.WallSliding))
                    Velocity.Y = Math.Min(Velocity.Y, maxFallSlidingSpeed);
                else if (!stateMachine.Is(States.Swinging))
                {
                    Velocity.Y = Math.Min(Velocity.Y, maxFallingSpeed);
                }
            }

            {
                if (!onGround && CanJetpack && jetpackTime > 0 && JetpackControls.Is() && !(xMoving == 0 && yMoving == 0))
                {
                    Jetpack();
                }
                else
                {
                    Jetpacking = false;
                    if (jetpackAudio.Sound.isValid())
                        Audio.StopEvent(jetpackAudio.Sound);
                }

                if (onGround)
                {
                    jetpackTime = maxJetpackTime;
                    boostBar.Visible = false;
                }

                boostBar.Value = jetpackTime / maxJetpackTime;

                if (onGround || onWall)
                    cancelJump = false;

                if (Velocity.Y >= maxFallingSpeed)
                {
                    potentialFallingSpeed += 9.81f * gravityScale;
                    potentialFallingSpeed = Math.Min(potentialFallingSpeed, maxPotentialFallingSpeed);
                }
                else
                    potentialFallingSpeed = Velocity.Y;

                if (SwingControls.Is() && !stateMachine.Is(States.Swinging) && !heldSwing && !onGround)
                    ThrowRope();
                if (SwingControls.Is() && stateMachine.Is(States.Swinging))
                    Swing();
                else if (SwingControls.IsUp())
                {
                    heldSwing = false;

                    if (stateMachine.Is(States.Swinging))
                    {
                        Velocity.X *= 1.2f;
                        if (Velocity.Y < 0)
                            Velocity.Y *= 1.1f;
                        else
                            Velocity.Y *= 0.7f;

                        stateMachine.Switch(States.Ascending);
                    }
                }
            }

            if ((stateMachine.Is(States.Running) || stateMachine.Is(States.Idle)) && !CollisionCheck(Pos + Velocity * Engine.Deltatime + new Vector2(0, 1), true))
                stateMachine.Switch(States.Ascending);

            if (xMoving != 0 && !isUnsticking)
                Facing = Math.Sign(xMoving);

            if (!onGround)
            {
                AABBCollider collider = (AABBCollider)AABBCollider;
                float top = collider.WorldPos.Y;
                float bottom = collider.WorldPos.Y + collider.Height;

                foreach (JumpThru jumpThru in Engine.CurrentMap.Data.GetEntities<JumpThru>())
                {
                    float jumpThruTop = jumpThru.Collider.WorldPos.Y;
                    if (jumpThru.Collider.Collide(collider) && bottom - jumpThruTop < 3 && jumpThruTop != bottom - 1 && bottom - jumpThruTop >= 0 && PrevVelocity.Y < 0 && Velocity.Y >= 0)
                    {
                        //Pos.Y = jumpThru.Collider.AbsoluteTop - 1 - Height;

                        MoveY(jumpThruTop - 1 - bottom);
                        Velocity.Y = 0;
                        break;
                    }
                }
            }

            Dust.Acceleration = Velocity;

            collisionX = collisionY = false;
            previousOnGround = onGround;

            //Debug.LogUpdate("Player Health : " + Health);

            MoveX(Velocity.X * Engine.Deltatime, CollisionX);
            MoveY(Velocity.Y * Engine.Deltatime, new List<Kinematic>(ParentMap.NonActorKinematics), CollisionY);

            if (!couldMove)
                Input.OldState = canMoveState;
        }

        public override void Squish()
            => InstaDeath();

        public override void LateUpdate()
        {
            base.LateUpdate();

            previousExactPos = ExactPos;
        }

        #region Movement

        private void ThrowRope()
        {

            if (CheckForSwingingPoint(out Kinematic determinedGrappledSolid, out float distance))
            {
                grappledSolid = determinedGrappledSolid;
                Velocity.Y = potentialFallingSpeed;
                heldSwing = true;

                ActOnSwing(determinedGrappledSolid);
            }


            //If you want to use grace time with KeyDown instead of just Key
            /*if (!CheckForSwingingPoint(out Solid determinedGrappledSolid, out float distance) && !inSwingGraceTime)
            {
                AddComponent(new Timer(swingGraceTime, (timer) =>
                {
                    if (!SwingControls.Is())
                        timer.End();

                    if (CheckForSwingingPoint(out determinedGrappledSolid, out distance))
                    {
                        grappledSolid = determinedGrappledSolid;
                        Velocity.Y = potentialFallingSpeed;
                        ActOnSwing(determinedGrappledSolid);
                        timer.End();
                    }
                }, () => inSwingGraceTime = false));
                return;
            }*/

            bool CheckForSwingingPoint(out Kinematic swingingPoint, out float distance)
            {
                Kinematic determinedGrappledSolid = null;
                Kinematic reserveGrappledSolid = null;
                distance = float.PositiveInfinity;
                float reserveDistance = float.PositiveInfinity;

                foreach (Kinematic g in SwingingPoint.SwingingPoints)
                {
                    float d = Vector2.DistanceSquared(MiddleExactPos, g.MiddleExactPos);

                    if (d < distance && d < ((ISwinged)g).MaxSwingDistance * ((ISwinged)g).MaxSwingDistance)
                    {
                        Vector2 dir = g.Pos - Pos;
                        bool onRightDir = true;
                        int signX = Math.Sign(dir.X), signY = Math.Sign(dir.Y);

                        if (!((xMovingRaw == signX || (xMovingRaw == 0 && Facing == signX)) && (yMovingRaw == signY || yMovingRaw == 0)))
                        {
                            if (d > reserveDistance)
                                continue;
                            onRightDir = false;
                        }

                        if (g is GrapplingTrigger trigger && !trigger.Active)
                            continue;

                        if (!Raycast.FastRay(MiddleExactPos, g.MiddleExactPos, GameState.CurrentGrid.GridCollider).Hit)
                        {
                            if (onRightDir)
                            {
                                distance = d;
                                determinedGrappledSolid = g;
                            }
                            else
                            {
                                reserveGrappledSolid = g;
                                reserveDistance = d;
                            }
                        }
                    }
                }

                swingingPoint = null;

                if (determinedGrappledSolid == null)
                {
                    if (reserveGrappledSolid != null)
                    {
                        determinedGrappledSolid = reserveGrappledSolid;
                        distance = reserveDistance;
                    }
                    else
                        return false;
                }

                swingingPoint = determinedGrappledSolid;
                return true;
            }

            void ActOnSwing(Kinematic grappledSolid)
            {
                if (determinedGrappledSolid is ISwinged swinged)
                {
                    stateMachine.Switch(States.Swinging);
                    totalRopeLength = (float)Math.Sqrt(distance);

                    Vector2 grapplingPos = determinedGrappledSolid.MiddlePos;
                    //Vector2 grapplingPos = determinedGrappledSolid.MiddleExactPos;
                    SwingPositions.Add(grapplingPos);

                    Timer t = (Timer)AddComponent(new Timer(0.15f));

                    LineRenderer l = new LineRenderer(new List<Vector2> { MiddlePos, MiddlePos }, DataManager.Textures["Player/rope"], 2, Color.White,
                            (line) => { if (!stateMachine.Is(States.Swinging)) RemoveComponent(line); },
                        (line) =>
                        {
                            /*List<Vector2> linePositions = new List<Vector2>() { MiddlePos };
                            List<Vector2> reversedPositions = new List<Vector2>(swingPositions);
                            reversedPositions.Reverse();
                            linePositions.AddRange(reversedPositions);
                            line.Positions = linePositions;*/

                            if (t.Value > 0)
                            {
                                //Vector2 m = Pos + new Vector2(5, 0) * (float)Math.Cos(Sprite.Rotation);
                                Vector2 m = MiddlePos + (determinedGrappledSolid.MiddlePos - MiddlePos).Normalized() * 5;
                                Drawing.DrawSineWave(m + (determinedGrappledSolid.MiddlePos - m) * Ease.Reverse(t.Value / t.MaxValue), m, 10 * (t.Value / t.MaxValue), 1, 1, Color.Gray, Ease.QuintIn);
                                line.Positions.Clear();
                            }
                            else
                                line.RenderAction = (line) =>
                                {
                                    List<Vector2> linePositions = new List<Vector2>() { MiddlePos };
                                    List<Vector2> reversedPositions = new List<Vector2>(SwingPositions);
                                    reversedPositions.Reverse();
                                    linePositions.AddRange(reversedPositions);
                                    line.Positions = linePositions;

                                    /*Vector2 m = MiddlePos + (grapplingPos - MiddlePos).Normalized() * 7;
                                    Drawing.DrawSineWave(m + (grapplingPos - m) * Ease.Reverse(t.Value / t.MaxValue), m, 10 * (t.Value / t.MaxValue), 1, 1, Ease.QuintIn);
                                    line.Positions.Clear();*/
                                };
                        });


                    AddComponent(l);

                    //l.texture = DataManager.Textures["Player/rope"];
                }
                else if (determinedGrappledSolid is GrapplingTrigger trigger)
                {
                    stateMachine.Switch(States.Pulling);
                    trigger.Active = false;
                    bool deactivateLine = false;

                    AddComponent(new Timer(0.1f,
                        (timer) =>
                        {
                            Velocity.Y *= 0.5f;
                        },
                        () =>
                        {
                            trigger.Pulled();
                            deactivateLine = true;
                            stateMachine.Switch(States.Ascending);
                            Velocity.Y = -500;
                        }));

                    AddComponent(new LineRenderer(Pos, determinedGrappledSolid.Pos, DataManager.Textures["Player/rope"], 2, Color.White,
                        (line) => { if (deactivateLine) RemoveComponent(line); },
                        (line) =>
                        {
                            line.Positions[0] = Pos + new Vector2(AABBCollider.Width / 2, AABBCollider.Height / 2);
                            line.Positions[1] = determinedGrappledSolid.Pos;
                        }));
                }
            }
        }


        private void Swing()
        {
            #region Swinging

            Vector2 grapplePos = SwingPositions[SwingPositions.Count - 1];

            float ropeLength = totalRopeLength;
            for (int i = 0; i < SwingPositions.Count - 1; i++)
                ropeLength -= Vector2.Distance(SwingPositions[i], SwingPositions[i + 1]);

            Vector2 testPos = ExactPos + AABBCollider.HalfSize + Velocity * Engine.Deltatime;

            if ((grapplePos - testPos).Length() > ropeLength)
            {
                testPos = grapplePos + Vector2.Normalize(testPos - grapplePos) * ropeLength;
                Velocity = (testPos - ExactPos - AABBCollider.HalfSize) / Engine.Deltatime;
                isAtSwingEnd = true;
            }
            else
                isAtSwingEnd = false;

            if (!swingAudio.isPlaying())
                swingAudio.Play();

            if (isAtSwingEnd)
                swingAudio.SetVolume(Math.Clamp(Velocity.LengthSquared() / (150 * 150), 0, 1));
            else
                swingAudio.SetVolume(0);

            #endregion

            Sprite.Rotation = (SwingPositions[SwingPositions.Count - 1] - MiddlePos).ToAngleRad() + (float)Math.PI / 2;

            #region Determining the right position to Swing to (Rope colliding with terrain)

            SwingPositions[0] = grappledSolid.MiddleExactPos;

            List<Vector2> cornersToCheck = new List<Vector2>(GameState.CurrentGrid.GridCollider.Corners);
            RemoveGrapplingPoints();

            cornersToCheck.Remove(SwingPositions[SwingPositions.Count - 1]);

            AddGrapplingPoints(cornersToCheck, SwingPositions[SwingPositions.Count - 1]);
            #endregion

            #region Grappling Methods

            void AddGrapplingPoints(List<Vector2> cornersToCheck, Vector2 checkingFrom)
            {
                float angle = VectorHelper.GetAngle(checkingFrom - ExactPos - AABBCollider.HalfSize, checkingFrom - ExactPos - AABBCollider.HalfSize - Velocity * Engine.Deltatime);

                if (angle == 0)
                    return;

                float distanceFromPoint = Vector2.DistanceSquared(ExactPos + AABBCollider.HalfSize + Velocity * Engine.Deltatime, checkingFrom);

                float closestAngle = angle;
                Vector2? closestPoint = null;

                List<Vector2> nextCorners = new List<Vector2>();

                foreach (Vector2 corner in cornersToCheck)
                {
                    float cornerDistance = Vector2.DistanceSquared(checkingFrom, corner);
                    if (cornerDistance > distanceFromPoint)
                    {
                        continue;
                    }

                    float pointAngle = VectorHelper.GetAngle(checkingFrom - ExactPos - AABBCollider.HalfSize, checkingFrom - corner);

                    if (pointAngle * Math.Sign(angle) >= 0 && pointAngle * Math.Sign(angle) <= angle * Math.Sign(angle))
                    {
                        if (pointAngle * Math.Sign(closestAngle) <= closestAngle * Math.Sign(closestAngle))
                        {
                            closestAngle = pointAngle;
                            closestPoint = corner;
                        }

                        nextCorners.Add(corner);
                    }
                }

                if (closestPoint is Vector2 foundCorner)
                {
                    SwingPositions.Add(foundCorner);
                    SwingPositionsSign.Add(Math.Sign(angle));

                    nextCorners.Remove(foundCorner);

                    if (nextCorners.Count > 0)
                        AddGrapplingPoints(nextCorners, foundCorner);
                }
            }

            void RemoveGrapplingPoints()
            {
                for (int i = SwingPositions.Count - 1; i >= 1; i--)
                {
                    float grappleAngle = VectorHelper.GetAngle(SwingPositions[i - 1] - ExactPos - AABBCollider.HalfSize, SwingPositions[i - 1] - SwingPositions[i]);

                    if (Math.Sign(grappleAngle) == SwingPositionsSign[i])
                    {
                        cornersToCheck.Remove(SwingPositions[i]);

                        SwingPositions.RemoveAt(i);
                        SwingPositionsSign.RemoveAt(i);
                    }
                    else
                        break;



                }
            }

            #endregion
        }

        private void Jump()
        {
            stateMachine.Switch(States.Jumping);

            Velocity.X += LiftBoost.X;
            previousOnGround = false;

            float lift = LiftBoost.Y;

            var j = Audio.PlayEvent("SFX/Player/Jump");
            PlayerStats.JumpCount++;

            Engine.CurrentMap.MiddlegroundSystem.Emit(Dust, 7, new Rectangle((Pos + new Vector2(0, AABBCollider.Height - 3)).ToPoint(), new Point(AABBCollider.Width, 3)), null, xMoving == 1 ? 0 : xMoving == 0 ? -90 : 180, Dust.Color);

            AddComponent(new Timer(maxJumpTime, (timer) =>
            {
                if (collisionY || hasDashed || cancelJump)
                {
                    timer.End();
                    return;
                }

                float JumpTimeScale = 1;
                if (timer.Value < maxJumpTime - 0.07f && !JumpControls.Is())
                    JumpTimeScale = 10;

                /*if (Jetpacking && Velocity.Y < -100)
                    timer.TimeScale = 3;
                else
                    timer.TimeScale = 1;*/

                timer.TimeScale = JumpTimeScale;

                if (Jetpacking && -jumpForce * (timer.Value / maxJumpTime) + LiftBoost.Y > Velocity.Y)
                    return;

                if (lift < 0)
                {
                    lift += 9.81f * gravityScale;
                    if (lift > 0)
                        lift = 0;
                }

                Velocity.Y = -jumpForce * (timer.Value / maxJumpTime) + lift;

            }, () =>
            {
                cancelJump = false;
                LiftSpeed = new Vector2(LiftSpeed.X, 0);
                if (stateMachine.Is(States.Jumping))
                    stateMachine.Switch(States.Ascending);
            }));
        }

        private void WallJump()
        {
            stateMachine.Switch(States.Jumping);

            Audio.PlayEvent("SFX/Player/Jump");
            PlayerStats.JumpCount++;

            int wallJumpingDirection = onRightWall ? -1 : 1;
            float coef = 1;

            if (Velocity.Y < -250)
                coef += 0.5f;

            Facing = -Facing;
            Velocity.X = wallJumpSideForce * wallJumpingDirection * coef;
            Velocity.X += LiftSpeed.X;
            Velocity.Y -= jumpForce * 0.5f;

            if (onRightWall)
                Engine.CurrentMap.MiddlegroundSystem.Emit(Dust, new Rectangle((int)Pos.X + AABBCollider.Width - 1, (int)Pos.Y, 1, AABBCollider.Height), 7);
            else
                Engine.CurrentMap.MiddlegroundSystem.Emit(Dust, new Rectangle((int)Pos.X, (int)Pos.Y, 1, AABBCollider.Height), 7);

            AddComponent(new Timer(maxJumpTime + (coef == 1 ? 0 : 0.1f), (timer) =>
            {
                if (collisionY || hasDashed || cancelJump)
                {
                    timer.End();
                    return;
                }

                float JumpScale = 0;
                if (!JumpControls.Is())
                    JumpScale = 2;

                /*if (Jetpacking && Velocity.Y < -100)
                    timer.TimeScale = 1.3f;
                else
                    timer.TimeScale = 1;*/

                timer.TimeScale += JumpScale;

                if (!collisionY)
                    Velocity.Y = -jumpForce * coef * timer.Value / timer.MaxValue;

            }, () => { cancelJump = false; if (stateMachine.Is(States.Jumping)) stateMachine.Switch(States.Ascending); }));
        }

        public void CancelJump()
            => cancelJump = true;

        private void WallSlide()
        {
            stateMachine.Switch(States.WallSliding);
            if (Velocity.Y > 0)
                gravityScale = 0.5f * constGravityScale;

            if (onRightWall)
                Engine.CurrentMap.MiddlegroundSystem.Emit(Dust, new Rectangle((int)Pos.X + AABBCollider.Width - 1, (int)Pos.Y, 1, AABBCollider.Height), 2);
            else
                Engine.CurrentMap.MiddlegroundSystem.Emit(Dust, new Rectangle((int)Pos.X, (int)Pos.Y, 1, AABBCollider.Height), 2);


            Action OnUnstick = () =>
            {

                if (xMovingRaw == 0)
                {
                    canUnstick = true;
                    return;
                }

                MoveX(xMovingRaw);
                isUnsticking = false;
                canUnstick = false;
                gravityScale = constGravityScale;
                if (stateMachine.Is(States.WallSliding))
                    stateMachine.Switch(States.Ascending);
            };

            if (canUnstick && (xMovingRaw < 0) == onRightWall)
                OnUnstick();
            else if (!isUnsticking && (xMovingRaw == 0 || (xMovingRaw < 0) == onRightWall))
            {
                isUnsticking = true;
                AddComponent(new Timer(unstickTime, (timer) =>
                {
                    if (!(xMovingRaw == 0 || (xMovingRaw < 0) == onRightWall) || !onWall)
                    {
                        isUnsticking = false;
                        RemoveComponent(timer);
                    }
                },
                OnUnstick));
            }
        }

        public Vector2 LiftBoost
        {
            get
            {
                Vector2 boost = LiftSpeed;
                if (boost.Y > 0)
                    boost.Y = 0;

                return boost;
            }
        }

        private void Dash()
        {
            hasDashed = true;
            stateMachine.Switch(States.Dashing);

            int dir = Facing;
            Velocity.X += dashSpeed * dir;

            AddComponent(new Timer(dashTime, (timer) =>
            {
                if (collisionX)
                    timer.End();
                else
                {
                    Velocity.Y = 0;
                    normalMouvement = false;
                }
            }
            , () => normalMouvement = true));
        }

        private void Jetpack()
        {
            Vector2 dir = new Vector2(Math.Sign(xMoving), Math.Sign(yMoving));

            boostBar.Visible = true;

            if (!Jetpacking)
                jetpackAudio.Play();

            dir.X = dir.Normalized().X;

            jetpackTime -= Engine.Deltatime;
            if (jetpackTime <= 0)
                return;

            Vector2 coef = Vector2.One;

            if (((dir.Y < 0 && Velocity.Y > -10) || (dir.Y > 0 && Velocity.Y < 10)))
            {
                coef.Y += 1.5f;
            }

            /*
            if (Velocity.X * dir.X < 150)
            {
                if (!nerfedJetpack)
                    coef.X += 2;
                else
                    coef.X += 0.7f;
            }*/

            Vector2 coef2 = JetpackPowerCoef;

            if (JetpackDirectionalPowerCoef.X != 0 && Math.Sign(Velocity.X) == Math.Sign(JetpackDirectionalPowerCoef.X))
                coef2.X *= Math.Abs(JetpackDirectionalPowerCoef.X);
            if (JetpackDirectionalPowerCoef.Y != 0 && Math.Sign(Velocity.Y) == -Math.Sign(JetpackDirectionalPowerCoef.Y))
                coef2.Y *= Math.Abs(JetpackDirectionalPowerCoef.Y);

            //Velocity.Y = Math.Clamp(Velocity.Y, -140, 140);

            Vector2 d = dir * coef * coef2 * new Vector2(jetpackPowerX, jetpackPowerY);
            d = Vector2.Clamp(d + Velocity, new Vector2(-maxJetpackSpeedX, -maxJetpackSpeedY) * VectorHelper.Abs(coef2), new Vector2(maxJetpackSpeedX, maxFallingSpeed + maxJetpackSpeedY) * VectorHelper.Abs(coef2)) - Velocity;

            if (Math.Sign(d.X) != Math.Sign(xMoving))
                d.X = 0;
            if (Math.Sign(d.Y) != Math.Sign(yMoving))
                d.Y = 0;

            if (isAtSwingEnd && Math.Abs(d.X) < 10)
                d.X = xMovingRaw * 10;
            if (isAtSwingEnd && Math.Abs(d.Y) < 10)
                d.Y = yMovingRaw * 10;

            Velocity += d;

            Jetpacking = true;

            Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Jetpack, MiddlePos);
            jetpackAudio.SetParameter("JetpackTime", jetpackTime / maxJetpackTime);
        }

        #endregion

        #region Death

        public void Death()
        {
            if (!CanDie || stateMachine.Is(States.Dead))
                return;

            stateMachine.Switch(States.Dead);
            CanMove = false;

            Sprite.Play("ascend");

            ResetJetpack();
            ResetSwing();

            Platformer.GameCam.Shake(0.2f, 2);


            if (Velocity == Vector2.Zero)
            {
                stateMachine.Switch(States.Idle); //this is just to change the state from States.Dead so InstaDeath can execute
                InstaDeath();
            }
            else
            {
                Audio.PlayEvent("SFX/Player/DeathInit");

                Vector2 startPos = Pos;
                Vector2 endPos = Pos - Velocity.Normalized() * 15;

                HitStop(0.05f, () =>
                {
                    CanMove = false;
                    AddComponent(new Timer(0.2f, (timer) =>
                    {
                        Pos = Vector2.Lerp(startPos, endPos, Ease.QuintOut(Ease.Reverse(timer.Value / timer.MaxValue)));
                        Sprite.Color.A = (byte)((float)Math.Sin(timer.Value * 14) * 255); //Blinking
                        Sprite.Color.B = (byte)((float)Math.Sin(timer.Value * 14) * 255);
                        Sprite.Color.G = (byte)((float)Math.Sin(timer.Value * 14) * 255);

                        //UpdateChildrenPos();
                    },
                    () =>
                    {
                        Sprite.Color = Color.White;

                        stateMachine.Switch(States.Idle); //this is just to change the state from States.Dead so InstaDeath can execute
                        InstaDeath();
                    }));
                });
            }

            //Engine.CurrentMap.Instantiate(new ScreenFlash(0.5f, Ease.QuintOut));

            //Engine.CurrentMap.MiddlegroundSystem.Emit(ExplosionParticle, Bounds, 10);


        }

        public void InstaDeath()
        {
            if (!CanDie || stateMachine.Is(States.Dead))
                return;

            stateMachine.Switch(States.Dead);
            CanMove = false;

            Sprite.Play("ascend");

            ResetJetpack();
            ResetSwing();

            foreach (Trigger trig in Trigger.InstanciatedTriggers)
            {
                if (trig.Contains(this))
                    trig.OnTriggerExit(this);
            }

            PlayerStats.DeathCount++;

            Visible = false;

            OnDeath?.Invoke();
            OnDeath = delegate { };

            Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Explosion, AABBCollider.Bounds, 100);
            Platformer.GameCam.Shake(0.4f, 1);

            Audio.PlayEvent("SFX/Player/DeathExplosion");
            Health = initHealth;

            Velocity = Vector2.Zero;
            ScreenWipe.Start(1, Color.Black, () =>
            {
                stateMachine.Switch(States.Idle);
                Sprite.Play("idle");
                onGround = true;

                GameState.ReloadLevel(() =>
                {
                    MoveToGroundedRespawnPoint();

                    bool changedCamPos = false;
                    foreach (CameraLock camLock in Engine.CurrentMap.Data.GetEntities<CameraLock>())
                        if (camLock.Contains(this))
                        {
                            Platformer.GameCam.Pos = Platformer.GameCam.InBoundsPos(Pos, camLock.Collider.Bounds);
                            changedCamPos = true;
                        }

                    if (!changedCamPos)
                        Platformer.GameCam.Pos = ExactPos;

                    foreach (CameraOffset camOffset in Engine.CurrentMap.Data.GetEntities<CameraOffset>())
                    {
                        if (camOffset.Collider.Collide(AABBCollider))
                        {
                            camOffset.OnTriggerEnter(this);

                            //Platformer.GameCam.InBoundsOffset += camOffset.Offset;

                        }
                    }

                    Platformer.GameCam.Pos = Platformer.GameCam.InBoundsPos(Platformer.GameCam.InBoundsPos(Pos) + Platformer.GameCam.BoundedOffset, Platformer.GameCam.Bounds);
                    OnDeathTransition?.Invoke();

                    Active = true;
                    Visible = true;
                });
            }, () => CanMove = true);
        }

        public void MoveToGroundedRespawnPoint()
        {
            Vector2 groundedRespawnPos = RespawnPoint;
            bool found = false;
            for (int i = 0; i < 100; i++)
                if (!CollisionCheck(groundedRespawnPos + new Vector2(0, 1), true))
                    groundedRespawnPos += new Vector2(0, 1);
                else
                {
                    found = true;
                    break;
                }

            ExactPos = found ? groundedRespawnPos : RespawnPoint;
        }

        private void ResetJetpack()
        {
            jetpackTime = maxJetpackTime;
            JetpackPowerCoef = Vector2.One;
        }

        public void ResetSwing()
        {
            SwingPositions.Clear();
            SwingPositionsSign = new List<int>() { 0 };
            isAtSwingEnd = false;
            //swingAudio.stop(STOP_MODE.ALLOWFADEOUT);
            swingAudio.Stop();
            if (stateMachine.Is(States.Swinging))
                stateMachine.Switch(States.Ascending);
            boostBar.Visible = false;
        }

        #endregion

        #region Collision

        private void CollisionX(Entity collided)
        {
            if (collided is GlassWall gl && gl.Break(this, Velocity, true))
            {
                MoveX(Velocity.X * Engine.Deltatime - (ExactPos.X - previousExactPos.X), CollisionX);
                return;
            }

            Velocity.X = 0;
            collisionX = true;
        }

        private void CollisionY(Entity collided)
        {
            if (collided is JumpThru jumpThru)
                Pos.Y = jumpThru.Collider.WorldPos.Y - AABBCollider.Height;

            if (collided is GlassWall gl && gl.Break(this, Velocity, false))
            {
                MoveY(Velocity.Y * Engine.Deltatime - (ExactPos.Y - previousExactPos.Y), new List<Kinematic>(ParentMap.NonActorKinematics), CollisionY);
                return;
            }

            if (Velocity.Y > 0)
                Land();

            if (collided is Grid grid && Velocity.Y < -40)
            {
                int offset = (int)(Pos.X + AABBCollider.Width - grid.Pos.X) % grid.GridCollider.TileWidth;
                if (offset > maxBonkOffset)
                {
                    offset = (int)(Pos.X - grid.Pos.X) % grid.GridCollider.TileWidth;

                    if (offset < grid.GridCollider.TileWidth - maxBonkOffset)
                        offset = 0;
                    else
                        offset = grid.GridCollider.TileWidth - offset;
                }
                else
                    offset = -offset;

                if (offset != 0 && !grid.Collider.Contains(Pos - Vector2.UnitY + new Vector2(offset, 0)))
                {
                    Pos.X += offset;
                    MoveY(Velocity.Y * Engine.Deltatime - (ExactPos.Y - previousExactPos.Y), new List<Kinematic>(ParentMap.NonActorKinematics), CollisionY);
                    return;
                }
            }


            Velocity.Y = 0;
            collisionY = true;
        }

        private bool CollisionCheck(Vector2 position, bool platforms, out Kinematic groundedEntity)
        {
            if (platforms)
                return CollideAt(new List<Kinematic>(ParentMap.NonActorKinematics), position, out groundedEntity) && groundedEntity is not InvisibleWall;
            else
                return CollideAt(wallJumpableKinematics, position, out groundedEntity) && groundedEntity is not InvisibleWall;
        }
        private bool CollisionCheck(Vector2 position, bool platforms)
            => CollisionCheck(position, platforms, out _); //TODO: deal with jumpthru not being detected as wall jumpable

        #endregion

        void Land()
        {
            ParticleType oldDust = Dust.Copy();
            Dust.LifeMax = 0.4f;
            Dust.SpeedMax = 10;
            Engine.CurrentMap.MiddlegroundSystem.Emit(Dust, 4, new Rectangle((Pos + new Vector2(0, AABBCollider.Height - 3)).ToPoint(), new Point(AABBCollider.Width, 3)), null, xMoving == 1 ? 0 : xMoving == 0 ? -90 : 180, Dust.Color);

            Dust.CopyFrom(oldDust);
        }

        public void Damage()
        {
            if (invincible || !CanDie || stateMachine.Is(States.Dead))
                return;

            Health--;
            OnDamage?.Invoke(Health);

            if (Health <= 0)
            {
                InstaDeath();
                return;
            }

            Platformer.GameCam.LightShake();
            stateMachine.Switch(States.Damaged);
            invincible = true;

            HitStop(0.5f, () =>
            {
                stateMachine.Switch(States.Ascending);
            });

            AddComponent(new Timer(invicibilityTime, null, () => invincible = false));
        }

        public override void Render()
        {
            Sprite.SpriteEffect = IsFlipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            if (!stateMachine.Is(States.Dead))
                Sprite.Color = Color.Lerp(Color.OrangeRed, Color.White, jetpackTime / maxJetpackTime);

            //Renderer components
            base.Render();
        }

        //Sweeps the player from top to bottom
        public void ShowWhiteBar(float progress)
        {
            const float top = 0.2f; //The player only fills the middle of its texture
            const float bottom = 0.8f;

            Sprite.PixelShader = DataManager.PixelShaders["WhiteBar"];
            Sprite.PixelShader.Parameters["barLocation"].SetValue(MathHelper.Lerp(top, bottom, Ease.CubeInAndOut(progress)));
        }

        public void HideWhiteBar()
            => Sprite.PixelShader = null;

        public void RefillJetpack()
            => jetpackTime = maxJetpackTime;

        public void LimitJetpackY(float coef, float time, Func<bool> stopLimitting)
        {
            AddComponent(new Timer(time, (timer) =>
            {
                if (stopLimitting())
                { timer.End(); return; }

                JetpackPowerCoef.Y = coef;
            },
            () =>
            JetpackPowerCoef.Y = 1));
        }

        public bool Is(States state)
            => stateMachine.Is(state);

        //A state switch only plays its animation on the next update, which would replace this one
        public void PlayOverState(string animation)
        {
            stateMachine.Switch(States.Idle);
            stateMachine.Update();
            Sprite.Play(animation);
        }

        public void HitStop(float time, Action OnEnd = null)
        {
            CanMove = false;
            AddComponent(new Timer(time, null, () =>
            {
                CanMove = true; OnEnd?.Invoke();
            }));
        }
    }
}
