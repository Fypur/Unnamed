using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Unnamed
{
    public class SwingingPoint : Solid, ISwinged
    {
        private static readonly Color outlineColor = new Color(Color.DeepSkyBlue, 45);
        public static List<ISwinged> SwingingPoints = new List<ISwinged>();

        private const int width = 8;
        private const int height = 8;

        private bool swinged;
        private PolygonPoint[] polygon;
        private Vector2 polygonMiddle;
        private Vector2 previousExactPos;

        public float MaxSwingDistance { get; set; }
        public SwingingPoint(Vector2 position, float maxSwingDistance) : base(position, new AABBCollider(Vector2.Zero, width, height), new Sprite(DataManager.Objects["swingingPoint"]))
        {
            Collider.Collidable = false;
            MaxSwingDistance = maxSwingDistance;
            previousExactPos = ExactPos;
        }

        public SwingingPoint(Vector2 position, float maxSwingDistance, Vector2[] positions, float[] timesBetweenPositions, bool goingForwards, Func<float, float> easeFunction = null)
            : this(position, maxSwingDistance)
        {
            if (positions.Length <= 0)
                return;

            AddComponent(new CycleMover(position, goingForwards, positions, timesBetweenPositions, easeFunction, out Vector2 p));
            ExactPos = p;
            previousExactPos = ExactPos;
        }

        public override void Awake()
        {
            base.Awake();

            SwingingPoints.Add(this);
            AddComponent(new CircleLight(AABBCollider.HalfSize, Math.Min(MaxSwingDistance, 100), new Color(Color.LightBlue, 50), new Color(Color.LightBlue, 0)));
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            SwingingPoints.Remove(this);
        }

        void ISwinged.OnSwing(Kinematic grappledEntity, Func<bool> isAtSwingEnd)
        {
            swinged = true;

            if (Parent is FallingPlatform falling)
                falling.Fall();
        }

        void ISwinged.OnStopSwing(Kinematic unGrappledEntity)
        {
            swinged = false;
        }

        public override void Update()
        {
            base.Update();

            if (!swinged)
            {
                previousExactPos = ExactPos;
                return;
            }

            List<Vector2> cornersToCheck = new List<Vector2>(GameState.CurrentGrid.GridCollider.Corners);

            RemoveGrapplingPoints();

            Player player = Platformer.Player;

            if (player.SwingPositions.Count > 1)
                cornersToCheck.Remove(player.SwingPositions[1]);

            AddGrapplingPoints(cornersToCheck, player.SwingPositions.Count > 1 ? player.SwingPositions[1] : player.MiddleExactPos);



            void AddGrapplingPoints(List<Vector2> cornersToCheck, Vector2 checkingFrom)
            {
                float angle = VectorHelper.GetAngle(checkingFrom - previousExactPos - AABBCollider.HalfSize, checkingFrom - ExactPos - AABBCollider.HalfSize);

                if (angle == 0)
                    return;

                float distanceFromPoint = Vector2.DistanceSquared(ExactPos + AABBCollider.HalfSize, checkingFrom);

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

                    float pointAngle = VectorHelper.GetAngle(checkingFrom - previousExactPos - AABBCollider.HalfSize, checkingFrom - corner);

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
                    player.SwingPositions.Insert(1, foundCorner);
                    player.SwingPositionsSign.Insert(1, -Math.Sign(angle));

                    nextCorners.Remove(foundCorner);

                    if (nextCorners.Count > 0)
                        AddGrapplingPoints(nextCorners, foundCorner);
                }
            }

            void RemoveGrapplingPoints()
            {
                Player player = Platformer.Player;


                for (int i = 1; i < player.SwingPositions.Count; i++)
                {
                    Vector2 prevPos = (i == player.SwingPositions.Count - 1) ? player.MiddleExactPos : player.SwingPositions[i + 1];
                    float grappleAngle = VectorHelper.GetAngle(prevPos - MiddleExactPos, prevPos - player.SwingPositions[i]);

                    if (Math.Sign(grappleAngle) == -player.SwingPositionsSign[i])
                    {
                        cornersToCheck.Remove(player.SwingPositions[i]);
                        player.SwingPositions.RemoveAt(i);
                        player.SwingPositionsSign.RemoveAt(i);
                    }
                    else
                        break;
                }
            }


            previousExactPos = ExactPos;
        }

        public override void Render()
        {
            GetComponent<CircleLight>().Visible = true;
            base.Render();

            //The player is on screen, so they can only be in reach when the perimeter is
            bool perimeterOnScreen = Collision.RectCircle(Engine.Cam.ViewBounds, MiddlePos, MaxSwingDistance);

            if (perimeterOnScreen && Platformer.Player != null && !swinged)
            {
                Vector2 playerMiddle = Platformer.Player.Pos + Platformer.Player.AABBCollider.HalfSize;
                if (Vector2.Distance(MiddleExactPos, playerMiddle) < MaxSwingDistance && !Raycast.FastRay(MiddleExactPos, playerMiddle, GameState.CurrentGrid.GridCollider).Hit)
                    Drawing.DrawDottedLine(MiddlePos, playerMiddle, outlineColor, 1, 4, 4);
            }

            if (perimeterOnScreen)
            {
                if (polygon == null || MiddlePos != polygonMiddle)
                {
                    polygon = Polygon.GetCircleVisibilityPolygon(MiddlePos, MaxSwingDistance, GameState.CurrentGrid.GridCollider);
                    polygonMiddle = MiddlePos;
                }

                Polygon.DrawCirclePolygon(polygon, MiddlePos, MaxSwingDistance, outlineColor, drawWallEdges: false);
            }

            if (Debug.DebugMode)
                Drawing.DrawCircleEdge(MiddleExactPos, MaxSwingDistance, 0.1f, new Color(Color.LightBlue, 120), 1);
        }
    }
}
