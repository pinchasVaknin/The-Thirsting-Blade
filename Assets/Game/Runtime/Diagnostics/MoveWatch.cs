using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-movecheck folder": gets over fences of different heights, walking and running, goes stooped, and tries it where it must not work. FAILED must be 0 in move.txt.
    /// Without a folder: three fences stand in the clearing, to be played.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class MoveWatch : Watching
    {
        protected override string Called => "-movecheck";
        protected override string Report => "move.txt";

        private static readonly (string Name, float High, float Thick, float Down, bool Runs, bool May)[] Fences =
        {
            ("low, running", .80f, .12f, 0f, true, true), ("a wall, walking", .80f, .45f, 0f, false, true), ("breast high, running", 1.0f, .30f, 0f, true, true), ("breast high, walking", 1.15f, .40f, 0f, false, true),
            ("high", 1.28f, .20f, 0f, true, true), ("ground lower beyond", .90f, .30f, .5f, false, true), ("too high", 1.55f, .2f, 0f, true, false), ("too thick", .9f, 1.4f, 0f, false, false), ("a roof over it", .9f, .3f, 0f, true, false)
        };

        private Material _look;

        private GameObject Box(Vector3 middle, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = middle;
            box.transform.localScale = size;
            if (_look == null) foreach (MeshRenderer one in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (one.sharedMaterial != null && one.sharedMaterial.name == "timber") _look = one.sharedMaterial;
            box.GetComponent<MeshRenderer>().sharedMaterial = _look;
            return box;
        }

        protected override void Played() => StartCoroutine(SetsUp());

        private IEnumerator SetsUp()
        {
            while (!streamer.Ready || !player.isActiveAndEnabled) yield return null;
            Vector3 middle = StoryPlace.Find("EmptyClearing").transform.position;
            for (int i = 0; i < 3; i++) { float high = .8f + .22f * i; Box(middle + new Vector3(-3f + 3f * i, high * .5f - .1f, 0f), new Vector3(2f, high + .2f, .3f)); }
            player.GetComponent<Combatant>().Motor.Teleport(Ground(middle + Vector3.back * 6f) + Vector3.up * .05f, Quaternion.identity);
            hud.FadeIn();
        }

        protected override IEnumerator Watch()
        {
            Vector3 middle = StoryPlace.Find("EmptyClearing").transform.position;
            foreach (EnemyController other in FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) other.gameObject.SetActive(false);
            // A level floor of its own, high over the clearing.
            Vector3 floor = middle + Vector3.up * 30f;
            foreach (var fence in Fences) yield return Gets(floor, fence);
            yield return Stoops(floor);
        }

        private IEnumerator Gets(Vector3 floor, (string Name, float High, float Thick, float Down, bool Runs, bool May) f)
        {
            GameObject before = Box(floor + new Vector3(0f, -.5f, -10f), new Vector3(20f, 1f, 20f)), beyond = Box(floor + new Vector3(0f, -.5f - f.Down, 10f), new Vector3(20f, 1f, 20f));
            GameObject wall = Box(floor + new Vector3(0f, f.High * .5f, f.Thick * .5f), new Vector3(3f, f.High, f.Thick)), roof = f.Name.StartsWith("a roof") ? Box(floor + new Vector3(0f, f.High + .7f, 0f), new Vector3(3f, .2f, 1f)) : null;
            Physics.SyncTransforms();
            Self.Motor.Teleport(floor + new Vector3(0f, .03f, -5f), Quaternion.identity);
            cameraRig.LookAlong(0f);
            yield return Pass(.6f);
            float from = f.Runs ? -.85f : -.55f;
            yield return GoesTo(floor + Vector3.forward * 3f, f.Runs, () => Self.transform.position.z - floor.z > from, 6f);
            float pace = Self.Motor.Velocity.magnitude;
            Next = new PlayerIntent { Dodge = true, Run = f.Runs, Move = Toward(Vector3.forward) };
            yield return null;
            Vault vault = player.Vaults;
            string file = f.Name.Replace(' ', '_').Replace(",", "");
            Check(vault != null == f.May, $"{f.Name}: {f.High:0.00} m high, {f.Thick:0.00} thick, he {(vault != null ? "gets over it" : "does not")}");
            if (vault != null)
            {
                float inside = 0f, hand = 0f, jump = 0f, slides = 0f, seconds = 0f;
                string what = "", when = "";
                Vector3 hipsWas = Vector3.zero, moved = Vector3.zero;
                var bones = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.Hips };
                bool one = vault.Course.OneHand;
                var solid = new Bounds(wall.transform.position, wall.transform.localScale);
                Vector3 leftAt = Vector3.zero;
                for (int frame = 0; player.Vaults != null && frame < 200; frame++, seconds += Step)
                {
                    float p = vault.Course.Progress;
                    foreach (HumanBodyBones bone in bones)
                    {
                        Vector3 at = Bones.GetBoneTransform(bone).position;
                        if (!solid.Contains(at)) continue;
                        float deep = Mathf.Min(solid.max.y - at.y, Mathf.Min(at.z - solid.min.z, solid.max.z - at.z));
                        if (deep > inside) (inside, what) = (deep, $"{bone} at {p:0.00}");
                    }
                    if (vault.Course.Left > .98f)
                    {
                        Vector3 at = Bones.GetBoneTransform(HumanBodyBones.LeftHand).position;
                        if (leftAt == Vector3.zero) leftAt = at;
                        slides = Mathf.Max(slides, Vector3.Distance(at, leftAt));
                        hand = Mathf.Max(hand, Mathf.Abs(at.y - solid.max.y));
                    }
                    Vector3 hips = Bones.GetBoneTransform(HumanBodyBones.Hips).position;
                    if (Asked("-tells") && p > .18f && p < .62f && frame % 3 == 0) { Vector3 S(HumanBodyBones b) => Bones.GetBoneTransform(b).position - floor - Vector3.up * f.High; Say($"{p:0.00} hips {S(HumanBodyBones.Hips)} foot {S(HumanBodyBones.LeftFoot)} {S(HumanBodyBones.RightFoot)} knee {S(HumanBodyBones.LeftLowerLeg)} hand {S(HumanBodyBones.LeftHand)} shoulder {S(HumanBodyBones.LeftUpperArm)} body {Self.transform.position - floor}"); }
                    if (frame > 1) { float change = (hips - hipsWas - moved).magnitude / Step; if (change > jump) (jump, when) = (change, $"{p:0.00}"); }
                    if (frame > 0) moved = hips - hipsWas;
                    hipsWas = hips;
                    if (frame % 6 == 0)
                    {
                        Snap($"{file}_{(int)(p * 100f):00}_side", floor + new Vector3(4.2f, 1.2f, .2f), floor + new Vector3(0f, .95f, .1f), 36f);
                        if (frame % 12 == 0) Snap($"{file}_{(int)(p * 100f):00}_front", floor + new Vector3(-1.2f, 1.7f, 4.2f), floor + new Vector3(0f, .95f, 0f), 40f);
                    }
                    Next = new PlayerIntent { Run = f.Runs, Move = Toward(Vector3.forward) };
                    yield return null;
                }
                Check(Self.transform.position.z > floor.z + f.Thick + .2f, $"he is beyond it after {seconds:0.00} s, came with {pace:0.0} m/s, {(one ? "one hand" : "both hands")}");
                Check(inside < .10f, $"nothing goes through it: {inside * 100f:0} cm {what}");
                Check(slides < .12f && hand < .17f, $"the left hand slides {slides * 100f:0.0} cm, its wrist {hand * 100f:0} cm from the top");
                Check(jump < 1.3f, $"the hips jolt {jump:0.00} m/s in a frame at {when}");
            }
            yield return Pass(.4f);
            if (f.May) Check(!player.Labours && Body.Seated <= 0f && Self.Motor.Velocity.magnitude > .8f, $"and goes on at {Self.Motor.Velocity.magnitude:0.0} m/s");
            else Check(Self.transform.position.z < floor.z + .1f, "and stays on this side");
            Next = default;
            foreach (GameObject box in new[] { before, beyond, wall, roof }) if (box != null) Destroy(box);
            yield return null;
        }

        private IEnumerator Stoops(Vector3 floor)
        {
            Box(floor + Vector3.down * .5f, new Vector3(40f, 1f, 40f));
            Physics.SyncTransforms();
            Self.Motor.Teleport(floor + new Vector3(0f, .03f, -8f), Quaternion.identity);
            cameraRig.LookAlong(0f);
            yield return Pass(1f);
            Transform head = Bones.GetBoneTransform(HumanBodyBones.Head);
            float tall = head.position.y - floor.y;
            yield return Press(new PlayerIntent { Stoop = true });
            yield return Pass(1f);
            float low = head.position.y - floor.y;
            Check(player.Stoops && low < tall - .22f && low > tall - .60f, $"he stoops: the head is {tall:0.00} m high, then {low:0.00}");
            Snap("stoops_stands_side", Self.transform.position + new Vector3(3.6f, 1.1f, 0f), Self.transform.position + Vector3.up * .85f, 36f);
            Snap("stoops_stands_front", Self.transform.position + new Vector3(-1.4f, 1.2f, 3.3f), Self.transform.position + Vector3.up * .85f, 36f);
            float slid = 0f;
            Vector3[] was = new Vector3[2];
            for (int frame = 0; frame < 150; frame++)
            {
                Next = new PlayerIntent { Move = Vector2.up };
                yield return null;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 at = Bones.GetBoneTransform(i == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position;
                    if (frame > 60 && at.y - floor.y < .028f && was[i].y - floor.y < .028f) slid = Mathf.Max(slid, Vector3.ProjectOnPlane(at - was[i], Vector3.up).magnitude);
                    was[i] = at;
                }
                if (frame > 60 && frame % 15 == 0) Snap("stoops_walks", Self.transform.position + new Vector3(3.6f, 1.1f, .3f), Self.transform.position + Vector3.up * .85f, 36f);
                if (frame == 90) Shoot("stoops_as_seen");
            }
            Check(Mathf.Abs(Self.Motor.Velocity.magnitude - 1.2f) < .1f, $"he goes {Self.Motor.Velocity.magnitude:0.0} m/s");
            Check(slid < .012f, $"a foot on the ground slides {slid * 100f:0.0} cm in a frame");
            for (int k = 0; k < 40; k++) { Next = new PlayerIntent { Move = Vector2.up, Run = true }; yield return null; }
            Next = default;
            Check(!player.Stoops, "who runs stands up");
            yield return Pass(1f);
            Check(Mathf.Abs(head.position.y - floor.y - tall) < .04f, "and is as tall as before");
        }
    }
}
