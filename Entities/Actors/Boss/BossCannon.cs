using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class BossCannon : Component
    {
        private const float armLength = 12;

        private static readonly Vector2 shoulderOffset = new Vector2(-6, -4); //From the center of the boss
        private static readonly Vector2 muzzleOffset = new Vector2(21, 3);

        public Vector2 MuzzlePos { get; private set; }

        private readonly float armDirection;
        private Kinematic boss;
        private Sprite upperArm;
        private Sprite foreArm;
        private Sprite gun;

        public Color Color
        {
            set
            {
                upperArm.Color = value;
                foreArm.Color = value;
                gun.Color = value;
            }
        }

        public BossCannon(float armDirection = -MathHelper.PiOver2)
        {
            this.armDirection = armDirection;
            upperArm = new Sprite(DataManager.Textures["Boss/arm"]);
            upperArm.Origin = Vector2.UnitY;
            foreArm = upperArm.Copy();
            gun = new Sprite(DataManager.Textures["Boss/gunArm"]);
        }

        public override void Added()
        {
            base.Added();

            boss = (Kinematic)ParentEntity;
            boss.AddComponent(upperArm);
            boss.AddComponent(foreArm);
            boss.AddComponent(gun);
        }

        public void Aim(Vector2 target, float jitter = 1)
        {
            float upperArmTarget = boss.Rotation + armDirection + Rand.NextFloat(-1, 1) * MathHelper.PiOver4;
            float foreArmTarget = Rand.NextFloat(0, MathHelper.TwoPi);

            upperArm.Rotation = LerpAngle(upperArm.Rotation, upperArmTarget, 0.05f * jitter);
            foreArm.Rotation = LerpAngle(foreArm.Rotation + 0.01f * jitter, foreArmTarget, 0.02f * jitter);
            gun.Rotation = (target - boss.MiddlePos).ToAngleRad();

            upperArm.Offset = boss.MiddlePos - boss.Pos + VectorHelper.Rotate(shoulderOffset, boss.Rotation);
            foreArm.Offset = upperArm.Offset + VectorHelper.AngleToVectorRad(upperArm.Rotation) * armLength;
            gun.Offset = foreArm.Offset + VectorHelper.AngleToVectorRad(foreArm.Rotation) * armLength;

            MuzzlePos = boss.Pos + gun.Offset + VectorHelper.Rotate(muzzleOffset, gun.Rotation);
        }

        private static float LerpAngle(float from, float to, float amount)
            => from + MathHelper.WrapAngle(to - from) * amount;
    }
}
