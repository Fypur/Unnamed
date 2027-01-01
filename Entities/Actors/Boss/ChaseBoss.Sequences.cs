using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections;

namespace Unnamed
{
    public partial class ChaseBoss
    {
        public enum SequencesID { Lvl65, Lvl66, Lvl68, Lvl71Bottom, Lvl71Middle, Lvl71Top, JetpackStolen }

        private IEnumerator GetSequence(SequencesID sequenceID) => sequenceID switch
        {
            SequencesID.Lvl65 => Lvl65(),
            SequencesID.Lvl66 => Lvl66(),
            SequencesID.Lvl68 => Lvl68(),
            SequencesID.Lvl71Bottom => Lvl71Bottom(),
            SequencesID.Lvl71Middle => Lvl71Middle(),
            SequencesID.Lvl71Top => Lvl71Top(),
            SequencesID.JetpackStolen => JetpackStolen(),
            _ => throw new Exception("ChaseBoss sequence does not exist: " + sequenceID)
        };

        private IEnumerator Lvl65()
        {
            Vector2 aboveLevel = new Vector2(0, -100);

            Pos += aboveLevel;
            yield return Jump(0.7f, spinning: false, peakOffset: aboveLevel);
            yield return Wait(0.7f);
            yield return Jump(0.6f, spinning: false, peakOffset: new Vector2(0, -32));
            yield return Shoot(fromAngleDeg: 198, toAngleDeg: 360, bullets: 10, sweepGun: true);
        }

        private IEnumerator Lvl66()
        {
            Pos += new Vector2(0, 8);
            yield return Jump(0.4f);
            yield return Jump(0.4f);
            yield return Wait(0.3f);
            yield return Jump(0.4f);
            yield return Wait(0.2f);
            yield return Shoot(fromAngleDeg: -3.5f, toAngleDeg: -45, bullets: 13);
        }

        private IEnumerator Lvl68()
        {
            Pos += new Vector2(0, 8);
            yield return Jump(0.4f);
            yield return Wait(0.1f);
            yield return Jump(0.4f);
            yield return Wait(0.2f);
            yield return Jump(0.4f);
            yield return Wait(0.2f);
            yield return Jump(0.4f);
            yield return Shoot(fromAngleDeg: 183.5f, toAngleDeg: 225, bullets: 13);
        }

        private IEnumerator Lvl71Bottom()
        {
            yield return Jump(0.4f);
            yield return Wait(1);
            yield return Jump(0.4f);
            yield return Scream(times: 1, interval: 0.2f);
            yield return Shoot(fromAngleDeg: 125, toAngleDeg: 207.5f, bullets: 12);
        }

        private IEnumerator Lvl71Middle()
        {
            GetTarget<FallingPlatform>(0)?.Fall();
            yield return Jump(0.4f);

            SlowFireDown();

            AddComponent(new Timer(1, null, () => GetTarget<FallingPlatform>(1)?.Fall()));
            yield return Shoot(fromAngleDeg: 140, toAngleDeg: 212, bullets: 10);
            yield return MoveCamBlock(GetTarget<CameraBlock>(2), amount: new Vector2(0, -184), time: 2);

            RestoreFireSpeed();
            yield return Scream(times: 3, interval: 0.5f);
        }

        private IEnumerator Lvl71Top()
        {
            GetComponent<HurtBox>().Active = false;

            //The player keeps holding what they held, to be carried up to the top by the swing
            JumpThru top = GetTarget<JumpThru>(0);
            AddComponent(new Coroutine(HoldInput(7, () => top != null && player.Pos.Y + player.AABBCollider.Height <= top.Pos.Y)));

            yield return Jump(0.3f);
            yield return Wait(0.5f);
            yield return Jump(0.3f);
            yield return Wait(0.2f);
            yield return Jump(0.3f);
            yield return Wait(0.4f);
            yield return Jump(0.3f);
            yield return Wait(0.4f);
            yield return Jump(0.3f);
            yield return Wait(1);
            yield return Jump(1.5f);
            Explode();
        }

        private IEnumerator JetpackStolen()
        {
            Vector2 aboveLevel = new Vector2(0, -70);
            Vector2 outOfLevel = new Vector2(-100, -200);

            GetComponent<HurtBox>().Active = false;

            Pos += aboveLevel;
            yield return Jump(0.5f, peakOffset: aboveLevel);
            yield return Wait(1.5f);
            yield return Jump(0.2f);
            yield return Wait(1.5f);
            yield return Jump(0.5f, peakOffset: outOfLevel, landingOffset: outOfLevel); //It stays there until the level unloads, so its landing sound isn't cut
        }
    }
}
