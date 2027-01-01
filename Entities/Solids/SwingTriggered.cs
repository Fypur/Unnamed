using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class SwingTriggered : SwingingPoint, ISwinged
    {
        private readonly float maxSpeed = 100;
        private readonly float acceleration = 10;
        private readonly float friction = 0.1f;
        private const float fallShakeTime = 0.4f;
        private const float fallGravityScale = 0.7f;
        private const float gravity = 9.81f * 60; //The accelerations and friction were tuned per frame at 60 fps

        public enum SpeedTypes { Slow, Normal, Fast, VeryFast }

        public Vector2[] Positions;
        public bool Attached = true;

        public float GravityScale;
        private int currentPosIndex;
        private bool movingForwards = true;
        private Vector2 normalizedDir;
        private Vector2 nextPos;
        private bool isMoving;
        private bool looped;

        public SwingTriggered(Vector2[] positions, float maxSwingDistance, Vector2 initPos, int width, int height, SpeedTypes type) : base(DetermineInitPos(initPos, positions, out int initIndex), maxSwingDistance)
        {
            Sprite.Texture = DataManager.Objects["swingTriggered"];

            Positions = positions;
            Collider.Collidable = false;
            Velocity = Vector2.Zero;
            if (Positions[0] == Positions[Positions.Length - 1])
                looped = true;

            currentPosIndex = initIndex;
            MaxSwingDistance = maxSwingDistance;

            switch (type)
            {
                case SpeedTypes.Slow:
                    maxSpeed = 30;
                    acceleration = 5;
                    break;
                case SpeedTypes.Normal:
                    maxSpeed = 100;
                    acceleration = 20;
                    break;
                case SpeedTypes.Fast:
                    maxSpeed = 150;
                    acceleration = 20;
                    break;
                case SpeedTypes.VeryFast:
                    maxSpeed = 200;
                    acceleration = 50;
                    break;
            }
        }

        void ISwinged.OnSwing(Kinematic grappledEntity, Func<bool> isAtSwingEnd)
        {
            if (grappledEntity is Player player)
            {
                isMoving = true;
                Trigger();
            }
        }

        void ISwinged.OnStopSwing(Kinematic unGrappledEntity)
            => isMoving = false;

        public void Fall()
        {
            AddComponent(new SpriteShaker(fallShakeTime, 4, Sprite));
            AddComponent(new Timer(fallShakeTime, null, () =>
            {
                GravityScale = fallGravityScale;
                Attached = false;
            }));
        }

        public void Trigger()
        {
            if (looped && currentPosIndex == Positions.Length - 1)
                currentPosIndex = 0;

            if (currentPosIndex == Positions.Length - 1)
                movingForwards = false;
            else if (currentPosIndex == 0)
                movingForwards = true;

            if (movingForwards)
                nextPos = Positions[currentPosIndex + 1];
            else
                nextPos = Positions[currentPosIndex - 1];

            normalizedDir = Vector2.Normalize(nextPos - ExactPos);
        }

        public override void Update()
        {
            base.Update();

            if (Attached)
            {
                if (isMoving)
                    Velocity += normalizedDir * acceleration * 60 * Engine.Deltatime;

                Velocity *= (float)Math.Pow(1 - friction, 60 * Engine.Deltatime);
                Velocity = Vector2.Clamp(Velocity, -new Vector2(maxSpeed), new Vector2(maxSpeed));
                if (Engine.Deltatime != 0)
                    Velocity = (VectorHelper.ClosestOnSegment(ExactPos + Velocity * Engine.Deltatime, Positions[currentPosIndex], nextPos) - ExactPos) / Engine.Deltatime;

                if (Vector2.DistanceSquared(ExactPos + Velocity * Engine.Deltatime, nextPos) < 2)
                {
                    Velocity = Vector2.Zero;

                    if (movingForwards)
                        currentPosIndex++;
                    else
                        currentPosIndex--;

                    Trigger();
                }
            }

            Velocity.Y += gravity * GravityScale * Engine.Deltatime;

            Move(Velocity * Engine.Deltatime);
        }

        private static Vector2 DetermineInitPos(Vector2 position, Vector2[] positions, out int index)
        {
            Vector2 initPos = Vector2.Zero;
            float distance = float.MaxValue;
            index = 0;

            for (int i = 0; i < positions.Length; i++)
            {
                float d = Vector2.DistanceSquared(position, positions[i]);
                if (d < distance)
                {
                    initPos = positions[i];
                    distance = d;
                    index = i;
                }
            }

            return initPos;
        }

        public override void Render()
        {
            base.Render();

            for (int i = 0; i < Positions.Length - 1; i++)
            {
                Drawing.DrawDottedLine(Positions[i] + AABBCollider.HalfSize, Positions[i + 1] + AABBCollider.HalfSize, new Color(Color.GreenYellow, 100), 1, 4, 4);
            }
        }
    }
}
