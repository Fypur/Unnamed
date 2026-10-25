using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class CameraOffset : PlayerTrigger
    {

        public Vector2 Offset;
        public CameraOffset(Vector2 position, int width, int height, Vector2 offset) : base(position, width, height, null)
        {
            Offset = offset;
            Collider.DebugColor = Color.GreenYellow;
        }

        public override void OnTriggerEnter(Player player)
        {
            base.OnTriggerEnter(player);
            Platformer.GameCam.BoundedOffset += Offset;
        }

        public override void OnTriggerExit(Player player)
        {
            base.OnTriggerExit(player);
            Platformer.GameCam.BoundedOffset -= Offset;
        }
    }
}
