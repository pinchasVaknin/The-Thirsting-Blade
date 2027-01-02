using System;
using System.Collections;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-hamletcheck folder": comes to the village in the forest on the road, is stopped by the headman, and speaks with everybody. FAILED must be 0 in hamlet.txt.
    /// With "-round" he has killed in the camp: the gate is shut before him, and he goes round the fence. With "-draws" he draws his sword in the middle of it and puts it away again; "-lives" he stays away and watches their day for some minutes; "-photo" only takes pictures of the place. They can all run at the same time.
    /// "-asplayed" measures the frames. Without a folder it begins on the road before it, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class HamletWatch : Watching
    {
        [SerializeField] private ForestFolk folk;

        private string _heard = "";

        protected override string Called => "-hamletcheck";
        protected override string Report => "hamlet.txt";

        private static Vector3 At(float right, float ahead) => ForestFolk.At(right, ahead);
        private static Vector3 OnTheRoad(float along) { (float x, float z) = CedarRoad.At(along); return new Vector3(x, 0f, z); }

        protected override void Begins(bool played)
        {
            Vector3 at = OnTheRoad(CedarRoad.Village.Along - 75f), to = OnTheRoad(CedarRoad.Village.Along - 65f);
            Quaternion way = Quaternion.LookRotation(to - at);
            at.y = 60f;
            player.transform.SetPositionAndRotation(at, way);
            FindFirstObjectByType<GameSession>().WakeAt(at, way);
        }

        protected override void Update()
        {
            base.Update();
            if (AsPlayed) Paces();
            if (Self != null && hud.Speech.Length > 0 && hud.Speech != _heard) Say($"[{_heard = hud.Speech}]");
        }

        private float _since, _worst;
        private int _count;

        /// <summary>What a frame takes, every five seconds, and where: a place that is dear, a film, or only a warm computer.</summary>
        private void Paces()
        {
            float took = Time.unscaledDeltaTime * 1000f;
            (_since, _worst, _count) = (_since + took, Mathf.Max(_worst, took), _count + 1);
            if (_since < 5000f || Self == null) return;
            FrameTimingManager.CaptureFrameTimings();
            bool told = FrameTimingManager.GetLatestTimings(1, _timing) > 0;
            Say($"{Time.unscaledTime:0} s: {_since / _count:0.0} ms, longest {_worst:0}, gpu {(told ? _timing[0].gpuFrameTime : 0):0.0}, main {(told ? _timing[0].cpuMainThreadFrameTime : 0):0.0}, {Vector3.Distance(Self.transform.position, At(0f, 0f)):0} m from the middle{(hud.Film ? ", film" : "")}");
            (_since, _worst, _count) = (0f, 0f, 0);
        }
        private readonly FrameTiming[] _timing = new FrameTiming[1];

        protected override IEnumerator Watch()
        {
            yield return Until(() => folk.AreThere, 30f);
            if (!Check(folk.AreThere, "all six of them are there")) yield break;
            yield return Pass(1f);
            if (Asked("-round")) yield return GoesRound();
            else if (Asked("-draws")) yield return Draws();
            else if (Asked("-lives")) yield return Lives();
            else if (Asked("-photo")) yield return Photographs();
            else yield return Visits();
            foreach (string who in ForestWords.Everybody) Check(folk.Of(who).GaveUp == 0 && folk.Of(who).WasPut == 0, $"{who} was never stuck (gave up {folk.Of(who).GaveUp}, was put {folk.Of(who).WasPut}; {folk.Of(who).Barred})");
        }

        private static IEnumerator Until(Func<bool> there, float most) { for (float t = 0f; !there() && t < most; t += Time.deltaTime) yield return null; }

        private void Look(string name, Vector2 from, float high, Vector2 at, float looks, float angle) => Snap(name, At(from.x, from.y) + Vector3.up * high, At(at.x, at.y) + Vector3.up * looks, angle);
        private void Portrait(string name, string who, float side = .6f, float far = 1.7f)
        {
            VillagerMind one = folk.Of(who);
            Vector3 head = one.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position;
            Snap(name + "_face", head + one.transform.rotation * new Vector3(side * .35f, .05f, .75f), head + Vector3.up * .03f, 34f);
            Snap(name, head + one.transform.rotation * new Vector3(side, .1f, far), head + Vector3.down * .5f, 52f);
        }

        // ------------------------------------------------ the place
        private IEnumerator Photographs()
        {
            Put(At(1f, -46f), At(0f, 0f));
            yield return Pass(1f);
            Shoot("comes");
            Look("from_the_south", new Vector2(.5f, -36f), 2.2f, new Vector2(0f, 0f), 1.6f, 62f);
            Look("from_the_north", new Vector2(7f, 36f), 2.2f, new Vector2(0f, 0f), 1.6f, 62f);
            Look("from_above", new Vector2(-4f, -44f), 24f, new Vector2(0f, 2f), 0f, 62f);
            Look("the_hall", new Vector2(-3f, 6f), 1.7f, new Vector2(-16f, 8.5f), 1.8f, 62f);
            Look("okiku", new Vector2(4f, -7f), 1.7f, new Vector2(16f, -5f), 1.6f, 62f);
            Look("yasuke", new Vector2(6f, 9f), 1.7f, new Vector2(18f, 14f), 1.5f, 66f);
            Look("the_saw", new Vector2(18.5f, 5f), 1.7f, new Vector2(24f, 8f), .9f, 60f);
            Look("kiyo", new Vector2(-6.5f, -13f), 1.7f, new Vector2(-16f, -14.5f), 1.5f, 62f);
            Look("mushrooms", new Vector2(-22f, -1f), 1.5f, new Vector2(-27f, -1f), .6f, 60f);
            Look("the_field", new Vector2(6.5f, -16f), 1.7f, new Vector2(12f, -20.5f), .3f, 60f);
            Look("the_sign", new Vector2(-2.6f, -33f), 1.6f, new Vector2(-4.4f, -29f), 1.4f, 50f);
            Transform hall = GameObject.Find("ForestHall").transform;
            Snap("in_the_hall", hall.TransformPoint(new Vector3(2.9f, 1.8f, 2.0f)), hall.TransformPoint(new Vector3(-1.6f, .6f, -.6f)), 72f);
            foreach (string who in ForestWords.Everybody) Portrait("portrait_" + who, who);
            VillagerMind works = folk.Of(ForestWords.Sawyer);
            for (int i = 0; i < 4; i++)
            {
                yield return Pass(.28f);
                Snap("splits", works.transform.position + works.transform.rotation * new Vector3(-1.5f, 1.35f, 1.3f), works.transform.position + works.transform.forward * .35f + Vector3.up * .8f, 45f);
            }
        }

        // ------------------------------------------------ he comes, and speaks with all of them
        private IEnumerator Visits()
        {
            VillagerMind headman = folk.Of(ForestWords.Headman), child = folk.Of(ForestWords.Girl), mother = folk.Of(ForestWords.WellWoman);
            Check(folk.Village.Mood == VillageMood.AtWork, "nobody knows of him yet");
            yield return GoesTo(Gate(false, 7f), true, null, 20f, 1f);
            Check(!folk.Gate.IsShut && folk.GateOpen(false) == 1f, "the gate stands open");
            Shoot("gate_open");
            yield return GoesTo(Gate(false, -5f), true, null, 15f, 1f);
            yield return GoesTo(At(.4f, -9f), true, () => talk.Busy && hud.Speech.Contains(ForestWords.CallsHerIn), 20f, 1.5f);
            Check(folk.Village.Mood == VillageMood.Wary && hud.Speech.Contains("Nao!"), "the child is called in");
            Shoot("called");
            yield return GoesTo(At(1f, -13f), true, () => hud.Film, 25f, 1f);
            yield return Until(() => headman.IsThere, 20f);
            Check(headman.IsThere && headman.Spot.Called == "meets", $"the headman stands in his way, {Vector3.Distance(headman.transform.position, headman.Spot.transform.position):0.0} m from it");
            yield return GoesTo(At(-.4f, -5.2f), false, () => hud.Film, 25f, .4f);
            yield return Until(() => hud.Film, 3f);
            Check(hud.Film, $"the headman speaks first, {Vector3.Distance(headman.transform.position, Self.transform.position):0.0} m before him: {hud.Speech}");
            yield return Hears(headman);
            yield return Until(() => child.IsThere, 15f);
            Check(child.IsThere && child.Spot.Called == "door", "the child stands in the door");
            Check(mother.IsThere && mother.Spot.Called == "well", "her mother stands at the well");

            yield return GoesTo(At(8.6f, -3.6f), false, null, 15f, .4f);
            yield return Hears(mother);
            yield return GoesTo(At(12.4f, -6f), false, null, 15f, .4f);
            yield return Hears(child);
            yield return GoesTo(At(8.5f, 6f), true, null, 15f, .8f);
            yield return GoesTo(At(12.2f, 8.4f), false, null, 15f, .4f);
            yield return Hears(folk.Of(ForestWords.Sawyer));
            yield return GoesTo(At(0f, 13f), true, null, 15f, .8f);
            yield return GoesTo(At(-6.3f, 13.2f), false, null, 15f, .4f);
            yield return Hears(folk.Of(ForestWords.Rider));
            Transform seat = FindObjectsByType<Seat>(FindObjectsSortMode.None).OrderBy(s => Vector3.Distance(s.transform.position, folk.Of(ForestWords.Rider).transform.position)).First().transform;
            yield return GoesTo(seat.position + seat.forward * .5f, false, null, 10f, .25f);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => player.Seated, 9f);
            Check(player.Seated, "he may sit down beside him");
            yield return Pass(1f);
            Snap("beside_him", seat.position + seat.rotation * new Vector3(1.6f, 1.5f, 2.6f), seat.position + seat.rotation * new Vector3(.3f, .8f, -.4f), 48f);
            yield return GoesTo(At(-3f, 2f), true, null, 15f, .8f);
            yield return GoesTo(At(-5f, -11f), true, null, 15f, .8f);
            yield return GoesTo(At(-11.2f, -14.9f), false, null, 15f, .4f);
            yield return Hears(folk.Of(ForestWords.Blind));
            foreach (string who in ForestWords.Everybody) Check(folk.Of(who).Talk.Over, who + " has been heard to the end");

            yield return GoesTo(At(-4f, -4f), true, null, 15f, 1f);
            foreach (float ahead in new[] { 8f, 20f, 30f, 40f, 54f, 68f }) { (float x, float z) = CedarRoad.At(CedarRoad.Village.Along + ahead); yield return GoesTo(new Vector3(x, 0f, z), true, null, 12f, 1.5f); }
            Check(folk.Village.Mood == VillageMood.AtWork, "he is gone, and the day goes on");
            yield return Pass(14f);
            Check(child.Spot.Called != "door", "the child is out again");
        }

        /// <summary>Speaks with somebody until everything is said; a picture of the first and the fourth line.</summary>
        private IEnumerator Hears(VillagerMind who)
        {
            // They have a day of their own: he goes to where they are.
            if (!hud.Film) yield return GoesTo(who.transform.position, false, () => Vector3.Distance(who.transform.position, Self.transform.position) < 2.4f, 15f, .5f);
            if (!hud.Film) yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => hud.Film, 2f);
            Check(hud.Film && who.Talk.Going, $"he speaks with {who.Name}, {Vector3.Distance(who.transform.position, Self.transform.position):0.0} m, offered: {hud.Offered}");
            for (int i = 0; i < 40 && who.Talk.Going; i++)
            {
                yield return Pass(i < 5 || AsPlayed ? .9f : .25f);
                if (i == 0 || i == 3) Shoot("talk_" + who.Name);
                yield return Press(new PlayerIntent { Talk = true });
            }
            yield return Pass(.3f);
        }

        private static Vector3 Gate(bool north, float before)
        {
            (float x, float z, float yaw) = north ? CedarRoad.NorthGate : CedarRoad.SouthGate;
            return TollGate.Earth(new Vector3(x, 0f, z) + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * before);
        }

        // ------------------------------------------------ they do not let him in
        private IEnumerator GoesRound()
        {
            VillagerMind headman = folk.Of(ForestWords.Headman);
            yield return GoesTo(Gate(false, 16f), true, null, 20f, 1f);
            Check(folk.Gate.IsShut && folk.GateOpen(false) == 0f && folk.GateOpen(true) == 0f, "both gates are shut");
            Check(headman.Spot.Called == "gate" && headman.IsThere, $"the headman stands before it, {Vector3.Distance(headman.transform.position, Gate(false, 2.5f)):0.0} m off");
            Shoot("gate_shut");
            yield return GoesTo(Gate(false, 4.4f), false, () => hud.Film, 15f, .4f);
            yield return Until(() => hud.Film, 3f);
            Check(hud.Film, "he speaks first");
            yield return Hears(headman);
            bool entered = false;
            foreach ((float x, float z) in CedarRoad.RoundVillage)
            {
                yield return GoesTo(new Vector3(x, 0f, z), true, null, 20f, 1.2f);
                Vector3 here = Self.transform.position;
                entered |= CedarRoad.ToVillage(here.x, here.z) < 1f;
                Check(new Vector2(here.x - x, here.z - z).magnitude < 2f, $"the way round is free at {x:0}, {z:0}");
                if (x == CedarRoad.RoundVillage[3].X) Shoot("way_round");
            }
            Check(!entered, "he was never inside the fence");
            Check(folk.Gate.IsShut, "the northern gate is shut too");
            Shoot("behind_it");
        }

        // ------------------------------------------------ the sword
        private IEnumerator Draws()
        {
            VillagerMind mother = folk.Of(ForestWords.WellWoman), child = folk.Of(ForestWords.Girl), works = folk.Of(ForestWords.Sawyer), headman = folk.Of(ForestWords.Headman);
            Put(Gate(false, 17f), Gate(false, 0f));
            player.KeepsSword = true; // or he puts it away by himself after a while without an opponent
            yield return Press(new PlayerIntent { ToggleSword = true });
            yield return Until(() => folk.Gate.IsShut && folk.GateOpen(false) == 0f, 8f);
            Check(folk.Gate.IsShut && folk.GateOpen(false) == 0f, "before a drawn sword the gate is shut");
            Self.SwordDrawn = false;
            yield return Until(() => folk.GateOpen(false) == 1f, 24f);
            Check(folk.GateOpen(false) == 1f, "once it is away they open again");
            Put(At(.4f, -30f), At(0f, 0f));
            yield return GoesTo(At(1.2f, -14f), true, null, 15f, 1f);
            yield return Press(new PlayerIntent { ToggleSword = true });
            yield return Until(() => folk.Village.Mood == VillageMood.Hides, 4f);
            Check(folk.Village.Mood == VillageMood.Hides && hud.Speech.Contains("beg"), $"the sword is out: {hud.Speech}");
            yield return Pass(1.6f);
            Shoot("they_run");
            Look("they_run", new Vector2(2f, -12f), 2f, new Vector2(12f, -3f), 1.2f, 66f);
            yield return Until(() => mother.IsThere && child.IsThere && works.IsThere, 22f);
            foreach (VillagerMind who in new[] { mother, child, works }) Check(who.IsThere && who.Spot.Called == "inside", $"{who.Name} is in the house ({who.Day.State} to {who.Spot.Called}, {Vector3.Distance(who.transform.position, who.Spot.transform.position):0.0} m from it)");
            Look("empty", new Vector2(.5f, -30f), 2.2f, new Vector2(0f, 0f), 1.4f, 62f);
            yield return GoesTo(At(-.4f, -5.2f), false, null, 15f, .5f);
            yield return Pass(.5f);
            Check(!hud.Film && !headman.HasMuchToSay, "the headman does not talk with a drawn sword");
            Self.SwordDrawn = player.KeepsSword = false;
            yield return Until(() => folk.Village.Mood == VillageMood.Wary, 20f);
            Check(folk.Village.Mood == VillageMood.Wary, $"it is away, and they come out: {hud.Speech}");
            yield return Until(() => hud.Film, 12f);
            Check(hud.Film, $"now he speaks: {hud.Speech}");
            yield return Hears(headman);
            yield return Until(() => mother.IsThere && child.IsThere, 25f);
            Check(mother.Spot.Called == "well" && child.Spot.Called == "door", "they are where they were");
        }

        // ------------------------------------------------ their day
        private IEnumerator Lives()
        {
            for (int minute = 0; minute < 4; minute++)
            {
                yield return Pass(38f);
                foreach (string who in ForestWords.Everybody) Say($"{who}: {folk.Of(who).Day.Activity} {folk.Of(who).Day.State}, been at {folk.Of(who).Visits} places");
            }
            foreach (string who in new[] { ForestWords.Headman, ForestWords.WellWoman, ForestWords.Girl }) Check(folk.Of(who).Visits >= 2, $"{who} goes about ({folk.Of(who).Visits})");
        }
    }
}
