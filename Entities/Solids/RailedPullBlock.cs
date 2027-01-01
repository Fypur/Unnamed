using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Unnamed
{
    public class RailedPullBlock : Solid, ISwinged
    {
        private const float amountMoved = 300;
        private const float gravity = 9.81f * 60; //The accelerations were tuned per frame at 60 fps
        public Vector2[] RailPositions;
        private Kinematic grappledEntity;
        private Func<bool> isAtSwingEnd;
        private float gravityScale;

        //Indicates the index of positions[] where the platform is inbetween
        private int currentPosIndex;

        public float MaxSwingDistance { get; set; }

        public RailedPullBlock(Vector2[] positions, float maxSwingDistance, int initialIndexPosition, int width, int height) : base(positions[initialIndexPosition], new AABBCollider(Vector2.Zero, width, height), new Sprite(Color.Beige))
        {
            RailPositions = positions;
            currentPosIndex = initialIndexPosition;
            MaxSwingDistance = maxSwingDistance;
            gravityScale = 1;

            AddComponent(new LineRenderer(RailPositions.ToList(), Drawing.PointTexture, 1, Color.BlueViolet, null, (line) => { line.Positions = RailPositions.ToList(); }));
        }

        public RailedPullBlock(Vector2[] positions, float maxSwingDistance, Vector2 initPos, int width, int height) : base(DetermineInitPos(initPos, positions, width, height, out int initialIndex), new AABBCollider(Vector2.Zero, width, height), new Sprite(Color.Beige))
        {
            RailPositions = positions;
            currentPosIndex = initialIndex;
            MaxSwingDistance = maxSwingDistance;
            gravityScale = 1;

            AddComponent(new LineRenderer(RailPositions.ToList(), Drawing.PointTexture, 1, Color.BlueViolet, null, (line) => { line.Positions = RailPositions.ToList(); }));
        }

        public override void Update()
        {
            base.Update();

            if (MiddleExactPos == RailPositions[0] || MiddleExactPos == RailPositions[RailPositions.Length - 1])
                Velocity = Vector2.Zero;

            Velocity.Y += gravity * gravityScale * Engine.Deltatime;

            if (grappledEntity == null || grappledEntity.CollideAt(this, grappledEntity.ExactPos + new Vector2(0, 1)))
            { }
            else
            {
                if (isAtSwingEnd())
                {
                    Vector2 testPos = grappledEntity.MiddleExactPos;
                    if (grappledEntity is Actor a)
                        testPos += a.Velocity * Engine.Deltatime;

                    Velocity += (grappledEntity.MiddleExactPos - MiddleExactPos) * 60 * Engine.Deltatime;



                    //TODO: Rework this to make it more smooth
                }
            }


            foreach (Vector2 velocity in SplitVelocity(Velocity * Engine.Deltatime, MiddleExactPos))
            {
                Move(velocity);
            }
        }

        private List<Vector2> SplitVelocity(Vector2 splittedVelocity, Vector2 from)
        {
            Vector2 old = splittedVelocity;
            splittedVelocity = VectorHelper.ClosestOnSegment(from + splittedVelocity, RailPositions[currentPosIndex], RailPositions[currentPosIndex + 1]) - from;

            List<Vector2> list = new();

            if (currentPosIndex != 0 && from == RailPositions[currentPosIndex])
            {
                Vector2 other = VectorHelper.ClosestOnSegment(from + old, RailPositions[currentPosIndex - 1], RailPositions[currentPosIndex]) - from;

                if ((splittedVelocity == Vector2.Zero || other.LengthSquared() > splittedVelocity.LengthSquared()) && other != Vector2.Zero)
                {
                    splittedVelocity = other;
                    currentPosIndex--;
                }
            }
            else if (currentPosIndex != RailPositions.Length - 2 && from == RailPositions[currentPosIndex + 1])
            {
                Vector2 other = VectorHelper.ClosestOnSegment(from + old, RailPositions[currentPosIndex + 1], RailPositions[currentPosIndex + 2]) - from;

                if ((splittedVelocity == Vector2.Zero || other.LengthSquared() > splittedVelocity.LengthSquared()) && other != Vector2.Zero)
                {
                    splittedVelocity = other;
                    currentPosIndex++;
                }
            }

            if (splittedVelocity != Vector2.Zero)
            {
                list.Add(splittedVelocity);
                if (from + splittedVelocity == RailPositions[currentPosIndex])
                    list.AddRange(SplitVelocity(splittedVelocity, RailPositions[currentPosIndex]));
                else if (from + splittedVelocity == RailPositions[currentPosIndex + 1])
                    list.AddRange(SplitVelocity(splittedVelocity, RailPositions[currentPosIndex + 1]));
            }

            return list;
        }

        private static Vector2 DetermineInitPos(Vector2 position, Vector2[] railPositions, int width, int height, out int currentIndex)
        {
            position += new Vector2(width / 2, height / 2);
            currentIndex = -1;
            float minDistance = float.PositiveInfinity;
            Vector2 EndPos = position;
            for (int i = 0; i < railPositions.Length - 1; i++)
            {
                Vector2 possiblePos = VectorHelper.ClosestOnSegment(position, railPositions[i], railPositions[i + 1]);
                float distance = Vector2.Distance(possiblePos, position);
                if (distance < minDistance)
                {
                    EndPos = possiblePos;
                    currentIndex = i;
                    minDistance = distance;
                }
            }

            return EndPos - new Vector2(width / 2, height / 2);
        }

        public override void Awake()
        {
            base.Awake();
            SwingingPoint.SwingingPoints.Add(this);
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            SwingingPoint.SwingingPoints.Remove(this);
        }

        void ISwinged.OnSwing(Kinematic grappledEntity, Func<bool> atSwingEnd)
        {
            this.grappledEntity = grappledEntity;
            isAtSwingEnd = atSwingEnd;
        }

        void ISwinged.OnStopSwing(Kinematic unGrappledEntity)
        {
            if (grappledEntity == unGrappledEntity)
                grappledEntity = null;
        }
    }
}
