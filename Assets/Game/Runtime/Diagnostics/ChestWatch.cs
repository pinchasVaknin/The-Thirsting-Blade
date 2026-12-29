using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-chestcheck folder" sends Ren into the house nobody came back to (<see cref="Hoard.Ruin"/>): over the kitchen onto the floor, to the gap between the boards, and he opens the box in it. FAILED must be 0 in chests.txt.
    /// Without a folder it begins before that house, to be played. The chest in the camp of Jubei is looked at by <see cref="TollWatch"/>, "-short".
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class ChestWatch : Watching
    {
        public static bool Runs => Asked("-chestcheck");

        protected override string Called => "-chestcheck";
        protected override string Report => "chests.txt";

        private static readonly Vector3 Yard = new Vector3(CedarRoad.Ruin.X + 12f, 40f, CedarRoad.Ruin.Z + 8f);

        protected override void Begins(bool played)
        {
            Quaternion way = Quaternion.LookRotation(new Vector3(-12f, 0f, -8f));
            player.transform.SetPositionAndRotation(Yard, way);
            FindFirstObjectByType<GameSession>().WakeAt(Yard, way);
        }

        protected override IEnumerator Watch()
        {
            for (float t = 0f; Coffer.In("ruin") == null && t < 20f; t += Step) yield return null;
            Coffer box = Coffer.In("ruin");
            if (!Check(box != null, "the box is there")) yield break;
            Transform it = box.transform;
            // Seen from the box: it looks to the front of the house.
            Vector3 At(float right, float ahead) => it.position + it.rotation * new Vector3(right, 0f, ahead);
            Put(At(-.70f, 8f), At(-.70f, 0f));
            yield return Pass(1.5f);
            Snap("the_house", At(-2.2f, 8f) + Vector3.up * 2f, At(-.6f, 1f) + Vector3.up * .8f, 55f);
            Check(!talk.Aside.Contains("box"), "from outside nothing is said about it");
            yield return GoesTo(At(-.70f, 3.3f), false, null, 10f);
            yield return Pass(.4f);
            Shoot("comes_in");
            yield return GoesTo(At(-1.15f, 2.2f), false, null, 6f, .2f);
            yield return GoesTo(At(-.75f, .75f), false, () => talk.Aside.Contains("box"), 6f, .2f);
            Check(talk.Aside == Hoard.Ruin.Offer, "near it: " + talk.Aside);
            yield return Pass(.6f);
            Shoot("sees_it");
            Vector3 above = it.position + Vector3.up * .15f;
            Snap("in_the_gap", it.position + it.rotation * new Vector3(-.5f, 1.25f, .75f), it.position, 45f);
            yield return Press(new PlayerIntent { Talk = true });
            for (float t = 0f; !player.Works && t < 2f; t += Step) yield return null;
            float edge = 9f, thing = 9f, hold = 0f;
            Transform right = Bones.GetBoneTransform(HumanBodyBones.RightHand), left = Bones.GetBoneTransform(HumanBodyBones.LeftHand);
            for (float t = 0f; player.Works && t < 12f; t += Step)
            {
                // Measured from the wrists: the fingers are a hand further.
                if (box.Inside != null && box.Inside.parent == it) thing = Mathf.Min(thing, Vector3.Distance(right.position, box.Inside.position));
                edge = Mathf.Min(edge, Vector3.Distance((right.position + left.position) * .5f, box.Edge));
                if (!box.Emptied && box.Edge.y > it.position.y + .2f && box.Inside != null && box.Inside.parent == it) hold = Mathf.Max(hold, Vector3.Distance(left.position, box.Edge));
                if (t % .3f < Step) { Snap("opens", it.position + it.rotation * new Vector3(-1.5f, 1.35f, -1.0f), above + Vector3.up * .25f, 52f); if (t > .9f) Snap("hands", it.position + it.rotation * new Vector3(.55f, .75f, -.45f), above, 48f); }
                yield return null;
            }
            Check(edge < .17f, $"both hands come to the edge of the lid, {edge * 100f:0} cm from the wrists");
            Check(hold < .30f, $"the left one stays there while the right one reaches in, {hold * 100f:0} cm at most");
            Check(thing < .20f, $"the right one comes to what lies in it, {thing * 100f:0} cm from the wrist");
            Check(box.Emptied && box.Inside == null && player.Pack.HasEmptied("ruin"), "he has it");
            Check(player.Pack.Coins == 0 && player.Pack.Arrows == 0, "no money and no arrows");
            Shoot("found");
            yield return Pass(1f);
            Check(!talk.Aside.Contains("box"), "only once");
            Snap("left_open", it.position + it.rotation * new Vector3(-1.2f, 1.4f, 1.2f), above, 45f);
            yield return GoesTo(At(-1.15f, 2.2f), false, null, 6f, .2f);
            yield return GoesTo(At(-.70f, 7f), false, null, 10f);
            Check(Vector3.Distance(Self.transform.position, At(-.7f, 7f)) < 1.2f, "and out again");
        }
    }
}
