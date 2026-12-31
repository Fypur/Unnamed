using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class CameraLock : PlayerTrigger
    {
        public CameraLock(Rectangle triggerRect) : base(triggerRect, Sprite.None)
        {
            Collider.DebugColor = Color.RosyBrown;
        }

        public CameraLock(Vector2 position, Vector2 size) : base(position, size, Sprite.None)
        {
            Collider.DebugColor = Color.RosyBrown;
        }

        public CameraLock(Vector2 position, int width, int height) : base(position, width, height, Sprite.None)
        {
            Collider.DebugColor = Color.RosyBrown;
        }

        public override void OnTriggerStay(Player player)
        {
            GameCamera cam = Platformer.GameCam;
            Rectangle strictFollowBounds = new Rectangle(-cam.Width * 2 / 3, -cam.Height / 3, cam.Width * 4 / 3, cam.Height * 2 / 3);

            cam.Locked = true;
            cam.Pos = cam.FollowedPos(4.5f, 4.5f, strictFollowBounds, Collider.Bounds);
        }

        public override void OnTriggerExit(Player player)
        {
            base.OnTriggerExit(player);

            Platformer.GameCam.Locked = false;
        }
    }
}
