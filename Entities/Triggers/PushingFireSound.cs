using Fiourp;
using Microsoft.Xna.Framework;
using System.Linq;

namespace Unnamed
{
    public class PushingFireSound : Entity
    {
        public PushingFireSound() : base(Vector2.Zero) { }

        public override void Awake()
        {
            base.Awake();
            AddComponent(new Sound3D("SFX/Fire/PushingFire"));
        }

        public override void Update()
        {
            base.Update();

            if (!Engine.CurrentMap.Data.GetEntities<PushingFire>().Any((fire) => fire.Active))
                SelfDestroy();
        }
    }
}
