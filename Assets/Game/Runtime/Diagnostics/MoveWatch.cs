using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-movecheck folder": gets over fences of different heights, walking and running, goes stooped, and tries it where it must not work. FAILED must be 0 in move.txt.
    /// With "-worn" it measures instead whether bow or quiver touch the bag on his back, in everything he does on foot; with "-worn -riding" while he kneels down to the bag and rides.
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
            if (Asked("-worn")) { yield return Worn(); yield break; }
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

        // ------------------------------------------------ what he wears on his back
        private BackGear _gear;
        private MeshFilter[] _loose;
        private string _does;
        private float _bow, _quiver, _bowMost, _quiverMost, _seconds;
        private string _bowAt, _quiverAt;

        private void LateUpdate()
        {
            if (_gear == null) return;
            if (_gear.IsWorn) { _gear.Measure(); _loose = null; }
            else
            {
                if (_loose == null)
                {
                    _loose = System.Array.ConvertAll(FindObjectsByType<BagModel>(FindObjectsSortMode.None), b => b.GetComponentInChildren<MeshFilter>());
                    _loose = System.Array.FindAll(_loose, m => m != null);
                    MeshFilter mat = FindFirstObjectByType<BagMat>()?.GetComponentInChildren<MeshFilter>();
                    if (mat != null) System.Array.Resize(ref _loose, _loose.Length + 1);
                    if (mat != null) _loose[_loose.Length - 1] = mat;
                    if (_loose.Length > 0) Say($"       from his back into his hands: {(_loose[0].GetComponent<Renderer>().bounds.center - _gear.Middle).magnitude * 1000f:0} mm at once");
                }
                _gear.MeasureLoose(_loose);
            }
            BackGear.Nearest now = _gear.Now;
            if (now.Bow < _bow) (_bow, _bowAt) = (now.Bow, $"{now.BowAt} after {_seconds:0.00} s");
            if (now.Quiver < _quiver) (_quiver, _quiverAt) = (now.Quiver, $"{now.QuiverAt} after {_seconds:0.00} s");
            _seconds += Step;
        }

        private void Tells()
        {
            if (_does == null) return;
            Check(_bow > 0f && _quiver > 0f, $"{_does}: bow {Gap(_bow)} from the bag {_bowAt}, quiver {Gap(_quiver)} {_quiverAt}");
            (_bowMost, _quiverMost) = (Mathf.Min(_bowMost, _bow), Mathf.Min(_quiverMost, _quiver));
        }

        private static string Gap(float mm) => mm > 150f ? "over 150 mm" : $"{mm:0} mm";

        private void Does(string what)
        {
            Tells();
            (_does, _bow, _quiver, _bowAt, _quiverAt, _seconds) = (what, 999f, 999f, "", "", 0f);
        }

        /// <summary>So long with these keys; every so often a picture from behind, from the side and slantwise.</summary>
        private IEnumerator Keeps(PlayerIntent keys, float seconds, float pictures = .45f)
        {
            float next = pictures * .7f;
            for (float t = 0f; t < seconds; t += Step)
            {
                Next = keys;
                yield return null;
                (keys.Dodge, keys.Kick, keys.Thrust, keys.ToggleSword, keys.Stoop, keys.Talk, keys.Bag) = (false, false, false, false, false, false, false);
                if (t < next) continue;
                next += pictures;
                Transform he = Self.transform;
                Vector3 at = _gear.Middle;
                string name = _does.Replace(' ', '_').Replace(",", "");
                Snap(name + "_behind", at - he.forward * 2.4f + Vector3.up * .25f, at, 40f);
                Snap(name + "_side", at + he.right * 2.3f - he.forward * .5f + Vector3.up * .2f, at, 40f);
            }
            Next = default;
        }

        private IEnumerator Worn()
        {
            Bow bow = null;
            foreach (Bow one in Resources.FindObjectsOfTypeAll<Bow>()) if (bow == null || !one.gameObject.scene.IsValid()) bow = one;
            bow = Instantiate(bow);
            bow.gameObject.SetActive(true);
            bow.GiveTo(Body, false);
            _gear = new BackGear(Bones, bow);
            (_bowMost, _quiverMost) = (999f, 999f);
            Vector3 clearing = StoryPlace.Find("EmptyClearing").transform.position;
            Put(clearing, clearing + Vector3.forward);
            PlayerIntent ahead = new PlayerIntent { Move = Vector2.up }, runs = new PlayerIntent { Move = Vector2.up, Run = true };
            if (!Asked("-riding"))
            {
                    Does("standing");
                    yield return Keeps(default, 1.5f);
                    Does("walking");
                    yield return Keeps(ahead, 2.4f);
                    Does("turning");
                    yield return Keeps(new PlayerIntent { Move = new Vector2(1f, -.4f), Look = new Vector2(14f, 0f) }, .9f);
                    yield return Keeps(new PlayerIntent { Move = new Vector2(-1f, -.4f), Look = new Vector2(-14f, 0f) }, .9f);
                    Put(clearing, clearing + Vector3.forward);
                    Does("running");
                    yield return Keeps(runs, 2f);
                    yield return Keeps(default, .8f);
                    Put(clearing, clearing + Vector3.forward);
                    Does("stooped");
                    yield return Keeps(new PlayerIntent { Stoop = true }, .8f);
                    yield return Keeps(ahead, 1.8f);
                    yield return Keeps(new PlayerIntent { Stoop = true }, .8f);
                    Does("kicking");
                    yield return Keeps(new PlayerIntent { Kick = true }, 1.3f, .3f);
                    foreach (Vector2 to in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                    {
                        Put(clearing, clearing + Vector3.forward);
                        Does(to == Vector2.up ? "dodging ahead" : to == Vector2.down ? "dodging back" : to == Vector2.left ? "dodging left" : "dodging right");
                        yield return Keeps(new PlayerIntent { Move = to, Dodge = true }, 1.1f, .3f);
                }
                Does("drawing");
                yield return Keeps(new PlayerIntent { ToggleSword = true }, 1.8f);
                Check(Self.SwordDrawn, "the sword is drawn");
                for (int i = 0; i < 8; i++)
                {
                    float turn = i * Mathf.PI / 4f;
                    var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                    Does($"cut towards {i * 45}");
                    yield return Keeps(new PlayerIntent { Look = way * -30f }, .25f, 9f);
                    yield return Keeps(new PlayerIntent { Look = way * 45f, Grip = true }, .5f, .3f);
                    yield return Keeps(default, .7f, .5f);
                }
                Does("thrusting");
                yield return Keeps(new PlayerIntent { Thrust = true }, 1.1f, .3f);
                Does("running with the sword");
                Put(clearing, clearing + Vector3.forward);
                yield return Keeps(runs, 1.4f);
                Does("putting it away");
                yield return Keeps(new PlayerIntent { ToggleSword = true }, 2f);
                Put(clearing, clearing + Vector3.forward);
                GameObject rail = Box(Self.transform.position + new Vector3(0f, .4f, 3f), new Vector3(3f, 1.0f, .3f));
                Physics.SyncTransforms();
                yield return Pass(.5f);
                Does("over a fence");
                Vector3 fence = Self.transform.position + Vector3.forward * 3f;
                yield return GoesTo(fence + Vector3.forward * 4f, true, () => fence.z - Self.transform.position.z < .85f, 4f);
                yield return Keeps(new PlayerIntent { Dodge = true, Run = true, Move = Vector2.up }, 1.2f, .25f);
                Destroy(rail);
            }
            else
            {
                Put(clearing, clearing + Vector3.forward);
                FindFirstObjectByType<Menu>().MayPause = true; // otherwise the story allows it
                yield return Pass(2.5f);
                var bag = FindFirstObjectByType<BagView>();
                Does("kneeling down to the bag");
                yield return Keeps(new PlayerIntent { Bag = true }, .2f, 9f);
                Check(bag.Going, "he lays out the bag");
                while (bag.Going && !bag.IsOpen) yield return Keeps(default, .1f, _gear.IsWorn ? .1f : 9f);
                Does("getting up with the bag");
                yield return Keeps(new PlayerIntent { Bag = true }, .1f, 9f);
                while (bag.Going) yield return Keeps(default, .1f, _gear.IsWorn ? .1f : 9f);
                yield return Pass(.6f);
                // The horse.
                var riding = FindFirstObjectByType<Horsemanship>();
                StoryPlace.Find("CampThings").Show(true);
                yield return null;
                riding.HasHorse(Ground(new Vector3(0f, 0f, -40f)), 0f);
                yield return null;
                Transform horse = Steed.Here.transform;
                Put(horse.TransformPoint(new Vector3(-1.5f, 0f, .3f)), horse.position);
                yield return Pass(1f);
                Does("getting on the horse");
                yield return Keeps(new PlayerIntent { Talk = true }, .1f, 9f);
                for (float t = 0f; (riding.Riding == null || !riding.Riding.InSaddle) && t < 14f; t += .6f) yield return Keeps(default, .6f, .5f);
                Check(riding.Riding != null && riding.Riding.InSaddle, "he sits in the saddle");
                Does("riding at a walk and a trot");
                yield return Keeps(ahead, 3.5f, .8f);
                Does("galloping");
                yield return Keeps(runs, 4f, .7f);
                Does("turning and stopping the horse");
                yield return Keeps(new PlayerIntent { Move = Vector2.one }, 1.5f, .7f);
                yield return Keeps(new PlayerIntent { Move = Vector2.down }, 3f, .9f);
                yield return Pass(.5f);
                Does("getting off");
                yield return Keeps(new PlayerIntent { Talk = true }, 4f, .7f);
            }
            Does(null);
            Check(_bowMost > 0f && _quiverMost > 0f, $"nearest of all: bow {Gap(_bowMost)}, quiver {Gap(_quiverMost)}");
        }
    }
}
