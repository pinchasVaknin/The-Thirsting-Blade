using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-lessoncheck folder": Ren comes back to the hunter, pays, learns to hold his breath and hits the straw three times. FAILED must be 0 in lesson.txt. Without a folder he stands on the way to the hut with bow and money, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)]
    public sealed class LessonWatch : Watching
    {
        [SerializeField] private RenArcher archer;
        [SerializeField] private BearAttack bear;
        [SerializeField] private BowLessons lessons;

        private BowLesson Lesson => lessons.Lesson;

        protected override string Called => "-lessoncheck";
        protected override string Report => "lesson.txt";

        protected override void Begins(bool played)
        {
            Vector3 at = new Vector3(52f, 60f, 1078f);
            Quaternion way = Quaternion.LookRotation(new Vector3(CedarRoad.Hunter.X - at.x, 0f, CedarRoad.Hunter.Z - at.z));
            player.transform.SetPositionAndRotation(at, way);
            FindFirstObjectByType<GameSession>().WakeAt(at, way);
        }

        protected override void Played() => StartCoroutine(Has(40));
        private IEnumerator Has(int coins) { while (!streamer.Ready) yield return null; player.Pack.TakeBow(20); player.Pack.TakeCoins(coins); player.Pack.Takes(Goods.HunterKnife); }

        private IEnumerator Until(Func<bool> there, float most) { for (float t = 0f; !there() && t < most; t += Time.unscaledDeltaTime) yield return null; }

        private IEnumerator Talks(float most)
        {
            for (float t = 0f, next = 0f; bear.Hunter.HasMuchToSay && t < most; t += Time.deltaTime)
            {
                if ((next -= Time.deltaTime) <= 0f) { player.AskToTalk(); next = 1f; }
                yield return null;
            }
            yield return Until(() => !talk.Busy, 8f);
        }

        private void Turn(Vector3 place)
        {
            Vector3 to = place - Camera.main.transform.position;
            cameraRig.LookAlong(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg);
        }

        private IEnumerator Looks(Vector3 place, float seconds, PlayerIntent keys, Func<bool> until = null)
        {
            for (float t = 0f; t < seconds && (until == null || !until()); t += Time.unscaledDeltaTime) { Next = keys; Turn(place); yield return null; }
            Next = default;
        }

        protected override IEnumerator Watch()
        {
            yield return Has(10);
            yield return Until(() => bear.MayTeach, 30f);
            if (!Check(bear.MayTeach, "the hunter is at his hut")) yield break;
            VillagerMind him = bear.Hunter;
            Vector3 before = him.transform.position + him.transform.forward * 1.9f;
            Put(before, him.transform.position);
            yield return Pass(1f);
            Check(him.HasMuchToSay, "he has something to say");
            Snap("the_hunter_and_his_vest", him.transform.position + him.transform.rotation * new Vector3(.9f, 1.3f, 1.9f), him.transform.position + Vector3.up * .9f, 42f);
            yield return Talks(60f);
            yield return Pass(.4f);
            Check(Lesson.Stage == LessonOfTheBow.Asks && talk.Aside != BowLesson.PayCoins && talk.Aside != BowLesson.PayPelt, $"ten mon are not enough: {talk.Aside} / {hud.Held}");
            player.Pack.TakeCoins(20);
            yield return Until(() => talk.Aside == BowLesson.PayCoins, 3f);
            Check(talk.Aside == BowLesson.PayCoins, "he can pay: " + talk.Aside);
            player.AskToTalk();
            yield return Pass(.6f);
            Check(player.Pack.Coins == 5, $"it costs him {BowLesson.Price}: {player.Pack.Coins} left");
            yield return Talks(60f);
            yield return Until(() => lessons.Straw != null, 3f);
            if (!Check(Lesson.Stage == LessonOfTheBow.Breathes && lessons.Straw != null, $"he may try it: {Lesson.Stage}")) yield break;
            Vector3 mark = lessons.Middle;
            Vector3 stand = Vector3.MoveTowards(him.transform.position, lessons.Straw.position, 3.2f);
            Put(stand, mark);
            yield return Pass(.5f);
            Say($"he stands {Vector3.Distance(stand, mark):0.0} m before the straw");
            Snap("the_straw", mark + lessons.Straw.forward * -3f + Vector3.up * .4f, mark, 50f);
            yield return Press(new PlayerIntent { Bow = true });
            yield return Until(() => archer.InHand, 5f);
            var draws = new PlayerIntent { Grip = true };
            var holds = new PlayerIntent { Grip = true, Run = true };
            float wide = Camera.main.fieldOfView, slowest = 1f;
            yield return Looks(mark, Drawing.Nocks + Drawing.Draws + .4f, draws);
            Shoot("drawn");
            yield return Looks(mark, 2.2f, holds, () => { slowest = Mathf.Min(slowest, Time.timeScale); return Lesson.Stage == LessonOfTheBow.Shoots; });
            Shoot("breath_held");
            Check(Lesson.Stage == LessonOfTheBow.Shoots && slowest <= HeldBreath.Pace + .01f, $"time runs at {slowest:0.00}");
            Check(Camera.main.fieldOfView < wide - 12f, $"the straw comes nearer: {wide:0} to {Camera.main.fieldOfView:0} degrees");
            yield return Looks(mark, 7f, holds, () => !archer.Breath.Holds);
            Check(!archer.Breath.Holds && archer.Breath.Left <= 0.01f, "the breath ends by itself");
            yield return Looks(mark, .5f, draws);
            yield return Press(new PlayerIntent { Feint = true });
            yield return Pass(1f);
            // One shot without it does not count.
            yield return Shot(mark, false);
            Check(Lesson.Hit == 0, "without the breath it does not count");
            for (int i = 0; i < 5 && Lesson.Stage == LessonOfTheBow.Shoots; i++)
            {
                yield return Until(() => archer.Breath.Left >= .9f, 7f);
                yield return Shot(mark, true);
                Say($"hit {Lesson.Hit}, {Vector3.Distance(archer.Last.transform.position, mark):0.00} m from the middle");
                if (i == 0) Snap("in_the_straw", mark + lessons.Straw.forward * -2.2f + Vector3.up * .2f, mark, 45f);
            }
            Check(Lesson.Stage == LessonOfTheBow.Learned && Saved.Breath, $"three hits and he can do it: {Lesson.Hit}");
            yield return Pass(.6f);
            Shoot("learned");
        }

        private IEnumerator Shot(Vector3 mark, bool held)
        {
            bool landed = false;
            void Lands(Combatant who, bool aside) => landed = true;
            Arrow.Ended += Lands;
            var keys = new PlayerIntent { Grip = true };
            yield return Looks(mark, Drawing.Nocks + Drawing.Draws + .4f, keys);
            if (held) { keys.Run = true; yield return Looks(mark, .8f, keys); }
            for (float t = 0f; !landed && t < 5f; t += Time.unscaledDeltaTime) { Next = new PlayerIntent { Run = held && t < .1f }; Turn(mark); yield return null; }
            Next = default;
            Arrow.Ended -= Lands;
            yield return Pass(.6f);
        }
    }
}
