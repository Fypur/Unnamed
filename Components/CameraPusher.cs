using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    //Forced scrolling: the back of the screen can't go behind the pusher, as long as the camera stays in its bounds
    public class CameraPusher : Component
    {
        public readonly Vector2 Direction;
        private readonly Vector2 localPosition;

        //Distance of the pusher along its direction
        public float Line => Vector2.Dot(ParentEntity.Pos + localPosition, Direction);

        public CameraPusher(Vector2 localPosition, Vector2 direction)
        {
            this.localPosition = localPosition;
            Direction = direction;
        }

        public override void Added()
        {
            base.Added();
            Platformer.GameCam.CameraPushers.Add(this);
        }

        public override void Removed()
        {
            base.Removed();
            Platformer.GameCam.CameraPushers.Remove(this);
        }
    }
}
