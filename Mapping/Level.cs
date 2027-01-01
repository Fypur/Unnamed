using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Unnamed
{
    public class Level
    {
        public readonly Guid Iid;
        public readonly string Identifier;
        public Vector2 Pos;
        public Vector2 Size;
        public Vector2? PlayerSpawn;
        public List<Entity> EntityData;

        public Level(Guid iid, string identifier, Vector2 position, Vector2 size, List<Entity> entityData, Vector2? playerSpawn = null)
        {
            Iid = iid;
            Identifier = identifier;
            PlayerSpawn = playerSpawn;
            EntityData = entityData;
            Pos = position;
            Size = size;

            if (EntityData == null)
                EntityData = new List<Entity>();
        }

        public void Load()
        {
            foreach (Entity entity in EntityData)
                Engine.CurrentMap.Instantiate(entity);

        }

        public void Unload()
        {
            for (int i = EntityData.Count - 1; i >= 0; i--)
                Engine.CurrentMap.Destroy(EntityData[i]);
        }

        public void DestroyOnUnload(Entity entity)
        {
            if (!EntityData.Contains(entity))
                EntityData.Add(entity);
        }

        public void DontDestroyOnUnload(Entity entity)
        {
            if (EntityData.Contains(entity))
                EntityData.Remove(entity);
        }
    }
}
