using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class CameraZoom : PlayerTrigger
    {
        public int TargetCamWidth;
        public float ZoomTime;
        private readonly int levelCamWidth;

        public CameraZoom(Vector2 position, int width, int height, int targetCamWidth, int levelCamWidth, float zoomTime) : base(position, width, height, null)
        {
            TargetCamWidth = targetCamWidth;
            this.levelCamWidth = levelCamWidth;
            ZoomTime = zoomTime;
        }

        public override void OnTriggerEnter(Player player)
        {
            base.OnTriggerEnter(player);

            KillAllCameraZoomTimers();

            float initWidth = Platformer.GameCam.Width;

            AddComponent(new Timer(ZoomTime,
                (timer) => Zoom((int)MathHelper.Lerp(initWidth, TargetCamWidth, Ease.CubeInAndOut(Ease.Reverse(timer.Value / timer.MaxValue)))),
                () => Zoom(TargetCamWidth)));
        }

        public override void OnTriggerExit(Player player)
        {
            base.OnTriggerExit(player);

            KillAllCameraZoomTimers();

            int initWidth = Platformer.GameCam.Width;

            AddComponent(new Timer(ZoomTime,
                (timer) => Zoom((int)MathHelper.Lerp(initWidth, levelCamWidth, Ease.CubeInAndOut(Ease.Reverse(timer.Value / timer.MaxValue)))),
                () => Zoom(levelCamWidth)));
        }

        private void Zoom(int camWidth)
        {
            int camHeight = (int)(9 * (float)camWidth / 16);
            Platformer.GameCam.Pos += new Vector2(Platformer.GameCam.Width - camWidth, Platformer.GameCam.Height - camHeight) / 2;
            Platformer.GameCam.Size = new Vector2(camWidth, camHeight);
        }

        private void KillAllCameraZoomTimers()
        {
            foreach (CameraZoom camZoom in Engine.CurrentMap.Data.GetEntities<CameraZoom>())
                camZoom.RemoveAllComponentsOfType<Timer>();
        }
    }
}
