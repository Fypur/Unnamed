using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Unnamed
{
    public class GameCamera : Actor
    {
        private Camera camera;

        public int ViewportWidth;
        public int ViewportHeight;

        public int Width;
        public int Height;
        public Vector2 UnboundedOffset;
        public Vector2 BoundedOffset;
        public bool Locked;

        public Vector2 PreviousPos;

        public Rectangle Bounds;
        public Rectangle StrictFollowBounds => new Rectangle(new Point(-Width / 2, -Height / 4), new Point(Width, Height / 2));

        public List<Solid> CameraSolids = new List<Solid>();
        public List<CameraPusher> CameraPushers = new List<CameraPusher>();

        private bool moving;

        public Matrix ViewMatrix => camera.ViewMatrix;
        public Matrix InverseViewMatrix => camera.InverseViewMatrix;

        private AABBCollider aabbCollider => (AABBCollider)this.Collider;

        public Vector2 Size
        {
            get => new Vector2(Width, Height);
            set { Width = (int)value.X; Height = (int)value.Y; }
        }
        public Vector2 HalfSize => new Vector2(Width / 2, Height / 2);


        public GameCamera(Vector2 pos, int viewportWidth, int viewportHeight) : base(pos, new AABBCollider(Vector2.Zero, viewportWidth, viewportHeight), null)
        {
            ViewportWidth = viewportWidth;
            ViewportHeight = viewportHeight;
            Width = viewportWidth;
            Height = viewportHeight;

            camera = new Camera(pos, 0f, Vector2.One, Width, Height);
            Engine.Cam = camera;
        }

        public override void LateUpdate()
        {
            base.LateUpdate();

            PreviousPos = Pos;

            aabbCollider.Width = Width;
            aabbCollider.Height = Height;
            aabbCollider.LocalPos = -Size / 2;

            camera.ViewportWidth = Width;
            camera.ViewportHeight = Height;

            if (Platformer.Player != null && !Locked && !moving)
                Follow(4, 4, StrictFollowBounds);

            //Transitions remove the bounds, so the camera would jump to any pusher that is on screen
            if (!GameState.ChangingLevel)
                ApplyPushers();

            Vector2 shake = GetComponent<Shaker>()?.Offset ?? Vector2.Zero;
            camera.Pos = InBoundsPos(Pos) + UnboundedOffset + shake;
        }

        public void LightShake()
            => Shake(0.2f, 1);

        public void Shake(float time, float intensity)
        {
            Shaker shaker = GetComponent<Shaker>();
            if (shaker == null || time > shaker.Time || intensity > shaker.Intensity)
            {
                if (shaker != null)
                    RemoveComponent(shaker);
                AddComponent(new Shaker(time, intensity));
            }
        }

        public void Follow(float xSmooth, float ySmooth, Rectangle strictFollowBounds)
        {
            Vector2 amount = FollowedPos(xSmooth, ySmooth, strictFollowBounds, Bounds) - ExactPos;
            Vector2 previous = ExactPos;

            MoveX(amount.X, new List<Kinematic>(CameraSolids), null);
            MoveY(amount.Y, new List<Kinematic>(CameraSolids), null);
        }


        public Vector2 FollowedPos(float xSmooth, float ySmooth, Rectangle strictFollowBounds, Rectangle bounds)
        {
            Player player = Platformer.Player;

            strictFollowBounds.Location += ExactPos.ToPoint();
            Vector2 inBoundsActorPos = InBoundsPos(InBoundsPos(player.MiddlePos, bounds) + BoundedOffset, bounds);

            if (Vector2.DistanceSquared(ExactPos, inBoundsActorPos) < 1)
                return inBoundsActorPos;

            return new Vector2(
                MathHelper.Lerp(ExactPos.X, inBoundsActorPos.X, Engine.Deltatime * xSmooth),
                MathHelper.Lerp(ExactPos.Y, inBoundsActorPos.Y,
                    Engine.Deltatime * ySmooth * (strictFollowBounds.Contains(player.MiddlePos) ? 1 : 2.5f)));
        }

        //Not using Pos, as its rounding would make what follows the edge go faster
        public float GetBackEdge(Vector2 direction)
            => GetBackEdge(InBoundsPos(ExactPos), direction);

        private float GetBackEdge(Vector2 position, Vector2 direction)
            => Vector2.Dot(position, direction) - Math.Abs(Vector2.Dot(HalfSize, direction));

        private void ApplyPushers()
        {
            foreach (CameraPusher pusher in CameraPushers)
            {
                float behind = pusher.Line - GetBackEdge(ExactPos, pusher.Direction);
                if (behind <= 0)
                    continue;

                Vector2 pushedPos = InBoundsPos(ExactPos + pusher.Direction * behind);
                float amount = Vector2.Dot(pushedPos - ExactPos, pusher.Direction);
                if (amount > 0)
                    Move(pusher.Direction * amount); //Still stopped by CameraBlocks
            }
        }

        public void RemoveBoundaries()
            => Bounds = Rectangle.Empty;

        public void SetBoundaries(Vector2 position, Vector2 size)
            => Bounds = new Rectangle(position.ToPoint(), size.ToPoint());

        public Vector2 InBoundsPos(Vector2 position)
            => InBoundsPos(position, Bounds);

        public Vector2 InBoundsPos(Vector2 position, Rectangle bounds)
        {
            if (bounds == Rectangle.Empty || BoundsContainWholeCameraAtPosition(position, bounds))
                return position;

            float InBoundsPosAlongAxis(float x, float width, float boundsX, float boundsWidth)
            {
                if (x - width / 2 > boundsX && x + width / 2 < boundsX + boundsWidth)
                    return x;

                float correctedX = x - width / 2;

                if (correctedX < boundsX)
                    correctedX = boundsX;
                else if (correctedX + width > boundsX + boundsWidth)
                    correctedX = boundsX + boundsWidth - width;

                correctedX += width / 2;

                return correctedX;
            }

            return new Vector2(InBoundsPosAlongAxis(position.X, Width, bounds.X, bounds.Width), InBoundsPosAlongAxis(position.Y, Height, bounds.Y, bounds.Height)); ;
        }

        private bool BoundsContainWholeCameraAtPosition(Vector2 position, Rectangle bounds)
            => bounds.Contains(position - HalfSize) && bounds.Contains(position + HalfSize);

        public override Vector2 Move(Vector2 moveAmount)
        {
            List<Kinematic> kCameraSolids = new List<Kinematic>(CameraSolids);
            float xMoved = MoveX(moveAmount.X, kCameraSolids, null);
            float yMoved = MoveY(moveAmount.Y, kCameraSolids, null);
            return new Vector2(xMoved, yMoved);
        }

        public void Move(Vector2 offset, float time, Func<float, float> easingFunction = null, Func<bool> stop = null)
        {
            Vector2 initPos = Pos;
            Vector2 newPos = Pos + offset;

            moving = true;
            AddComponent(new Timer(time, (t) =>
            {
                if (stop != null && stop.Invoke())
                {
                    moving = false;
                    RemoveComponent(t);
                    return;
                }

                Pos = Vector2.Lerp(initPos, newPos, (easingFunction ?? Ease.None).Invoke(Ease.Reverse(t.Value / t.MaxValue)));

            },

                () =>
                {
                    Pos = newPos;
                    moving = false;
                }));
        }
    }
}
