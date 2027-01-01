using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class TriggeredDecal : Tile
    {
        public enum Types { StreetLight, FallingMachine }

        private Types type;
        private Rectangle triggerBounds;
        private Guid iid;
        private CallbackTrigger trigger;

        public TriggeredDecal(Vector2 position, int width, int height, Types type, Rectangle triggerBounds, Guid iid)
            : base(position, width, height, new Sprite())
        {
            this.type = type;
            this.triggerBounds = triggerBounds;
            this.iid = iid;

            Layer = -1;
            Sprite.Add(AnimData.All[type.ToString()]);
        }

        public override void Awake()
        {
            base.Awake();

            if (GameState.TriggeredDecalIids.Contains(iid))
            {
                Sprite.Play(type == Types.FallingMachine ? "fallen" : "off");
                return;
            }

            trigger = new CallbackTrigger(triggerBounds.Location.ToVector2(), triggerBounds.Size.ToVector2(), (player) => OnTriggered());
            Engine.CurrentMap.Instantiate(trigger);
        }

        private void OnTriggered()
        {
            GameState.TriggeredDecalIids.Add(iid);

            switch (type)
            {
                case Types.StreetLight:
                    Sprite.Play("blink");
                    break;
                case Types.FallingMachine:
                    Sprite.Play("falling");
                    AddComponent(new Sound3D("SFX/MetalBox/FallThenImpact", autoRemove: true));
                    break;
            }

            trigger.SelfDestroy();
        }

        public override void OnDestroy()
        {
            base.OnDestroy();

            if (trigger != null)
                Engine.CurrentMap.Destroy(trigger);
        }
    }
}
