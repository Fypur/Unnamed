using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class ChaseBossTrigger : PlayerTrigger
    {
        private readonly ChaseBoss.SequencesID sequenceID;
        private readonly Vector2[] path;
        private readonly Entity[] targets;
        private bool triggered;

        public ChaseBossTrigger(Vector2 position, Vector2 size, ChaseBoss.SequencesID sequenceID, Vector2[] path, Entity[] targets) : base(position, size, null)
        {
            this.sequenceID = sequenceID;
            this.path = path;
            this.targets = targets;
        }

        public override void OnTriggerEnter(Player player)
        {
            base.OnTriggerEnter(player);

            if (triggered)
                return;

            triggered = true;

            Engine.CurrentMap.Data.GetEntity<ChaseBoss>()?.SelfDestroy();

            Entity boss = Engine.CurrentMap.Instantiate(new ChaseBoss(sequenceID, path, targets));
            GameState.CurrentLevel.DestroyOnUnload(boss);
        }
    }
}
