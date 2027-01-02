using System.Collections;
using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>
    /// "-fortcheck folder": Ren runs from the road through the great gate and up both ramps to the hall, looks about in every yard, and tries to get over the walls from the moat. FAILED must be 0 in fort.txt; "-asplayed" measures
    /// the frames of the way. Without a folder he stands on the road before it, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)]
    public sealed class FortWatch : Watching
    {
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
            yield return GoesTo(At(2f, 165f), false, null, 20f);
            Check(Self.transform.position.y - yard > FortPlan.Upper.High + .4f, $"he stands in the hall, {Self.transform.position.y - yard:0.0} m up");
            Shoot("in_the_hall");
            yield return Pass(.1f);
            if (AsPlayed) yield break;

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
    }
}
