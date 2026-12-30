using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class RidingTests
    {
        private const float Dt = 1f / 60f;
        private static readonly HorsePaces Paces = new HorsePaces();

        private static float Ride(Reins reins, float ahead, bool run, float seconds, float now = 0f)
        {
            for (float t = 0f; t < seconds; t += Dt) reins.Tick(ahead, 0f, run, now, Paces, Dt);
            return reins.Speed;
        }

        [Test]
        public void ARider_GetsWhatTheKeysSay()
        {
            var reins = new Reins();
            Assert.That(Ride(reins, 1f, false, .5f), Is.EqualTo(Paces.walk));
            Assert.That(Ride(reins, 1f, false, Reins.WalksFor), Is.EqualTo(Paces.trot), "it goes on into a trot");
            Assert.That(Ride(reins, 1f, true, .1f), Is.EqualTo(Paces.gallop));
            Assert.That(Ride(reins, 1f, false, .1f, Paces.gallop), Is.EqualTo(Paces.trot), "from a gallop it does not fall into a walk");
            Assert.That(Ride(reins, 0f, true, .1f, 5f), Is.Zero);
            Assert.That(reins.PullsUp, Is.False);
            Ride(reins, -1f, false, .1f, 5f);
            Assert.That(reins.Speed == 0f && reins.PullsUp);
        }

        [Test]
        public void ACarefulHorse_AlwaysStopsInTime([Values(1.6f, 3.4f, 9f)] float speed)
        {
            const float brakes = 3.2f;
            float free = Caution.Looks(speed, brakes), v = speed;
            for (float t = 0f; t < 20f; t += Dt)
            {
                v = System.Math.Max(0f, System.Math.Min(v, Caution.Speed(free, brakes)));
                free -= v * Dt;
            }
            Assert.That(free, Is.GreaterThan(Caution.Keeps * .95f).And.LessThan(Caution.Keeps + .25f));
        }

        private static HorseWill Will(float seconds, HorseWill will, float toHim, float toDanger = float.MaxValue, bool way = true)
        {
            for (float t = 0f; t < seconds; t += Dt) will.Tick(toHim, toDanger, way, Paces, Dt);
            return will;
        }

        [Test]
        public void ALameHorse_StaysWhereItIs()
        {
            var will = new HorseWill(true);
            Assert.That(will.Tick(30f, 3f, true, Paces, Dt), Is.Zero);
            Assert.That(will.Whistled(), Is.False);
            will.Mounted();
            Assert.That(will.Mood, Is.EqualTo(HorseMood.Lame), "nobody rides it");
            will.Heals();
            Assert.That(will.Whistled());
            Assert.That(will.Tick(12f, float.MaxValue, true, Paces, Dt), Is.GreaterThan(0f), "then it comes when it is called");
        }

        [Test]
        public void ItStaysWhereItIsLeft_AndComesOnlyWhenCalled()
        {
            var will = new HorseWill(false);
            will.Mounted();
            will.Dismounted();
            Will(20f, will, 200f);
            Assert.That(will.Tick(200f, float.MaxValue, true, Paces, Dt), Is.Zero, "nobody has called it");
            Assert.That(will.Whistled());
            Assert.That(will.Tick(8f, float.MaxValue, true, Paces, Dt), Is.GreaterThan(0f));
            Assert.That(will.Tick(3f, float.MaxValue, true, Paces, Dt), Is.Zero);
            Will(20f, will, 30f);
            Assert.That(will.Mood, Is.EqualTo(HorseMood.Waits), "and there it stays again");
        }

        [Test]
        public void ItLeavesAFight_AndWaitsForTheWhistle()
        {
            var will = new HorseWill(false);
            Assert.That(will.Tick(3f, 5f, true, Paces, Dt), Is.EqualTo(Paces.trot));
            Assert.That(will.Mood, Is.EqualTo(HorseMood.Goes));
            will.Tick(18f, HorseWill.Safe + 1f, true, Paces, Dt);
            Assert.That(will.Mood, Is.EqualTo(HorseMood.Waits));
            Will(20f, will, 30f);
            Assert.That(will.Mood, Is.EqualTo(HorseMood.Waits), "it waits as long as it takes");
            Assert.That(will.Whistled());
            Assert.That(will.Tick(30f, float.MaxValue, true, Paces, Dt), Is.GreaterThan(Paces.trot));
            will.Tick(3f, float.MaxValue, true, Paces, Dt);
            Assert.That(will.Mood, Is.EqualTo(HorseMood.Waits));
        }

        private static HorseWill Called() { var will = new HorseWill(false); will.Whistled(); return will; }

        [Test]
        public void WithoutAWay_ItWaits() => Assert.That(Will(HorseWill.Patience + 1f, Called(), 20f, way: false).Mood, Is.EqualTo(HorseMood.Waits));

        [Test]
        public void TheBandage_GoesRoundFromHandToHand_AndIsTiedLast()
        {
            var work = new Bandaging();
            string order = "";
            work.Takes += () => order += "a"; work.Pulls += () => order += "b"; work.Ties += () => order += "c";
            work.Begin();
            int given = 0;
            float was = 0f, right = 1f;
            for (float t = 0f; t < Bandaging.Length + 1f; t += Dt)
            {
                work.Tick(Dt, true);
                if (!work.Going) break;
                float winds = Bandaging.Winds(work.Progress), now = Bandaging.InTheRight(work.Progress);
                Assert.That(winds, Is.GreaterThanOrEqualTo(was));
                if ((now > .5f) != (right > .5f)) given++;
                (was, right) = (winds, now);
            }
            Assert.That(order, Is.EqualTo("abbbbc"));
            Assert.That(was, Is.EqualTo(1f).Within(.001f));
            Assert.That(given, Is.InRange(2 * Bandaging.Rounds - 1, 2 * Bandaging.Rounds), "twice a round");
        }

        [Test]
        public void TheHorseOfJubei_IsSoundOnceItsLegIsBandaged_AndStaysSo()
        {
            var story = new BlackCloth(Scene.Morning);
            var tasks = new System.Collections.Generic.List<Task>();
            Tasks.Of(story, tasks);
            Assert.That(tasks.ConvertAll(t => t.At), Is.EqualTo(new[] { "Camp", "RoadNorth" }));
            Assert.That(story.HorseIsSound, Is.False);
            story.HealsHorse();
            Tasks.Of(story, tasks);
            Assert.That(tasks.ConvertAll(t => t.At), Is.EqualTo(new[] { "RoadNorth" }), "only the way north is left");
            Assert.That(new BlackCloth(Scene.Morning, story.SoFar).HorseIsSound, "also on another day");
            var before = new BlackCloth(Scene.Village);
            before.HealsHorse();
            Assert.That(before.HorseIsSound, Is.False, "as long as it is his");
        }
    }
}
