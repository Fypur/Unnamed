using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class ParticleSoundEmitter : Entity
    {
        public Guid Iid;
        public ParticleSoundEmitter(Vector2 position, ParticleType particleType, int amount, float? direction, Color color, Guid iid) : base(position)
        {
            AddComponent(new ParticleEmitter(Engine.CurrentMap.BackgroundSystem, particleType, Vector2.Zero, amount, direction, color));

            Iid = iid;
        }

        public override void Awake()
        {
            base.Awake();

            AddComponent(new Sound3D("Ambience/WaterLeak"));

            GameState.PersistentEntityIids.Add(Iid);
            GameState.KeepUntilLevelChange(this);
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            GameState.PersistentEntityIids.Remove(Iid);
        }
    }
}
