using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-tollcheck folder": hears what the toll gate costs, pays, and goes through. FAILED must be 0 in toll.txt.
    /// With "-short" he has too little and gets it back, then finds the rest in the camp and at the shrine; "-sneaks" over the broken wall unseen, and whistles for the horse; "-caught" he is seen there, goes back, and comes again; "-fights" he strikes first, then ties, searches and opens the gate himself;
    /// "-rides" gallops at it; "-behind" comes from the other side; "-beaten" loses; "-left" comes back on another day. They can all run at the same time. "-asplayed" measures the frames.
    /// Without a folder it begins on the road before the gate, with the horse, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class TollWatch : Watching
    {
        [SerializeField] private TollGate gate;

        protected override string Called => "-tollcheck";
        protected override string Report => "toll.txt";

        private static Vector3 At(float right, float ahead) => TollGate.At(new Vector2(right, ahead));
        private Guarding _was;

        protected override void Update()
        {
            base.Update();
            if (gate.Doing == _was) return;
            _was = gate.Doing;
            if (Self != null && gate.Ready) Say($"[{_was}] Ren {Here}, the younger one {TollGate.Seen(gate.Young.transform.position)}, the older one {TollGate.Seen(gate.Old.transform.position)}");
        }

        private Vector2 Here => TollGate.Seen(Self.transform.position);

        protected override void Begins(bool played)
        {
            (float x, float z) = CedarRoad.At(CedarRoad.TollGate.Along - (played || Asked("-asplayed") ? 165f : 45f));
            (float bx, float bz) = CedarRoad.At(CedarRoad.TollGate.Along - (played || Asked("-asplayed") ? 162f : 42f));
            Quaternion way = Quaternion.LookRotation(new Vector3(bx - x, 0f, bz - z));
            var from = new Vector3(x, 40f, z);
            player.transform.SetPositionAndRotation(from, way);
            FindFirstObjectByType<GameSession>().WakeAt(from, way);
        }

        protected override void Played() => StartCoroutine(SetsUp());

        private IEnumerator SetsUp()
        {
            while (!streamer.Ready || !player.isActiveAndEnabled) yield return null;
            yield return new WaitForSeconds(1f);
            yield return HasHorse(162f);
            hud.FadeIn();
        }

        private IEnumerator HasHorse(float before)
        {
            if (FindFirstObjectByType<Steed>(FindObjectsInactive.Include) == null) yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Region_Vale", UnityEngine.SceneManagement.LoadSceneMode.Additive); // it is still at the camp
            (float x, float z) = CedarRoad.At(CedarRoad.TollGate.Along - before);
            (float bx, float bz) = CedarRoad.At(CedarRoad.TollGate.Along - before + 3f);
            var way = new Vector3(bx - x, 0f, bz - z);
            FindFirstObjectByType<Horsemanship>().HasHorse(RoadTrap.Feet(new Vector3(x, 0f, z) + Vector3.Cross(Vector3.up, way.normalized) * 2f), Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        }

        protected override IEnumerator Watch()
        {
            if (AsPlayed) { yield return GoesTo(At(0f, -40f), true, null, 40f, 2f); }
            for (float t = 0f; !gate.Ready && t < 30f; t += Step) yield return null;
            if (!Check(gate.Ready, "the gate and its guards are there")) yield break;
            yield return Pass(1f);
            var way = new UnityEngine.AI.NavMeshPath();
            UnityEngine.AI.NavMesh.CalculatePath(At(6f, 4f), At(0f, 45f), UnityEngine.AI.NavMesh.AllAreas, way);
            Check(way.status == UnityEngine.AI.NavMeshPathStatus.PathComplete, $"there is a way from one piece of land to the next ({FindFirstObjectByType<LandSeams>().Holding} joints)");
            if (Asked("-short")) yield return Short();
            else if (Asked("-sneaks")) yield return Sneaks();
            else if (Asked("-caught")) yield return Caught();
            else if (Asked("-fights")) yield return Fights();
            else if (Asked("-rides")) yield return Rides();
            else if (Asked("-behind")) yield return Behind();
            else if (Asked("-beaten")) yield return Beaten();
            else if (Asked("-left")) yield return Left();
            else yield return PaysIt();
        }

        private IEnumerator Until(Func<bool> there, float most) { for (float t = 0f; !there() && t < most; t += AsPlayed ? Time.deltaTime : Step) yield return null; }

        private void Look(string name, Vector2 from, float high, Vector2 at, float looks, float angle) => Snap(name, At(from.x, from.y) + Vector3.up * high, At(at.x, at.y) + Vector3.up * looks, angle);

        // ------------------------------------------------ what it costs
        private IEnumerator Hears(bool pictures)
        {
            Put(At(1f, -16f), At(1f, 0f));
            yield return Pass(1.5f);
            Check(gate.Leaves.Barred && gate.Leaves.Open <= 0f, "the gate is shut");
            if (pictures)
            {
                Shoot("comes");
                Look("the_place", new Vector2(-9f, -13f), 3.4f, new Vector2(2f, 0f), 1.2f, 55f);
                Look("from_above", new Vector2(16f, -22f), 16f, new Vector2(8f, 0f), 0f, 60f);
                Look("the_breach", new Vector2(CedarRoad.Breach - 3.5f, -6f), 1.7f, new Vector2(CedarRoad.Breach, 0f), .8f, 55f);
                Look("beyond", new Vector2(6f, 14f), 2.4f, new Vector2(1f, 0f), 1.2f, 55f);
                Look("the_guards", new Vector2(1.6f, -6.4f), 1.7f, new Vector2(3.4f, -2.3f), 1.0f, 45f);
                Vector3 young = gate.Young.transform.position;
                Snap("the_younger", young + gate.Young.transform.rotation * new Vector3(.8f, 1.5f, 2.6f), young + Vector3.up * 1f, 45f);
            }
            yield return GoesTo(At(2.8f, -6f), false, () => gate.Doing == Guarding.Ask, 20f);
            yield return Until(() => hud.Speech.Length > 0 && player.Partner != null, 4f);
            Check(gate.Doing == Guarding.Ask, "the older one begins to talk");
            int lines = 0;
            string line = "";
            for (float t = 0f; gate.Doing == Guarding.Ask && t < 50f; t += Step)
            {
                if (hud.Speech != line && hud.Speech.Length > 0)
                {
                    line = hud.Speech;
                    lines++;
                    yield return Pass(1f);
                    if (pictures) Shoot("talk_" + lines);
                    yield return Press(new PlayerIntent { Talk = true });
                }
                yield return null;
            }
            Check(lines == 6 && gate.Toll.Told, $"{lines} lines, and he knows what it costs");
        }

        /// <summary>Goes to the table and keeps the key down.</summary>
        private IEnumerator LaysDown(string offered)
        {
            yield return GoesTo(At(3.4f, -3.9f), false, null, 8f);
            yield return Until(() => talk.Aside.Contains(offered), 9f);
            Check(talk.Aside.Contains(offered), "offered: " + talk.Aside);
            Shoot("offered");
            yield return Press(new PlayerIntent { Talk = true, HoldsTalk = true });
            yield return Pass(.5f);
            Check(gate.Doing == Guarding.Keep, "one press pays nothing");
            for (float t = 0f; t < 2f && gate.Doing == Guarding.Keep; t += Step) { Next = new PlayerIntent { HoldsTalk = true }; yield return null; }
            Next = default;
        }

        private IEnumerator Pays()
        {
            float off = 9f;
            for (float t = 0f; t < 7f && gate.Doing == Guarding.Take; t += Step)
            {
                if (gate.Money != null) off = Mathf.Min(off, Vector3.Distance(Bones.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position, At(TollGate.Table.x, TollGate.Table.y) + Vector3.up * .8f));
                if (Mathf.Abs(t % .5f) < Step) Look("pays", new Vector2(5.3f, -4.6f), 1.6f, new Vector2(3.4f, -3.0f), .95f, 40f);
                yield return null;
            }
            Check(gate.Money != null && off < .22f, $"the hand comes to {off * 100f:0} cm from the middle of the table, and the coins lie there");
        }

        private IEnumerator PaysIt()
        {
            player.Pack.TakeCoins(Toll.Price);
            yield return Hears(true);
            yield return LaysDown("60");
            yield return Pays();
            Check(gate.Toll.Passed == Passage.Paid && player.Pack.Coins == 0, $"paid, he has {player.Pack.Coins} left");
            float bar = 0f;
            for (float t = 0f; t < 30f && !gate.Toll.IsOpen; t += Step)
            {
                if (gate.Old.Body.Seated > .9f) bar = Mathf.Max(bar, Vector3.Distance(gate.Leaves.Bar.position, (Wrist(HumanBodyBones.LeftHand) + Wrist(HumanBodyBones.RightHand)) * .5f));
                if (Mathf.Abs(t % 1f) < Step) Look("opens", new Vector2(-4.6f, -4.4f), 1.7f, new Vector2(-.6f, -.4f), 1.1f, 50f);
                yield return null;
            }
            Check(gate.Toll.IsOpen, "the gate opens");
            Check(bar < .3f, $"the bar is {bar * 100f:0} cm from the hands that lift it");
            yield return Pass(3f);
            Check(gate.Leaves.Open > .95f, $"wide: {gate.Leaves.Open:0.00}");
            Shoot("open");
            yield return GoesTo(At(0f, -4f), false, null, 12f);
            yield return GoesTo(At(0f, 9f), false, null, 15f);
            Check(Here.y > 8f, $"he goes through, {Here.y:0.0} m beyond");
            yield return GoesTo(At(0f, 18f), true, null, 9f);
            Check(gate.Doing != Guarding.Fight && gate.Toll.Passed == Passage.Paid && gate.Toll.IsOpen, "nobody minds");
            yield return GoesTo(At(0f, -9f), true, null, 14f);
            Check(Here.y < -6f && Self.Target == null, "and back again");
            Look("afterwards", new Vector2(-7f, -9f), 2f, new Vector2(1f, 0f), 1.2f, 55f);
        }

        private Vector3 Wrist(HumanBodyBones which) => gate.Old.GetComponentInChildren<Animator>().GetBoneTransform(which).position;

        // ------------------------------------------------ too little
        private IEnumerator Short()
        {
            yield return Hears(false);
            yield return LaysDown("none");
            yield return Until(() => hud.Speech == TollWords.Pray, 9f);
            Check(hud.Speech == TollWords.Pray, "with nothing he is sent to the shrine: " + hud.Speech);
            yield return Pass(6f);

            yield return FindsInCamp();
            Put(At(2.8f, -9f), At(2.8f, 0f));
            yield return Pass(2f);
            yield return LaysDown("40");
            yield return Pays();
            Check(gate.Doing == Guarding.GiveBack && gate.Toll.Passed == Passage.None, "it is not enough");
            Check(hud.Speech == TollWords.Short(Toll.AtShrine), hud.Speech);
            bool picked = false, onGround = false;
            for (float t = 0f; t < 16f && gate.Doing == Guarding.GiveBack; t += Step)
            {
                if (Mathf.Abs(t % .4f) < Step && t < 7f) Look("gives_back", new Vector2(5.4f, -5.0f), 1.6f, new Vector2(3.4f, -3.0f), .8f, 45f);
                if (gate.Money != null && gate.Money.position.y < At(3.4f, -3.4f).y + .05f) onGround = true;
                picked |= player.PicksUp;
                yield return null;
            }
            Check(onGround && picked && gate.Money == null, $"the coins fall ({onGround}), and he picks them up ({picked})");
            Check(player.Pack.Coins == Toll.InCamp, $"he still has {player.Pack.Coins}");
            Check(hud.Speech == TollWords.Pray, "and is sent to the shrine: " + hud.Speech);
            Shoot("pray");
            yield return AtTheShrine();
            Check(player.Pack.Coins == Toll.Price, $"now he has {player.Pack.Coins}");
        }

        private IEnumerator FindsInCamp()
        {
            // The Vale is loaded when he is near it.
            for (float t = 0f; t < 20f && StoryPlace.IfThere("CampThings") == null; t += Step) { Self.Motor.Teleport(new Vector3(0f, 60f, 0f), Quaternion.identity); yield return null; }
            StoryPlace.Find("CampThings").Show(true);
            yield return null;
            Transform chest = Coffer.In("camp").transform;
            Put(chest.position + chest.forward * 1.2f, chest.position);
            yield return Until(() => talk.Aside.Contains("chest"), 9f);
            Check(talk.Aside.Contains("chest"), "in the camp: " + talk.Aside);
            Snap("chest", chest.position + chest.rotation * new Vector3(1.0f, 1.1f, 1.5f), chest.position + Vector3.up * .15f, 45f);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => player.Works, 3f);
            yield return Pass(2.6f);
            Snap("chest_open", chest.position + chest.rotation * new Vector3(1.0f, 1.3f, 1.5f), chest.position + Vector3.up * .3f, 50f);
            yield return Until(() => !player.Works, 6f);
            Check(player.Pack.Coins == Toll.InCamp, $"{player.Pack.Coins} mon");
            yield return Pass(1f);
            Check(!talk.Aside.Contains("chest"), "only once");
        }

        private IEnumerator AtTheShrine()
        {
            Put(new Vector3(98f, 0f, 318f), new Vector3(98f, 0f, 324f));
            yield return Until(() => StoryPlace.IfThere(CedarRoad.Shrine) != null, 5f);
            Transform stone = StoryPlace.IfThere(CedarRoad.Shrine).transform;
            Put(stone.position + stone.forward * 2.2f, stone.position);
            yield return Pass(1f);
            yield return GoesTo(stone.position + stone.forward * 1.3f, false, null, 4f);
            yield return Until(() => talk.Aside.Contains("Pray"), 9f);
            Check(talk.Aside.Contains("Pray"), "at the shrine: " + talk.Aside);
            yield return Press(new PlayerIntent { Talk = true });
            float hands = 9f;
            for (float t = 0f; t < 16f && player.Pack.Coins < Toll.Price; t += Step)
            {
                if (player.Works) hands = Mathf.Min(hands, Vector3.Distance(Bones.GetBoneTransform(HumanBodyBones.LeftMiddleProximal).position, Bones.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position));
                if (Mathf.Abs(t - 4.6f) < Step) { Vector3 breast = Self.transform.position + Self.transform.rotation * new Vector3(0f, 1.15f, .25f); Snap("hands", breast + Self.transform.rotation * new Vector3(.75f, .1f, .25f), breast, 45f); Snap("hands_above", breast + Self.transform.rotation * new Vector3(0f, .6f, .35f), breast, 45f); }
                if (Mathf.Abs(t % .8f) < Step) Snap("prays", stone.position + stone.forward * 1.9f + stone.right * 1.9f + Vector3.up * 1.5f, stone.position + stone.forward * 1.0f + Vector3.up * .9f, 45f);
                yield return null;
            }
            Check(hands < .09f, $"his hands come together, {hands * 100f:0} cm");
            yield return Pass(1f);
            Shoot("found");
            yield return Pass(3f);
            Check(talk.Aside.Contains("Pray"), "he may pray again: " + talk.Aside);
        }

        // ------------------------------------------------ over the wall
        private IEnumerator Vaults(float ahead)
        {
            yield return GoesTo(At(CedarRoad.Breach, ahead < 0f ? -.75f : .75f), false, null, 14f, .2f);
            Next = new PlayerIntent { Move = Toward(At(CedarRoad.Breach, -ahead * 4f) - Self.transform.position) };
            yield return Pass(.35f);
            Next.Dodge = true;
            yield return null;
            Next = default;
            Check(player.Vaults != null, $"he gets over the broken wall, from {Here}");
            if (ahead < 0f) { yield return Pass(.35f); Look("over_the_wall", new Vector2(CedarRoad.Breach - 3.4f, 3.4f), 1.6f, new Vector2(CedarRoad.Breach, 0f), .9f, 50f); }
            yield return Until(() => !player.Labours, 4f);
        }

        private IEnumerator Sneaks()
        {
            yield return HasHorse(40f);
            // Through the wood on the right, in the shadow of the wall, while the younger one is at the far end of his round.
            Put(At(26f, -17f), At(26f, 0f));
            yield return Pass(.5f);
            yield return Until(() => TollGate.Seen(gate.Young.transform.position).x < 0f, 40f);
            yield return Press(new PlayerIntent { Stoop = true });
            Check(player.Stoops, "he goes stooped");
            float most = 0f;
            yield return GoesTo(At(CedarRoad.Breach, -1.6f), false, () => { most = Mathf.Max(most, gate.Aware(0), gate.Aware(1)); return false; }, 40f);
            Shoot("before_the_breach");
            Check((Here - new Vector2(CedarRoad.Breach, -1.6f)).magnitude < 1f, $"he reaches the broken place: {Here}");
            yield return Vaults(-1f);
            Check(Here.y > .5f, $"he is on the other side: {Here}");
            yield return GoesTo(At(24f, 9f), false, () => { most = Mathf.Max(most, gate.Aware(0), gate.Aware(1)); return false; }, 20f);
            Check(gate.Doing == Guarding.Keep && most < 1f, $"nobody has seen him ({most:0.00})");
            yield return GoesTo(At(4f, 24f), true, null, 20f);
            Check(gate.Toll.Passed == Passage.Sneaked && !gate.Toll.IsOpen, $"past: {gate.Toll.Passed}");
            yield return Press(new PlayerIntent { Whistle = true });
            yield return Until(() => Vector3.Distance(Steed.Here.transform.position, Self.transform.position) < 4.5f, 25f);
            Check(TollGate.Seen(Steed.Here.transform.position).y > 0f && Vector3.Distance(Steed.Here.transform.position, Self.transform.position) < 4.5f, $"the horse comes to him: {TollGate.Seen(Steed.Here.transform.position)}, he is at {Here}");
            Check(Self.Target == null, "and nobody fights him");
        }

        private IEnumerator Caught()
        {
            Put(At(22f, -12f), At(26f, 0f));
            yield return GoesTo(At(CedarRoad.Breach - 6f, -3f), true, () => gate.Doing == Guarding.Warn, 8f);
            yield return Until(() => gate.Doing == Guarding.Warn, 25f);
            Check(gate.Doing == Guarding.Warn, "he is seen at the wall: " + hud.Speech);
            yield return Until(() => Vector3.Distance(gate.Young.transform.position, Self.transform.position) < 4f, 12f);
            Shoot("warned");
            yield return GoesTo(At(18f, -16f), true, null, 8f);
            yield return Until(() => gate.Doing == Guarding.Keep, 12f);
            Check(gate.Doing == Guarding.Keep && Self.Target == null, "he goes away, and nothing comes of it");

            yield return GoesTo(At(CedarRoad.Breach, -3f), true, null, 12f);
            yield return Vaults(-1f);
            yield return GoesTo(At(22f, 5f), true, () => gate.Doing == Guarding.Chase, 10f);
            for (float t = 0f; t < 20f && gate.Doing != Guarding.Chase; t += Step) { Next = new PlayerIntent { Run = true, Move = Toward(At(t % 4f < 2f ? 10f : 22f, 4f) - Self.transform.position) }; yield return null; }
            Next = default;
            Check(gate.Doing == Guarding.Chase, "he is heard beyond the wall: " + hud.Speech);
            Shoot("stop");
            yield return Until(() => gate.Doing == Guarding.Demand, 25f);
            Check(gate.Doing == Guarding.Demand && Self.Target == null, "the younger one runs out to him and speaks first: " + hud.Speech);
            Shoot("demanded");
            yield return GoesTo(At(1.3f, 2.5f), false, null, 25f, .8f);
            yield return GoesTo(At(1.2f, -4f), false, null, 12f);
            Check(Here.y < -1f && gate.Doing == Guarding.Keep && Self.Target == null, $"he goes back through the gate, and nobody fights him ({gate.Doing}, {Here})");
            yield return Pass(6f);
            Look("in_the_gap", new Vector2(-3f, -7f), 1.8f, new Vector2(0f, 0f), 1.1f, 50f);
            Check(TollGate.Seen(gate.Young.transform.position).magnitude < 2f, "the younger one stands in the open gate");
            yield return Until(() => gate.Toll.Told, 1f);
            // Past him, all the same.
            for (float t = 0f; t < 12f && gate.Doing != Guarding.Fight; t += Step)
            {
                if (gate.Doing == Guarding.Ask) { Next = new PlayerIntent { Talk = Mathf.Abs(t % .5f) < Step }; yield return null; continue; }
                Next = new PlayerIntent { Run = true, Move = Toward(At(1.25f, Here.y < -.6f && Mathf.Abs(Here.x - 1.25f) > .3f ? -1.5f : 6f) - Self.transform.position) };
                yield return null;
            }
            Next = default;
            Check(gate.Doing == Guarding.Fight, "who goes past him has to fight: " + hud.Speech);
        }

        // ------------------------------------------------ with the sword
        private IEnumerator Fights()
        {
            yield return Hears(false);
            yield return GoesTo(At(3.0f, -3.6f), false, null, 5f);
            Next = new PlayerIntent { ToggleSword = true };
            yield return null;
            Next = default;
            yield return Pass(1.6f);
            Check(hud.Speech == TollWords.PutItAway && gate.Doing == Guarding.Keep, "the drawn sword alone is only talked about: " + hud.Speech);
            int frame = 0;
            for (float t = 0f; t < 14f && gate.Doing != Guarding.Fight; t += Step)
            {
                if (Mathf.Abs(t % 2f) < Step) Shoot("strikes");
                Combatant near = gate.Young.Self;
                Vector3 to = near.transform.position - Self.transform.position;
                Next = new PlayerIntent { ToggleSword = frame == 0 && !Self.SwordDrawn, Grip = true, Move = to.magnitude > 1.15f ? Toward(to) : Vector2.zero, Thrust = Self.BladeReady && to.magnitude < 1.4f && frame % 60 == 59 };
                frame++;
                yield return null;
            }
            Next = default;
            Check(gate.Doing == Guarding.Fight, "a blow, and they fight: " + hud.Speech);
            yield return Pass(1.5f);
            Check(gate.Young.Self.Target == Self && gate.Old.Self.Target == Self, "both");
            var bot = new DuelBot(player, 5);
            foreach (Bandit one in new[] { gate.Young, gate.Old })
            {
                for (float t = 0f; t < 7f; t += Step)
                {
                    Self.Fighter.Health.Restore(200f);
                    Next = Self.Target != null ? bot.Fight() : default;
                    if (Mathf.Abs(t % 1.7f) < Step) Shoot("fight_" + one.name);
                    yield return null;
                }
                Next = default;
                for (int k = 0; k < 60 && !one.Self.Fighter.IsOut; k++) one.Self.Fighter.Pierce(12f, BodyZone.Torso);
                yield return Pass(1f);
            }
            yield return Pass(3.5f);
            Check(gate.Toll.IsOver && gate.Toll.Passed == Passage.Fought, "it is over");
            foreach (Bandit one in new[] { gate.Old, gate.Young })
            {
                if (one.Self.Fighter.IsDead) { Say(one.name + " is dead already"); continue; }
                Put(FreeBeside(one.Place), one.Place);
                yield return Until(() => talk.Aside.Contains("Tie him to the wall"), 5f);
                Check(talk.Aside.Contains("Tie him to the wall"), $"{one.name}: {talk.Aside}");
                yield return Press(new PlayerIntent { Talk = true });
                yield return Until(() => one.Tied, 50f);
                Check(one.Tied, "he is tied");
                yield return Until(() => talk.Aside.Contains("Search"), 5f);
                yield return Press(new PlayerIntent { Talk = true });
                yield return Pass(5f);
                Check(one.Searched, $"he is searched, {player.Pack.Coins} mon");
            }
            Look("tied", new Vector2(-3f, -4.5f), 1.9f, new Vector2(-4.6f, -.6f), .5f, 50f);
            Put(At(0f, -2.4f), At(0f, 0f));
            yield return GoesTo(At(0f, -1.1f), false, null, 4f, .15f);
            yield return Until(() => talk.Aside.Contains("bar"), 3f);
            Check(talk.Aside.Contains("Lift the bar"), "at the gate: " + talk.Aside);
            yield return Press(new PlayerIntent { Talk = true });
            for (float t = 0f; t < 8f && !gate.Toll.IsOpen; t += Step) { if (Mathf.Abs(t % .6f) < Step) Look("lifts_himself", new Vector2(-3.4f, -4f), 1.6f, new Vector2(0f, -.5f), 1.2f, 50f); yield return null; }
            yield return Pass(4f);
            yield return GoesTo(At(0f, 12f), true, null, 12f);
            Check(gate.Toll.IsOpen && Here.y > 10f, $"he opens it himself and goes through: {Here}");
        }

        /// <summary>Beside him, where neither the table nor the hut stands.</summary>
        private static Vector3 FreeBeside(Vector3 place)
        {
            Vector3 ground = TollGate.Earth(place);
            for (int i = 0; i < 12; i++)
            {
                Vector3 at = ground + Quaternion.Euler(0f, 30f * i, 0f) * Vector3.right * .8f;
                if (!Physics.CheckCapsule(at + Vector3.up * .5f, at + Vector3.up * 1.4f, .3f, Layers.Scenery, QueryTriggerInteraction.Ignore)) return at;
            }
            return ground + Vector3.right * .8f;
        }

        private IEnumerator Beaten()
        {
            Put(At(1f, -9f), At(1f, 0f));
            yield return Pass(.5f);
            for (int k = 0; k < 3; k++) gate.Young.Self.Fighter.Pierce(1f, BodyZone.Torso);
            yield return Pass(1f);
            Check(gate.Doing == Guarding.Fight, "they fight");
            yield return Pass(2f);
            while (!Self.Fighter.IsDead) Self.Fighter.Pierce(100f, BodyZone.Torso);
            yield return Until(() => !Self.Fighter.IsDead, 9f);
            yield return Pass(2.5f);
            Check(Here.y < -20f && Here.y > -40f, $"he wakes up on the road before it: {Here}");
            Check(gate.Doing == Guarding.Keep && gate.Toll.Passed == Passage.None && gate.Leaves.Barred, $"and it is as it was ({gate.Doing}, {gate.Toll.Passed})");
            yield return Hears(false);
        }

        private IEnumerator Left()
        {
            Check(gate.Toll.IsOver && gate.Toll.IsOpen && gate.Leaves.Open >= 1f, "the gate stands open");
            Check(gate.Old.Tied && gate.Old.Searched && !gate.Young.Tied && gate.Young.Lies, "one sits at the wall, one lies there");
            Look("left", new Vector2(-7f, -8f), 2.2f, new Vector2(-2f, -1f), .6f, 55f);
            Put(At(0f, -6f), At(0f, 0f));
            yield return GoesTo(At(0f, 8f), true, null, 9f);
            Check(Here.y > 6f, "he goes through");
        }

        // ------------------------------------------------ to spoil it
        private IEnumerator Rides()
        {
            Horsemanship rider = FindFirstObjectByType<Horsemanship>();
            yield return HasHorse(38f);
            Transform horse = Steed.Here.transform;
            Put(horse.TransformPoint(new Vector3(-1f, 0f, 0f)), horse.position);
            yield return Pass(.5f);
            yield return Press(new PlayerIntent { Talk = true });
            yield return Until(() => rider.Riding != null && rider.Riding.InSaddle, 12f);
            Check(rider.Riding != null && rider.Riding.InSaddle, "he sits on the horse");
            float high = Bones.GetBoneTransform(HumanBodyBones.Head).position.y + .25f - TollGate.Earth(Self.transform.position).y;
            Check(high < 2.6f, $"his head is {high:0.00} m up, the beam of the gate 2.72");
            float beyond = -99f;
            string heard = "";
            for (float t = 0f; t < 12f; t += Step)
            {
                Vector3 to = At(0f, 6f) - Self.transform.position;
                Next = new PlayerIntent { Run = true, Move = Toward(to) };
                beyond = Mathf.Max(beyond, Here.y);
                if (hud.Speech.Length > 0) heard = hud.Speech;
                yield return null;
            }
            Next = default;
            Shoot("rides");
            Check(beyond < .3f, $"the horse stops before the gate, {beyond:0.0} m");
            Check(heard == TollWords.OffTheHorse, "he is told: " + heard);
            Check(Self.Target == null, "nobody fights him");
        }

        private IEnumerator Behind()
        {
            Put(At(0f, 24f), At(0f, 0f));
            yield return Pass(1f);
            yield return GoesTo(At(0f, 2.2f), true, () => gate.Doing == Guarding.Chase, 14f);
            yield return Until(() => gate.Doing == Guarding.Chase, 6f);
            Check(gate.Doing == Guarding.Chase, "heard from behind: " + hud.Speech);
            Vector2 was = Here;
            yield return Until(() => gate.Doing == Guarding.Demand, 20f);
            Check(gate.Doing == Guarding.Demand, "they open and speak to him");
            Shoot("behind");
            yield return Until(() => gate.Doing == Guarding.Fight, 12f);
            Check(gate.Doing == Guarding.Fight, "who only stands there has to fight");
            yield return Pass(1f);
            // He runs from them.
            Put(At(-14f, 75f), At(-20f, 90f));
            yield return Pass(3f);
            Check(gate.Doing == Guarding.Keep && Self.Target == null, $"far away they let him go ({gate.Doing})");
        }
    }
}
