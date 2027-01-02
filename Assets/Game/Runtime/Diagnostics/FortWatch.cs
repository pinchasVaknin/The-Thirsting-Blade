using System.Collections;
using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>
    /// "-fortcheck folder": Ren runs from the road through the great gate and up both ramps to the hall, looks about in every yard, and tries to get over the walls from the moat. FAILED must be 0 in fort.txt; "-asplayed" measures
    /// the frames of the way. "-draws": he draws before the guards, puts it away, draws again; "-lone": the one outside falls unseen, and nobody knows. Without a folder he stands on the road before it, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)]
    public sealed class FortWatch : Watching
    {
        [SerializeField] private FortGuards guards;

        protected override string Called => "-fortcheck";
        protected override string Report => "fort.txt";

        private static Vector3 At(float right, float ahead) => new Vector3(right, 0f, FortPlan.South + ahead);

        protected override void Begins(bool played)
        {
            Vector3 at = At(FortPlan.Gate, -58f) + Vector3.up * 60f;
            player.transform.SetPositionAndRotation(at, Quaternion.identity);
            FindFirstObjectByType<GameSession>().WakeAt(at, Quaternion.identity);
        }

        private static Vector3 Earth(float right, float ahead) => TollGate.Earth(At(right, ahead));

        /// <summary>From the eye of a man who stands there.</summary>
        private void Look(string name, float right, float ahead, float toRight, float toAhead, float higher = 0f, float angle = 60f) =>
            Snap(name, Earth(right, ahead) + Vector3.up * 1.7f, Earth(toRight, toAhead) + Vector3.up * (1.7f + higher), angle);

        protected override IEnumerator Watch()
        {
            yield return Pass(2f);
            Put(At(FortPlan.Gate - 10f, -48f), At(FortPlan.Gate, 0f)); // the yard wakes only when he comes nearer
            for (float t = 0f; !(guards.Ready(Garrison.Gate) && guards.Ready(Garrison.Round)) && t < 20f; t += .5f) yield return Pass(.5f);
            if (!Check(guards.Ready(Garrison.Gate) && guards.Ready(Garrison.Round), "the guards are there")) yield break;
            if (Asked("-draws")) { yield return Draws(); yield break; }
            if (Asked("-lone")) { yield return Lone(); yield break; }
            float yard = Earth(FortPlan.Gate, 8f).y;
            var way = new NavMeshPath();
            bool found = NavMesh.SamplePosition(Earth(FortPlan.Gate, -14f), out NavMeshHit from, 3f, NavMesh.AllAreas) && NavMesh.SamplePosition(Earth(14f, 154f), out NavMeshHit to, 3f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, way);
            Check(found && way.status == NavMeshPathStatus.PathComplete, "whoever finds his own way gets from the road to the hall: " + way.status);
            Look("from_the_road", FortPlan.Gate, -52f, FortPlan.Gate, 0f, 4f);
            Look("the_front", FortPlan.Gate - 22f, -18f, 10f, 2f, 3f);

            Put(At(FortPlan.Gate, -50f), At(FortPlan.Gate, 0f));
            yield return Pass(.5f);
            float began = Time.time;
            for (int i = 0; i < FortPlan.Way.Length; i++)
            {
                Vector3 goal = At(FortPlan.Way[i].Right, FortPlan.Way[i].Ahead);
                float yaw = cameraRig.transform.eulerAngles.y;
                float wanted = Quaternion.LookRotation(Vector3.ProjectOnPlane(goal - Self.transform.position, Vector3.up)).eulerAngles.y;
                for (float t = 0f; t < 1f; t += .03f) { cameraRig.LookAlong(Mathf.LerpAngle(yaw, wanted, t)); yield return null; }
                yield return GoesTo(goal, true, null, 25f, .8f);
                float left = Vector3.ProjectOnPlane(goal - Self.transform.position, Vector3.up).magnitude;
                if (!Check(left < 1f, $"he comes to {FortPlan.Way[i].Right:0}, {FortPlan.Way[i].Ahead:0}: {Self.transform.position.y - yard:0.0} m above the yard")) yield break;
                if (i is 1 or 4 or 5 or 10 or 11 or 14) Shoot("on_the_way_" + i);
            }
            Say($"from the road to the hall {Time.time - began:0} s at a run");
            Check(guards.Fort.HasBeenLetIn && !guards.Fort.Hostile && !guards.Fights(0) && !guards.Fights(1), "the guards have let him through: " + _heard);
            yield return GoesTo(At(2f, 165f), false, null, 20f);
            Check(Self.transform.position.y - yard > FortPlan.Upper.High + .4f, $"he stands in the hall, {Self.transform.position.y - yard:0.0} m up");
            Shoot("in_the_hall");
            yield return Pass(.1f);
            // Up the stair into the keep, to the place before the fire.
            foreach ((float right, float ahead) in new[] { (22f, 156f), (30.6f, 164.5f), (30.6f, 173.4f), (30.7f, 176.6f) }) yield return GoesTo(At(right, ahead), false, null, 20f, .5f);
            Vector3 stands = Self.transform.position;
            Check(new Vector2(stands.x - 30.7f, stands.z - FortPlan.South - 176.6f).magnitude < .8f && stands.y - yard > FortPlan.Upper.High + 3.3f, $"he stands in the keep, {stands.y - yard:0.0} m up at {stands.x:0.0}, {stands.z - FortPlan.South:0.0}");
            Shoot("in_the_keep");
            yield return Pass(.1f);
            if (AsPlayed) yield break;
            Snap("the_place_of_raizo", stands + new Vector3(0f, 1.7f, -2.6f), stands + new Vector3(0f, 1.3f, 6f), 70f);
            yield return People();

            Look("gate_from_within", -10f, 24f, FortPlan.Gate, 0f, 3f);
            Look("lower_yard", FortPlan.Gate, 8f, -36f, 104f, 4f);
            Look("lower_yard_right", FortPlan.Gate, 10f, 60f, 60f, 2f);
            Look("first_ramp", -44f, 78f, -44f, 110f, 4f);
            Look("middle_yard", -44f, 126f, 20f, 136f, 5f);
            Look("middle_yard_left", -40f, 128f, -58f, 170f, 1f);
            Look("second_ramp", 28f, 116f, 44f, 150f, 6f);
            Look("the_keep", 44f, 155f, 33f, 180f, 6f, 70f);
            Look("the_hall", 24f, 148f, 2f, 166f, 1f);
            Look("from_above", 44f, 150f, 0f, 20f, -6f);
            Look("behind", 82f, 208f, 0f, 206f, 3f);
            Look("the_moat", 40f, -6f, 92f, -3f, 1f);
            Look("the_moat_at_the_side", 98f, 30f, 96f, 120f, 2f);
            Snap("as_a_bird", Earth(-60f, -60f) + Vector3.up * 75f, Earth(5f, 110f), 62f);

            Look("stones_near", -22f, 97f, -24f, 104f, 1.2f, 50f);
            Look("stones_along", -20f, 101.5f, -44f, 104.5f, 1.4f, 55f);
            Look("the_stable", -20f, 22f, -27f, 12f, -.3f);
            Look("the_tavern", 5f, 52f, 10f, 64f, 0f);
            Look("the_tents", 24f, 56f, 36f, 50f, -.4f, 70f);
            Look("the_great_tents", 2f, 122.5f, 1.5f, 111f, -.2f, 72f);
            Look("the_watch_post", -32f, 78f, -29f, 90f, .6f);

            // From the moat nobody gets in, and everybody gets out again.
            foreach ((float right, float ahead, float inRight, float inAhead) in new[] { (30f, -3.5f, 30f, 10f), (-60f, -3.5f, -60f, 10f), (95.5f, 80f, 80f, 80f), (-95.5f, 140f, -80f, 140f), (20f, 219.5f, 20f, 205f) })
            {
                Put(At(right, ahead), At(inRight, inAhead));
                yield return Pass(.6f);
                float deep = Self.transform.position.y - yard;
                for (float t = 0f; t < 4f; t += Step) { Next = new PlayerIntent { Run = true, Move = Toward(At(inRight, inAhead) - Self.transform.position), Dodge = (int)(t * 60f) % 30 == 0 }; yield return null; }
                Next = default;
                Check(Self.transform.position.y - yard < 0f, $"the wall at {right:0}, {ahead:0} keeps him out: he stands {deep:0.0} m, then {Self.transform.position.y - yard:0.0} m from the yard");
                Vector3 out_ = Self.transform.position + (At(right, ahead) - At(inRight, inAhead)).normalized * 16f;
                yield return GoesTo(out_, true, null, 9f, 1f);
                Check(Self.transform.position.y - yard > -1.2f, $"and he gets out of the moat: {Self.transform.position.y - yard:0.0} m");
            }
        }

        private string _heard = "";

        protected override void Update()
        {
            base.Update();
            float took = Time.unscaledDeltaTime * 1000f;
            if (AsPlayed && Self != null && took > 25f) Say($"late: {took:0} ms at {Self.transform.position.x:0}, {Self.transform.position.z - FortPlan.South:0}, guards {guards.Ready(0)} {guards.Ready(1)} {guards.Ready(2)}");
            if (Self != null && hud.Speech.Length > 0 && hud.Speech != _heard) Say($"[{_heard = hud.Speech}]");
        }

        private void Portrait(string name, Transform one, float far = 2.3f, float looks = 1.2f) => Snap(name, one.position + one.rotation * new Vector3(.7f, 1.5f, far), one.position + Vector3.up * looks, 48f);

        /// <summary>Everybody who lives there, and the guards, from near; and the ways of those who go about.</summary>
        private IEnumerator People()
        {
            Put(At(FortPlan.Gate - 4f, 30f), At(10f, 60f));
            yield return Pass(2f);
            string[] gate = { "sergeant", "long" }, inYard = { "heavy", "sword", "archer" };
            for (int i = 0; i < 2; i++) Portrait("guard_" + gate[i], guards.Men(Garrison.Gate).Men[i].transform);
            for (int i = 0; i < 3; i++) Portrait("guard_" + inYard[i], guards.Men(Garrison.Yard).Men[i].transform);
            int there = 0;
            foreach (VillagerMind who in VillagerMind.All)
            {
                if (!FortWords.Knows(who.Name)) continue;
                there++;
                bool ways = true;
                for (int i = 0; i < 4; i++) { Vector3 spot = who.Spot.transform.position; ways &= NavMesh.SamplePosition(spot, out _, 1.2f, NavMesh.AllAreas); }
                Check(ways && who.Talk != null, $"{who.Name} has a place and something to say");
                Portrait("lives_" + who.Name, who.transform, 2.1f, who.Day.Activity == Activity.Stand ? 1.25f : .8f);
            }
            Check(there == FortWords.Everybody.Length, there + " people live there");
            Vector3 from = Self.transform.position;
            foreach ((float right, float ahead, string what) in new[] { (-25.6f, 16.1f, "stable"), (14f, 44.4f, "well"), (34.9f, 53.3f, "fire"), (3f, 120f, "great tents"), (-64f, -19f, "outside"), (-110f, 48f, "the far side") })
            {
                var way = new NavMeshPath();
                bool found = NavMesh.SamplePosition(from, out NavMeshHit a, 2f, NavMesh.AllAreas) && NavMesh.SamplePosition(Earth(right, ahead), out NavMeshHit b, 1.5f, NavMesh.AllAreas) && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, way);
                Check(found && way.status == NavMeshPathStatus.PathComplete, $"there is a way to: {what}");
            }
        }

        private IEnumerator Draws()
        {
            Put(At(FortPlan.Gate, -14f), At(FortPlan.Gate, 8f));
            yield return GoesTo(At(FortPlan.Gate, -4f), false, () => guards.Fort.HasBeenLetIn, 15f);
            for (float t = 0f; t < 3f && !guards.Fort.HasBeenLetIn; t += Step) yield return null;
            Check(guards.Fort.HasBeenLetIn && !guards.Fights(0), "he is greeted: " + _heard);
            yield return Pass(3f);
            yield return Press(new PlayerIntent { ToggleSword = true });
            for (float t = 0f; t < 4f && !guards.Fort.Warned; t += Step) yield return null;
            Check(guards.Fort.Warned && !guards.Fights(0), "he draws and is told to put it away: " + _heard);
            Shoot("told");
            if (Self.SwordDrawn) yield return Press(new PlayerIntent { ToggleSword = true });
            yield return Pass(1.5f);
            Check(!guards.Fort.Warned && !guards.Fort.Hostile, "he does, and all is well: " + _heard);
            for (float t = 0f; t < Garrison.Patience + 3f && !guards.Fights(0); t += Step) { Next = new PlayerIntent { ToggleSword = !Self.SwordDrawn, Move = Vector2.zero }; yield return null; }
            Next = default;
            Check(guards.Fights(0) && guards.Fort.Hostile, "he keeps it in his hand, and they come: " + _heard);
            for (float t = 0f; t < 5f; t += Step) { Self.Fighter.Health.Restore(200f); if (Mathf.Abs(t % 1.6f) < Step) Shoot("fight"); yield return null; }
            bool hides = false;
            foreach (VillagerMind who in VillagerMind.All) if (who.Name == FortWords.Groom) hides = who.Shuns && who.Runs;
            Check(hides, "the others run for cover");
            foreach (Bandit one in guards.Men(Garrison.Gate).Men) for (int i = 0; i < 14 && !one.Self.Fighter.IsOut; i++) one.Self.Fighter.Pierce(20f, BodyZone.Torso);
            yield return Pass(3f);
            Check(guards.Fort.IsOver(Garrison.Gate) && !guards.Fort.IsOver(Garrison.Yard), "the gate has fallen, the yard still stands: " + guards.Fort.Kept);
            Garrison again = Garrison.From(guards.Fort.Kept);
            Check(again.Hostile && again.IsOver(Garrison.Gate), "and that is remembered");
            Self.Fighter.Health.Restore(200f);
            Put(At(-34f, 70f), At(-34f, 90f));
            for (float t = 0f; t < 8f && !guards.Fights(Garrison.Yard); t += Step) yield return null;
            Check(guards.Fights(Garrison.Yard), "in the yard they come as soon as they see him: " + _heard);
            for (float t = 0f; t < 5f; t += Step) { Self.Fighter.Health.Restore(200f); if (Mathf.Abs(t % 2.4f) < Step) Shoot("fight_in_the_yard"); yield return null; }
        }

        private IEnumerator Lone()
        {
            Bandit one = guards.Men(Garrison.Round).Men[0];
            Vector3 began = one.transform.position;
            Put(At(FortPlan.Gate - 10f, -48f), At(-26f, -20f));
            yield return Pass(9f);
            Check(Vector3.Distance(began, one.transform.position) > 4f, $"he goes his round, {Vector3.Distance(began, one.transform.position):0.0} m so far");
            Portrait("guard_rounder", one.transform);
            one.Self.Fighter.Pierce(20f, BodyZone.Torso);
            yield return Pass(3f);
            Check(one.Self.Fighter.IsOut && guards.Fort.IsOver(Garrison.Round) && !guards.Fort.Hostile, "he falls before he knows of anything, and nobody has heard it: " + guards.Fort.Kept);
            Put(At(FortPlan.Gate, -14f), At(FortPlan.Gate, 8f));
            yield return GoesTo(At(FortPlan.Gate, -3f), false, () => guards.Fort.HasBeenLetIn, 15f);
            Check(guards.Fort.HasBeenLetIn && !guards.Fights(0), "at the gate they let him in all the same: " + _heard);
        }
    }
}
