using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Photographs the people of the village where they live, in the light of the game: standing, walking, and their faces.</summary>
    public static class VillagerSheet
    {
        private static readonly string[] Who = { "Farmer", "Weaver" };

        [MenuItem("Game/Photograph Villagers")]
        public static void Run()
        {
            var photographer = new Photographer("TestResults/Villagers", 30f);
            Vector3 middle = Photographer.Ground(new Vector3(-15f, 0f, 45f));
            Vector3 to = Quaternion.Euler(0f, 75f, 0f) * Vector3.forward, right = Vector3.Cross(to, Vector3.up); // towards the camera, with the sun on the faces
            GameObject[] Both(float turn, float speed, float seconds) => System.Array.ConvertAll(Who, name =>
            {
                float side = name == Who[0] ? -.62f : .62f;
                return Stand(name, Photographer.Ground(middle + right * side), Quaternion.LookRotation(to) * Quaternion.Euler(0f, turn, 0f), speed, seconds);
            });
            void Shoot(string picture, float turn, float speed, float seconds)
            {
                GameObject[] people = Both(turn, speed, seconds);
                photographer.Shoot(picture, middle + to * 5f + Vector3.up * 1.35f, middle + Vector3.up * .93f);
                if (picture == "01_front")
                    for (int i = 0; i < Who.Length; i++)
                    {
                        Vector3 head = Photographer.Ground(middle + right * (i == 0 ? -.62f : .62f)) + Vector3.up * (i == 0 ? 1.55f : 1.49f);
                        photographer.Shoot("face_" + Who[i], head + Quaternion.Euler(0f, 25f, 0f) * to * 1.25f + Vector3.up * .03f, head);
                        photographer.Shoot("face_side_" + Who[i], head + Quaternion.Euler(0f, i == 0 ? -80f : 80f, 0f) * to * 1.25f, head);
                    }
                foreach (GameObject person in people) Object.DestroyImmediate(person);
            }
            Shoot("01_front", 0f, 0f, 0f);
            Shoot("02_aside", 60f, 0f, 0f);
            Shoot("03_back", 180f, 0f, 0f);
            Shoot("04_walk", 65f, 1.2f, .86f);
            Shoot("05_walk_other_step", 90f, 1.2f, 1.42f);
        }

        /// <summary>Everything people of the village do, from two sides, in the open where the light shows it. "-only bed,player" takes just those pictures.</summary>
        [MenuItem("Game/Photograph Daily Life")]
        public static void Life()
        {
            var photographer = new Photographer("TestResults/Life", 30f);
            foreach (Animator other in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None)) other.gameObject.SetActive(false);
            Vector3 middle = Photographer.Ground(new Vector3(-15f, 0f, 45f)), to = Quaternion.Euler(0f, 75f, 0f) * Vector3.forward;
            string[] args = System.Environment.GetCommandLineArgs();
            int only = System.Array.IndexOf(args, "-only");
            bool Wanted(string picture) => only < 0 || System.Array.Exists(args[only + 1].Split(','), picture.StartsWith);
            void Shoot(string picture, string who, Activity activity, float down, float seconds, bool talks = false)
            {
                if (!Wanted(picture)) return;
                GameObject person = Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/{who}.prefab"), middle, Quaternion.LookRotation(to));
                foreach (System.Type part in new[] { typeof(CharacterMotor), typeof(VillagerBody), typeof(GarmentCloth), typeof(HangingCloth) }) PoseSheet.Call(person.GetComponent(part), "Awake");
                var animator = person.GetComponentInChildren<Animator>();
                animator.Rebind();
                for (int i = 0; i < 12; i++) animator.Update(.05f);
                var body = person.GetComponent<VillagerBody>();
                foreach (string thing in new[] { "TeaBowl", "Hammer" })
                {
                    Transform held = Object.Instantiate(Props.Load(thing), person.transform).transform;
                    if (thing == "Hammer") body.Hammer = held; else body.Bowl = held;
                }
                body.Talks = talks;
                body.Joints.Worst = 0f;
                if (activity == Activity.Play) body.Show(3.1f, seconds); // a child runs
                else body.Show(activity, down, seconds);
                Debug.Log($"LIFE {picture}: {body.Joints.Worst:0.0} degrees too far at {body.Joints.WorstJoint}; knee {Local(HumanBodyBones.RightLowerLeg)} ankle {Local(HumanBodyBones.RightFoot)} toes {Local(HumanBodyBones.RightToes)} hand {Local(HumanBodyBones.RightHand)}");
                string Local(HumanBodyBones bone) => person.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position).ToString("F2");
                GameObject still = PoseSheet.Freeze(person);
                foreach (Transform held in new[] { body.Bowl, body.Hammer }) if (held.gameObject.activeSelf) held.SetParent(still.transform, true); else Object.DestroyImmediate(held.gameObject);
                Object.DestroyImmediate(person);
                Vector3 look = middle + Vector3.up * (activity == Activity.Field || activity == Activity.Forge ? .8f : .42f);
                photographer.Shoot(picture + "_a", look + Quaternion.Euler(0f, 25f, 0f) * to * 3.6f + Vector3.up * .7f, look);
                photographer.Shoot(picture + "_b", look + Quaternion.Euler(0f, 90f, 0f) * to * 3.6f + Vector3.up * .3f, look);
                Object.DestroyImmediate(still);
            }
            Shoot("sell", "Merchant", Activity.Sell, 1f, 0f);
            Shoot("sell_talks", "Merchant", Activity.Sell, 1f, .8f, true);
            Shoot("rest", "Smith", Activity.Rest, 1f, 0f);
            Shoot("rest_weaver", "Grandmother", Activity.Rest, 1f, 0f);
            Shoot("sits_down", "Weaver", Activity.Sell, .5f, 0f);
            Shoot("tea_tends", "Grandmother", Activity.Tea, 1f, 6f);
            Shoot("tea_waits", "Weaver", Activity.Tea, 1f, 11f);
            Shoot("tea_drinks", "Weaver", Activity.Tea, 1f, 15f);
            Shoot("field", "Farmer", Activity.Field, 1f, 3f);
            Shoot("field_weaver", "Weaver", Activity.Field, 1f, 6f);
            Shoot("field_rests", "Farmer", Activity.Field, 1f, 11.2f);
            Shoot("forge_up", "Smith", Activity.Forge, 1f, .75f);
            Shoot("forge_down", "Smith", Activity.Forge, 1f, 1.14f);
            Shoot("sleep", "Farmer", Activity.Sleep, 1f, 0f);
            Shoot("sleep_half", "Farmer", Activity.Sleep, .75f, 0f);
            foreach ((string who, float down) in new[] { ("Farmer", 1f), ("Smith", 1f), ("Weaver", .44f), ("Weaver", .5f), ("Weaver", .56f), ("Weaver", .62f), ("Weaver", .68f), ("Weaver", .74f), ("Weaver", .8f), ("Weaver", .86f), ("Weaver", .92f), ("Weaver", 1f), ("", 0f) }) Bed(who, down);
            foreach (SeatKind kind in new[] { SeatKind.Kneeling, SeatKind.CrossLegged, SeatKind.Bench }) { Sit(kind, 1f); Sit(kind, .5f); }

            foreach (float when in new[] { .5f, 1.6f, 2.3f }) Mends(when);

            // The man with the sandal: his hands from where Ren stands, from above and from both sides.
            void Mends(float when)
            {
                if (!Wanted("mends")) return;
                GameObject person = Awake("Daikichi", middle, Quaternion.LookRotation(to));
                var body = person.GetComponent<SwordAnimator>();
                body.Show(Posture.Mending(when), 1f);
                (Vector3 at, Quaternion turn) = SandalMeeting.InHand(body, false, 1f);
                Vector3 fist = body.RightPinch;
                GameObject still = PoseSheet.Freeze(person);
                Object.DestroyImmediate(person);
                Object.Instantiate(Props.Load("SmallSandal"), at, turn, still.transform);
                SandalMeeting.Stretch(SandalMeeting.Straw(Props.Load("SmallSandal"), still.transform), at, turn, fist);
                string picture = $"mends_{when * 10f:0}";
                photographer.Shoot(picture + "_a", at + Quaternion.Euler(0f, 20f, 0f) * to * .8f + Vector3.up * .45f, at);
                photographer.Shoot(picture + "_b", at + to * .15f + Vector3.up * .85f, at);
                photographer.Shoot(picture + "_c", at + Quaternion.Euler(0f, -75f, 0f) * to * .8f + Vector3.up * .15f, at);
                photographer.Shoot(picture + "_d", at + Quaternion.Euler(0f, 70f, 0f) * to * .8f + Vector3.up * .15f, at);
                Object.DestroyImmediate(still);
            }

            foreach (string who in new[] { "Player", "Ronin", "Weaver", "Farmer" }) foreach (bool shut in new[] { false, true }) Face(who, shut);

            void Face(string who, bool shut)
            {
                if (!Wanted("face")) return;
                GameObject person = Awake(who, middle, Quaternion.LookRotation(to));
                var body = person.GetComponent<VillagerBody>();
                if (body != null) body.Lids.Set(shut); else person.GetComponent<SwordAnimator>().Lids.Set(shut);
                Vector3 look = person.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * .06f;
                GameObject still = PoseSheet.Freeze(person);
                Object.DestroyImmediate(person);
                photographer.Shoot($"face_{who}_{(shut ? "shut" : "open")}", look + Quaternion.Euler(0f, 18f, 0f) * to * .85f, look);
                Object.DestroyImmediate(still);
            }

            // Somebody in bed, or the bed alone, with the quilt as it is at that moment.
            void Bed(string who, float down)
            {
                if (!Wanted("bed")) return;
                var spot = new GameObject("Bed").transform;
                spot.SetPositionAndRotation(middle, Quaternion.LookRotation(to));
                GameObject mattress = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mattress.transform.SetParent(spot, false);
                mattress.transform.localScale = new Vector3(.96f, .19f, 2f);
                var quilt = Object.Instantiate(Props.Load("Quilt"), spot).GetComponent<QuiltCover>();
                quilt.Follow(down);
                if (who != "")
                {
                    GameObject person = Awake(who, middle, Quaternion.LookRotation(to));
                    var body = person.GetComponent<VillagerBody>();
                    body.Softness = .10f * down;
                    body.Quilt = quilt;
                    body.Show(Activity.Sleep, down, 0f);
                    PoseSheet.Freeze(person).transform.SetParent(spot, true);
                    Object.DestroyImmediate(person);
                }
                Vector3 look = middle + Vector3.up * .25f;
                string picture = $"bed_{(who == "" ? "empty" : who)}_{down * 100f:0}";
                photographer.Shoot(picture + "_a", look + Quaternion.Euler(0f, 40f, 0f) * to * 3.8f + Vector3.up * 1.5f, look);
                photographer.Shoot(picture + "_b", look + Quaternion.Euler(0f, 90f, 0f) * to * 3.8f + Vector3.up * .15f, look);
                photographer.Shoot(picture + "_c", look + Quaternion.Euler(0f, 150f, 0f) * to * 3.1f + Vector3.up * 1.5f, look);
                photographer.Shoot(picture + "_d", look - to * .55f + Quaternion.Euler(0f, 120f, 0f) * to * 1.5f + Vector3.up * .75f, look - to * .55f);
                Object.DestroyImmediate(spot.gameObject);
            }

            void Sit(SeatKind kind, float down)
            {
                if (!Wanted("player")) return;
                GameObject person = Awake("Player", middle, Quaternion.LookRotation(to));
                person.GetComponent<SwordAnimator>().Show(kind, down);
                Debug.Log($"SIT {kind} {down}: {person.GetComponent<SwordAnimator>().Joints.Worst:0.0} at {person.GetComponent<SwordAnimator>().Joints.WorstJoint}");
                GameObject still = PoseSheet.Freeze(person);
                foreach (Transform steel in new[] { person.GetComponent<SwordAnimator>().Sword, person.GetComponent<SwordAnimator>().Scabbard }) steel.SetParent(still.transform, true);
                Object.DestroyImmediate(person);
                GameObject bench = null;
                if (kind == SeatKind.Bench) (bench = Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/Bench.prefab"))).transform.SetPositionAndRotation(middle - to * .57f, Quaternion.LookRotation(to));
                Vector3 look = middle + Vector3.up * .45f;
                string picture = $"player_{kind}_{down * 100f:0}";
                photographer.Shoot(picture + "_a", look + Quaternion.Euler(0f, 30f, 0f) * to * 3.8f + Vector3.up * .7f, look);
                photographer.Shoot(picture + "_b", look + Quaternion.Euler(0f, -115f, 0f) * to * 3.8f + Vector3.up * .6f, look);
                Object.DestroyImmediate(still);
                if (bench != null) Object.DestroyImmediate(bench);
            }

            for (int step = 0; step < 4; step++) Shoot("boy_runs_" + step, "Boy", Activity.Play, 0f, 1f + step * .12f);
        }

        internal static GameObject Awake(string who, Vector3 place, Quaternion facing)
        {
            GameObject person = Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/{who}.prefab"), place, facing);
            foreach (System.Type part in new[] { typeof(CharacterMotor), typeof(Combatant), typeof(BodyAnimator), typeof(SwordAnimator), typeof(VillagerBody), typeof(GarmentCloth), typeof(HangingCloth) })
                if (person.GetComponent(part) != null) PoseSheet.Call(person.GetComponent(part), "Awake");
            var animator = person.GetComponentInChildren<Animator>();
            animator.Rebind();
            for (int i = 0; i < 12; i++) animator.Update(.05f);
            return person;
        }

        /// <summary>A still copy of somebody who stands there, or has walked for so long.</summary>
        private static GameObject Stand(string name, Vector3 place, Quaternion facing, float speed, float seconds)
        {
            GameObject person = Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/{name}.prefab"), place, facing);
            foreach (System.Type part in new[] { typeof(CharacterMotor), typeof(VillagerBody), typeof(GarmentCloth), typeof(HangingCloth) }) PoseSheet.Call(person.GetComponent(part), "Awake");
            var animator = person.GetComponentInChildren<Animator>();
            animator.Rebind();
            for (int i = 0; i < 12; i++) animator.Update(.05f);
            person.GetComponent<VillagerBody>().Show(speed, seconds);
            GameObject still = PoseSheet.Freeze(person);
            Object.DestroyImmediate(person);
            return still;
        }
    }
}
