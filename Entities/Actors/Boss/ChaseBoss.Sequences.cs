using System;
using System.Collections;

namespace Unnamed
{
    public partial class ChaseBoss
    {
        public enum SequencesID { Lvl68 }

        private IEnumerator GetSequence(SequencesID sequenceID) => sequenceID switch
        {
            SequencesID.Lvl68 => Lvl68(),
            _ => throw new Exception("ChaseBoss sequence does not exist: " + sequenceID)
        };

        private IEnumerator Lvl68()
        {
            yield return Jump(0.4f);
            yield return Wait(0.1f);
            yield return Jump(0.4f);
            yield return Wait(0.2f);
            yield return Jump(0.4f);
            yield return Wait(0.2f);
            yield return Jump(0.4f);
            yield return Shoot(fromAngleDeg: 183.5f, toAngleDeg: 225, bullets: 13);
        }
    }
}
