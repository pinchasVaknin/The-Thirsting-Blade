using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Weapons, characters and scenery prefabs, plus the data assets that describe them.</summary>
    internal static class PrefabSetup
    {
        public static void Apply()
        {
            WeaponDefinition katana = MakeKatana(), kanabo = MakeKanabo(), nodachi = MakeNodachi();
            FabricDefinition cotton = MakeFabric("HeavyCotton", f => { }), linen = MakeFabric("WornLinen", f => { f.weight = .32f; f.stiffness = 170f; f.pleats = 80f; f.rub = 22f; f.fall = 1.9f; });
            // Nobody wears it yet: for a sash or a light cloak, and to see that weight decides how cloth moves.
            MakeFabric("Silk", f => { f.weight = .07f; f.stiffness = 8f; f.pleats = 5f; f.rub = 8f; f.calm = .3f; f.friction = .08f; f.swallows = .2f; f.fall = 1f; });
            RuntimeAnimatorController body = MakeAnimator();
            CharacterDefinition samurai = MakeCharacter("Player", katana, c =>
            {
                c.displayName = "Samurai";
                c.faction = Faction.Player;
                c.parryWindow = .22f;
                c.shiftParry = true;
            });
            CharacterDefinition ronin = MakeCharacter("Ronin", katana, c => { c.health = 120f; c.flowChance = .5f; });
            // The first man the player ever fights: he gives him a little more time.
            MakeCharacter("Jubei", katana, c => { c.displayName = "Jubei"; c.health = 110f; c.flowChance = .32f; c.guardSkill = .5f; c.feintChance = .06f; c.minPause = 1.3f; c.maxPause = 2.9f; });
            MakePerson("Player", "Samurai", samurai, body, typeof(PlayerController), hakama: cotton, gear: Gear.Bag);
            MakePerson("Ronin", "Wanderer", ronin, body, typeof(EnemyController), hakama: linen);
            // Not placed in the world: the same two without clothes, for the motion editor, where nothing may hide a wrong joint; and bodies for checks.
            MakePerson("Bare_Player", "Body", samurai, body, typeof(PlayerController), "suit_blue");
            MakePerson("Bare_Ronin", "Body", ronin, body, typeof(EnemyController), "suit_red");
            MakePerson("Body", "Body", MakeCharacter("Body", katana, c => { }), body, typeof(EnemyController));
            MakePerson("Dressed_Ronin", "Ronin", ronin, body, typeof(EnemyController), hakama: cotton);
            // People of the village: no sword, no fight.
            Props.MakePrefabs();
            Props.MakeBow();
            Props.MakeBag();
            // The band on the road. The young one is rash and guards badly; the old one waits for a mistake; the leader is the best of them.
            MakePerson("BanditYoung", "BanditYoung", MakeCharacter("BanditYoung", katana, c => { c.displayName = "Bandit"; c.health = 70f; c.heals = 0f; c.yieldsBelow = .3f; c.guardSkill = .3f; c.reactionTime = .30f; c.feintChance = .04f; c.flowChance = .35f; c.minPause = 1.5f; c.maxPause = 2.9f; c.opportunism = 1.4f; c.flanks = .45f; }), body, typeof(Bandit), hakama: linen, gear: root => Gear.Scarf(root, "FaceScarf"));
            MakePerson("BanditOld", "BanditOld", MakeCharacter("BanditOld", kanabo, c => { c.displayName = "Bandit"; c.health = 85f; c.heals = 0f; c.yieldsBelow = .3f; c.guardSkill = .5f; c.reactionTime = .25f; c.feintChance = .10f; c.flowChance = .2f; c.minPause = 2.4f; c.maxPause = 4.4f; c.opportunism = 4f; c.flanks = .9f; }), body, typeof(Bandit), hakama: linen);
            MakePerson("GuardYoung", "GuardYoung", MakeCharacter("GuardYoung", MakeNaginata(), c => { c.displayName = "Young guard"; c.health = 80f; c.heals = 0f; c.yieldsBelow = .3f; c.guardSkill = .4f; c.reactionTime = .27f; c.feintChance = .05f; c.flowChance = .3f; c.minPause = 1.4f; c.maxPause = 2.8f; c.opportunism = 1.6f; c.flanks = .4f; }), body, typeof(Bandit), hakama: linen);
            MakePerson("GuardOld", "GuardOld", MakeCharacter("GuardOld", katana, c => { c.displayName = "Old guard"; c.health = 65f; c.heals = 0f; c.yieldsBelow = .4f; c.guardSkill = .65f; c.reactionTime = .24f; c.feintChance = .08f; c.flowChance = .15f; c.minPause = 2.8f; c.maxPause = 4.8f; c.opportunism = 3f; c.flanks = .7f; }), body, typeof(Bandit), hakama: linen);
            MakePerson("BanditBoss", "BanditBoss", MakeCharacter("BanditBoss", nodachi, c => { c.displayName = "Leader of the bandits"; c.health = 110f; c.heals = 0f; c.yieldsBelow = .25f; c.guardSkill = .6f; c.feintChance = .14f; c.flowChance = .45f; c.minPause = 1.0f; c.maxPause = 2.4f; }), body, typeof(Bandit), hakama: cotton, gear: root => Gear.Mask(root, "OniMask"));
            // The camp of the bandits: the cook waits and hits hard, the other one is quick, the archer hardly knows how to fence.
            MakePerson("CampCook", "CampCook", MakeCharacter("CampCook", katana, c => { c.displayName = "Bandit"; c.health = 80f; c.heals = 0f; c.yieldsBelow = .3f; c.guardSkill = .45f; c.reactionTime = .27f; c.feintChance = .05f; c.flowChance = .2f; c.minPause = 2.2f; c.maxPause = 4.0f; c.opportunism = 2.6f; c.flanks = .7f; }), body, typeof(Bandit), hakama: linen);
            MakePerson("CampGuard", "CampGuard", MakeCharacter("CampGuard", katana, c => { c.displayName = "Bandit"; c.health = 75f; c.heals = 0f; c.yieldsBelow = .3f; c.guardSkill = .5f; c.reactionTime = .25f; c.feintChance = .10f; c.flowChance = .4f; c.minPause = 1.4f; c.maxPause = 2.7f; c.opportunism = 1.6f; c.flanks = .5f; }), body, typeof(Bandit), hakama: linen);
            MakePerson("CampArcher", "CampArcher", MakeCharacter("CampArcher", katana, c => { c.displayName = "Archer"; c.health = 55f; c.heals = 0f; c.yieldsBelow = .35f; c.guardSkill = .3f; c.reactionTime = .31f; c.feintChance = .03f; c.flowChance = .2f; c.minPause = 1.8f; c.maxPause = 3.4f; }), body, typeof(Bandit), hakama: linen);
            // The man with the sandal: he can hold a sword, and has no heart for it. The same one again without it, for the hearth of his father.
            MakePerson("Daikichi", "Daikichi", MakeCharacter("Daikichi", katana, c => { c.displayName = "Daikichi"; c.health = 60f; c.heals = 0f; c.yieldsBelow = .40f; c.guardSkill = .35f; c.reactionTime = .30f; c.feintChance = .02f; c.flowChance = .15f; c.minPause = 2.4f; c.maxPause = 4.4f; c.opportunism = 1.2f; }), body, typeof(Bandit), hakama: linen);
            MakeVillager("DaikichiAtHome", body, linen, .99f, 4f, model: "Daikichi");
            MakeVillager("Farmer", body, linen, .96f, 9f);
            MakeVillager("Weaver", body, cotton, .92f, 1f);
            MakeVillager("Merchant", body, cotton, .97f, 2f);
            MakeVillager("Smith", body, linen, 1.01f, 2f);
            MakeVillager("Grandmother", body, linen, .86f, 13f);
            MakeVillager("Boy", body, linen, .69f, 0f, child: true);
            MakeVillager("Burner", body, linen, .98f, 7f, gear: Gear.Hat);
            MakeVillager("Hunter", body, linen, 1f, 4f, gear: root => Gear.Over(root, "HunterVest"));
            // The village in the forest.
            MakeVillager("Headman", body, linen, .97f, 8f);
            MakeVillager("WellWoman", body, linen, .93f, 3f);
            MakeVillager("Sawyer", body, linen, 1.03f, 3f, gear: Gear.Hat);
            MakeVillager("BlindWoman", body, linen, .83f, 12f);
            MakeVillager("Girl", body, linen, .73f, 0f, child: true);
            MakeVillager("OldRider", body, linen, .99f, 5f, gear: root => { Gear.Over(root, "StrawCape"); Gear.Hat(root); });
            // The guards of the fort. The one of the gate has been a soldier; who goes round outside wears a hat against the rain.
            MakePerson("FortSergeant", "FortSergeant", MakeCharacter("FortSergeant", MakeNaginata(), c => { c.displayName = "Guard of the gate"; c.health = 95f; c.heals = 0f; c.yieldsBelow = 0.25f; c.guardSkill = 0.65f; c.reactionTime = 0.24f; c.feintChance = 0.1f; c.flowChance = 0.3f; c.minPause = 1.6f; c.maxPause = 3.2f; c.opportunism = 2.2f; c.flanks = 0.5f; }), body, typeof(Bandit), hakama: linen);
            MakePerson("FortLong", "FortLong", MakeCharacter("FortLong", katana, c => { c.displayName = "Guard"; c.health = 75f; c.heals = 0f; c.yieldsBelow = 0.3f; c.guardSkill = 0.4f; c.reactionTime = 0.28f; c.feintChance = 0.05f; c.flowChance = 0.35f; c.minPause = 1.5f; c.maxPause = 3.0f; c.opportunism = 1.6f; c.flanks = 0.5f; }), body, typeof(Bandit), hakama: linen);
            MakePerson("FortHeavy", "FortHeavy", MakeCharacter("FortHeavy", kanabo, c => { c.displayName = "Guard"; c.health = 110f; c.heals = 0f; c.yieldsBelow = 0.25f; c.guardSkill = 0.45f; c.reactionTime = 0.28f; c.feintChance = 0.05f; c.flowChance = 0.25f; c.minPause = 2.2f; c.maxPause = 4.0f; c.opportunism = 2.4f; c.flanks = 0.5f; }), body, typeof(Bandit), hakama: linen);
            MakePerson("FortSword", "BanditBoss", MakeCharacter("FortSword", katana, c => { c.displayName = "Guard"; c.health = 85f; c.heals = 0f; c.yieldsBelow = 0.3f; c.guardSkill = 0.6f; c.reactionTime = 0.23f; c.feintChance = 0.14f; c.flowChance = 0.45f; c.minPause = 1.2f; c.maxPause = 2.5f; c.opportunism = 1.8f; c.flanks = 0.7f; }), body, typeof(Bandit), hakama: linen, dye: "FortSword");
            MakePerson("FortArcher", "BanditYoung", MakeCharacter("FortArcher", katana, c => { c.displayName = "Archer"; c.health = 60f; c.heals = 0f; c.yieldsBelow = 0.35f; c.guardSkill = 0.3f; c.reactionTime = 0.3f; c.feintChance = 0.03f; c.flowChance = 0.2f; c.minPause = 1.8f; c.maxPause = 3.4f; c.opportunism = 1.5f; c.flanks = 0.4f; }), body, typeof(Bandit), hakama: linen, dye: "FortArcher");
            MakePerson("FortRounder", "FortLong", MakeCharacter("FortRounder", katana, c => { c.displayName = "Guard"; c.health = 70f; c.heals = 0f; c.yieldsBelow = 0.3f; c.guardSkill = 0.4f; c.reactionTime = 0.28f; c.feintChance = 0.05f; c.flowChance = 0.3f; c.minPause = 1.6f; c.maxPause = 3.2f; c.opportunism = 1.6f; c.flanks = 0.5f; }), body, typeof(Bandit), hakama: linen, dye: "FortRounder", gear: Gear.Hat);
            // Who lives in the fort without a weapon.
            MakeVillager("FortKeeper", body, linen, .93f, 3f);
            MakeVillager("FortGroom", body, linen, .90f, 10f);
            MakeVillager("FortGambler", body, cotton, .98f, 1f);
            MakeVillager("FortWinner", body, cotton, 1f, 2f);
            MakeVillager("FortDrinker", body, linen, .98f, 6f);
            MakeVillager("YoungRen", body, cotton, .88f, 0f);
            MakeVillager("Shigen", body, cotton, .97f, 0f);
            AssetDatabase.SaveAssets();
            Props.MakeQuilt();
            MakeScenery();
            MakeStrawMan(katana);
            AssetDatabase.SaveAssets();
        }

        /// <summary>He is a fighter with his arms for a weapon: slow, so that the blow can be seen coming, and it only shoves.</summary>
        private static void MakeStrawMan(WeaponDefinition katana)
        {
            var arms = ScriptableObject.CreateInstance<WeaponDefinition>();
            (arms.bladePrefab, arms.scabbardPrefab, arms.bladeLength) = (katana.bladePrefab, katana.scabbardPrefab, 1.14f);
            (arms.damage, arms.thrustDamage, arms.guardPressure, arms.staminaCost) = (0f, 0f, 3f, 0f);
            (arms.windup, arms.flowWindup, arms.loadedWindup, arms.strike, arms.recovery) = (1.05f, 1.05f, 1.05f, .46f, .8f);
            arms = Paths.Save(arms, Paths.Data + "/StrawArms.asset");
            CharacterDefinition straw = MakeCharacter("StrawMan", arms, c => { c.displayName = "Straw man"; c.bleeds = false; c.health = c.balance = c.stamina = 1e6f; });
            var root = new GameObject("Straw man") { layer = Layers.CharacterIndex };
            var capsule = root.AddComponent<CharacterController>();
            (capsule.height, capsule.radius, capsule.center) = (1.6f, .22f, new Vector3(0f, .85f, 0f));
            root.AddComponent<CharacterMotor>();
            Paths.Wire(root.AddComponent<Combatant>(), ("definition", straw));
            var turns = new GameObject("Turns").transform;
            turns.SetParent(root.transform, false);
            PrefabUtility.InstantiatePrefab(Props.Load("StrawMan"), turns);
            Paths.Wire(root.AddComponent<StrawMan>(), ("turns", turns));
            var seen = root.AddComponent<LODGroup>();
            seen.SetLODs(new[] { new LOD(.02f, turns.GetComponentsInChildren<Renderer>()) });
            (seen.fadeMode, seen.animateCrossFading) = (LODFadeMode.CrossFade, true);
            seen.RecalculateBounds();
            SavePrefab(root, "PracticeMan");
        }

        private static WeaponDefinition MakeKatana()
        {
            var definition = ScriptableObject.CreateInstance<WeaponDefinition>();
            definition.bladePrefab = Wrap("Katana");
            definition.scabbardPrefab = Wrap("Saya");
            return Paths.Save(definition, Paths.Data + "/Katana.asset");
        }

        /// <summary>A club of oak and iron. It is slow, but no guard stands firm against it. It has no scabbard.</summary>
        private static WeaponDefinition MakeKanabo()
        {
            var w = ScriptableObject.CreateInstance<WeaponDefinition>();
            (w.bladePrefab, w.bladeLength, w.leftGrip) = (Wrap("Kanabo"), .86f, .27f);
            (w.damage, w.thrustDamage, w.guardPressure, w.staminaCost) = (13f, 7f, 25f, 25f);
            (w.windup, w.flowWindup, w.loadedWindup, w.strike, w.recovery) = (.80f, .66f, .62f, .28f, .85f);
            return Paths.Save(w, Paths.Data + "/Kanabo.asset");
        }

        /// <summary>A sword a hand and a half longer than others, on a long handle.</summary>
        private static WeaponDefinition MakeNodachi()
        {
            var w = ScriptableObject.CreateInstance<WeaponDefinition>();
            (w.bladePrefab, w.scabbardPrefab, w.bladeLength, w.leftGrip) = (Wrap("Nodachi"), Wrap("NodachiSaya"), .90f, .285f);
            (w.damage, w.thrustDamage, w.guardPressure, w.staminaCost) = (14f, 14f, 22f, 18f);
            (w.windup, w.flowWindup, w.loadedWindup, w.strike, w.recovery) = (.56f, .42f, .38f, .24f, .52f);
            return Paths.Save(w, Paths.Data + "/Nodachi.asset");
        }

        /// <summary>Puts a weapon model under a root whose +Z runs along the blade.</summary>
        private static GameObject Wrap(string model)
        {
            var root = new GameObject(model);
            var child = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/{model}.fbx"), root.transform);
            Bounds bounds = child.GetComponentInChildren<Renderer>().bounds;
            if (bounds.center.z < 0f) child.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * child.transform.localRotation;
            return SavePrefab(root, model);
        }

        private static FabricDefinition MakeFabric(string name, System.Action<FabricDefinition> tune)
        {
            var fabric = ScriptableObject.CreateInstance<FabricDefinition>();
            tune(fabric);
            return Paths.Save(fabric, $"{Paths.Data}/{name}.asset");
        }

        internal static CharacterDefinition MakeCharacter(string name, WeaponDefinition weapon, System.Action<CharacterDefinition> tune)
        {
            var c = ScriptableObject.CreateInstance<CharacterDefinition>();
            c.weapon = weapon;
            tune(c);
            return Paths.Save(c, $"{Paths.Data}/{name}.asset");
        }

        private static RuntimeAnimatorController MakeAnimator()
        {
            string path = Paths.Settings + "/Humanoid.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Duel", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "Half", type = AnimatorControllerParameterType.Float, defaultFloat = .5f });
            controller.AddParameter(new AnimatorControllerParameter { name = "PlayRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

            AnimatorState move = controller.CreateBlendTreeInController("Move", out BlendTree root);
            root.blendParameter = "Duel";
            root.useAutomaticThresholds = false;
            Legs(root.CreateBlendTreeChild(0f), "Idle_Relaxed", "Walk_Relaxed", 1.55f);
            Legs(root.CreateBlendTreeChild(1f), "Idle_Aiming", "Walk_Aiming", 1.6f);
            move.speedParameterActive = true;
            move.speedParameter = "PlayRate";

            AnimatorState death = controller.layers[0].stateMachine.AddState("Death");
            death.motion = Clip("Death_Stand_00");
            controller.layers[0].stateMachine.defaultState = move;
            return controller;
        }

        private static void Legs(BlendTree tree, string idle, string walk, float walkSpeed)
        {
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip(idle), 0f);
            Even(tree.CreateBlendTreeChild(walkSpeed), walk);
            Even(tree.CreateBlendTreeChild(4.4f), "Run_Relaxed");
        }

        /// <summary>The recorded steps limp: the hips drop on one side only. Mixed half and half with their own mirror image, half a cycle later, left and right become the same.</summary>
        private static void Even(BlendTree tree, string clip)
        {
            tree.name = clip;
            tree.blendParameter = "Half";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip(clip), 0f);
            tree.AddChild(Clip(clip), 1f);
            ChildMotion[] both = tree.children;
            both[1].mirror = true;
            both[1].cycleOffset = .5f;
            tree.children = both;
        }

        /// <summary>How high the soles hang above the origin of the model: the shared skeleton leaves room for sandals, and bare feet do not fill it.</summary>
        private static float Soles(GameObject visual)
        {
            float lowest = float.MaxValue;
            foreach (SkinnedMeshRenderer skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                foreach (Vector3 point in mesh.vertices) lowest = Mathf.Min(lowest, skin.transform.TransformPoint(point).y - visual.transform.position.y);
                Object.DestroyImmediate(mesh);
            }
            return lowest;
        }

        private static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Paths.Animations}/{name}.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));

        /// <summary>What everybody has: the model with its soles on the ground, and a capsule that walks.</summary>
        /// <param name="size">1 is the height of the shared body.</param>
        private static GameObject MakeBody(string name, string model, RuntimeAnimatorController controller, float size, out Animator animator)
        {
            var root = new GameObject(name) { layer = Layers.CharacterIndex };
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/{model}.fbx"), root.transform);
            foreach (Transform t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layers.CharacterIndex;
            foreach (SkinnedMeshRenderer skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.updateWhenOffscreen = false;
            animator = visual.GetComponent<Animator>();
            if (animator.avatar == null || !animator.avatar.isHuman) throw new System.InvalidOperationException(model + " did not import as a humanoid");
            animator.runtimeAnimatorController = controller;
            visual.transform.localScale *= size;
            visual.transform.localPosition = Vector3.down * Soles(visual);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var capsule = root.AddComponent<CharacterController>();
            capsule.height = 1.76f * size;
            capsule.radius = .27f;
            capsule.skinWidth = .03f;
            capsule.center = new Vector3(0f, capsule.height * .5f + capsule.skinWidth, 0f); // the skin rests on the ground, and so do the soles
            capsule.stepOffset = .42f;
            capsule.slopeLimit = 48f;
            root.AddComponent<CharacterMotor>();
            return root;
        }

        private static void Dress(GameObject root, Animator animator, FabricDefinition hakama)
        {
            if (GarmentCloth.IsWornBy(animator)) Paths.Wire(root.AddComponent<GarmentCloth>(), ("animator", animator));
            if (hakama != null && HangingCloth.IsWornBy(animator, "Hakama")) Paths.Wire(root.AddComponent<HangingCloth>(), ("animator", animator), ("fabric", hakama));
        }

        private static Texture2D Lid(string who) => Paths.Load<Texture2D>($"{Paths.Textures}/{(who == "Ronin" ? "Wanderer" : who)}_lid.png");

        private static void MakeVillager(string name, RuntimeAnimatorController controller, FabricDefinition hakama, float size, float stoop, bool child = false, string model = null, System.Action<GameObject> gear = null)
        {
            model ??= name;
            GameObject root = MakeBody(name, model, controller, size, out Animator animator);
            Paths.Wire(root.AddComponent<VillagerBody>(), ("animator", animator), ("lid", Lid(model)), ("stoop", stoop));
            Paths.Wire(root.AddComponent<VillagerMind>(), ("bowl", Props.Load("TeaBowl")), ("hammer", Props.Load("Hammer")));
            Paths.Wire(root.GetComponent<CharacterMotor>(), ("acceleration", 6f), ("turnSpeed", 230f)); // nobody here is in a hurry
            Dress(root, animator, hakama);
            if (child) root.GetComponent<CharacterController>().radius = .19f;
            gear?.Invoke(root);
            SavePrefab(root, name);
        }

        private static void MakePerson(string name, string model, CharacterDefinition definition, RuntimeAnimatorController controller, System.Type mind, string suit = null, FabricDefinition hakama = null, System.Action<GameObject> gear = null, string dye = null)
        {
            GameObject root = MakeBody(name, model, controller, 1f, out Animator animator);
            if (suit != null)
                foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                    skin.sharedMaterials = System.Array.ConvertAll(skin.sharedMaterials, m => m.name == "Body_tabi" ? ArtSetup.Material(suit) : m);
            if (dye != null) // the same face in other clothes
                foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                    skin.sharedMaterials = System.Array.ConvertAll(skin.sharedMaterials, m => m.name == model + "_kimono" || m.name == model + "_hakama" ? ArtSetup.Material(dye + m.name.Substring(model.Length)) : m);
            Paths.Wire(root.AddComponent<Combatant>(), ("definition", definition));
            Paths.Wire(root.AddComponent<BodyAnimator>(), ("animator", animator));
            Paths.Wire(root.AddComponent<SwordAnimator>(), ("animator", animator), ("lid", Lid(model)));
            Paths.Wire(root.AddComponent<HurtBody>(), ("animator", animator));
            Dress(root, animator, hakama);
            root.AddComponent<BladeTracer>();
            Paths.Wire(root.AddComponent<BladeTrail>(), ("material", ArtSetup.Material("blade_trail")));
            var source = root.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.minDistance = 2f;
            source.maxDistance = 30f;
            source.playOnAwake = false;
            Paths.Wire(root.AddComponent<CharacterSounds>(), ("steps", Sounds("step_0", "step_1", "step_2")), ("swings", Sounds("swing_0", "swing_1")), ("draw", Sound("draw")));
            Paths.Wire(root.AddComponent<Kicker>(), ("thud", Sound("straw_thud")));
            if (mind == typeof(Bandit)) Paths.Wire(root.AddComponent<Bleeding>(), ("blood", ArtSetup.Material("blood_on_ground")));
            root.AddComponent(mind);
            gear?.Invoke(root);
            SavePrefab(root, name);
        }

        public static AudioClip Sound(string name) => Paths.Load<AudioClip>($"{Paths.Audio}/{name}.wav");
        public static Object[] Sounds(params string[] names) => names.Select(n => (Object)Sound(n)).ToArray();

        public static readonly string[] Pines = { "BlackPine0", "BlackPine1", "BlackPine2" }, Maples = { "RedMaple0", "RedMaple1", "RedMaple2" };

        private static void MakeScenery()
        {
            // First number: how much of the height of the picture a thing fills when its finest version gives way to the next. Chosen with -pops:
            // small enough that nobody sees it happen. Check with -pops and -village after a change.
            foreach (string tree in new[] { "Pine", "Maple", "Oak" }) Scenery(tree, .15f, .025f, root => Trunk(root, .14f, 3f));
            foreach (string tree in Pines.Concat(Maples)) Scenery(tree, .225f, .025f, root => Trunk(root, .30f, 3f));
            foreach (string bamboo in new[] { "Bamboo0", "Bamboo1" }) Scenery(bamboo, .175f, .03f, root => Trunk(root, .45f, 4f));
            foreach (string rock in new[] { "Rock0", "Rock1", "Rock2" }) Scenery(rock, .06f, .02f, MeshShape);
            Scenery("House", .08f, .01f, MeshShape);
            Scenery("Minka", .16f, .008f, null);
            foreach (string house in new[] { "Cottage0", "Cottage1", "Shop", "Smithy", "Storehouse", "Barn", "PracticeHouse" }) Scenery(house, .16f, .008f, null);
            foreach (string house in new[] { "BurnerHut", "HunterHut", "RuinedHouse", "ForestHouse0", "ForestHouse1", "ForestHall" }) Scenery(house, .16f, .014f, null);
            foreach (string thing in new[] { "Kiln", "WoodPile", "MushroomLogs", "SawPlace", "ShingleBlock", "WheelSign", "SkinFrame", "CapsizedCart", "SpilledLoad" }) Scenery(thing, .073f, .015f, null);
            Scenery("Bench", .06f, .017f, null);
            foreach (string thing in new[] { "Well", "VillageGate", "BrushFence", "StrawRack", "Cart", "Crops" }) Scenery(thing, .073f, .02f, null);
            Scenery("CageCart", .073f, .015f, null);
            foreach (string thing in new[] { "TradeGoods", "CampFire", "CampBed", "Hitch", "Grave", "Bridge", "Hokora", "TollHut" }) Scenery(thing, .073f, .015f, null);
            Scenery("WatchPost", .10f, .012f, null);
            foreach (string thing in new[] { "BrushShelter", "StolenRice", "FallenTrunk", "ArcheryTarget" }) Scenery(thing, .073f, .015f, null);
            foreach (string low in new[] { "FireBasket", "StolenGoods" }) Scenery(low, .050f, .012f, null);
            foreach (string small in new[] { "ArrowChest", "ArrowChestLid" }) Scenery(small, .030f, .009f, null);
            MakeCoffer("ArrowCoffer", Game.Core.Hoard.Bandits, "ArrowChest", "ArrowChestLid", .54f, .20f, .28f, "ArrowBundle", new Vector3(.01f, .034f, 0f), 90f);
            Scenery("TollTable", .05f, .015f, null);
            // As high as a house and more: gone where the mist of the wood (WoodMist) is thick.
            foreach ((string cedar, float thick) in new[] { ("Cedar0", .46f), ("Cedar1", .37f), ("Cedar2", .68f) }) Scenery(cedar, .75f, .175f, root => { Trunk(root, thick, 6f); PlainShadow(root); });
            MakeHorse();
            foreach (string thing in new[] { "SchoolGate", "SchoolWall", "SchoolLeaf", "TollGate", "TollLeaf", "TollBar", "TollWall", "TollBreach", "ForestGate", "Palisade" }) Scenery(thing, .073f, .01f, null);
            foreach (string great in new[] { "FortGate", "FortTower", "FortTowerBurnt", "FortKeep", "FortHall", "FortTavern", "FortStable" }) Scenery(great, .20f, .008f, null);
            foreach (string wall in new[] { "FortStone", "FortCorner", "FortWall", "FortWallBroken", "FortWallBurnt", "FortInnerGate", "FortRuin", "FortBanner", "FortTent", "FortTentGreat" }) Scenery(wall, .10f, .010f, null);
            Scenery("Mugwort", .054f, .012f, null);
            foreach (string small in new[] { "Strongbox", "StrongboxLid" }) Scenery(small, .024f, .008f, null);
            Scenery("CoinString", .0055f, .002f, null);
            foreach (string small in new[] { "KeepBox", "KeepBoxLid" }) Scenery(small, .012f, .004f, null);
            Scenery("Keepsakes", .004f, .001f, null);
            foreach (string small in new[] { "Comb", "Scroll" }) Scenery(small, .004f, .001f, null);
            MakeCoffer("Coffer", Game.Core.Hoard.Camp, "Strongbox", "StrongboxLid", .30f, .19f, .30f, "CoinString", new Vector3(.03f, .035f, .02f));
            MakeCoffer("KeepsakeBox", Game.Core.Hoard.Ruin, "KeepBox", "KeepBoxLid", .17f, .115f, .15f, "Keepsakes", new Vector3(.01f, .078f, 0f), 24f);
            Scenery("Stall", .067f, .02f, root => { Box(root, new Vector3(.95f, .17f, 0f), new Vector3(.6f, .34f, 1f)); Box(root, new Vector3(-.98f, .2f, 0f), new Vector3(.6f, .4f, 1f)); });
            Scenery("Torii", 0f, .01f, root => { Post(root, -1.97f); Post(root, 1.97f); Box(root, new Vector3(0f, 4.1f, 0f), new Vector3(5.4f, 1.4f, .3f)); });
            Scenery("StoneLantern", 0f, .02f, root => Box(root, new Vector3(0f, .95f, 0f), new Vector3(.55f, 1.9f, .55f)));
            Scenery("BambooFence", 0f, .02f, root => Box(root, new Vector3(0f, .6f, 0f), new Vector3(2.6f, 1.2f, .16f)));
            Scenery("Bush", 0f, .035f, null);
            Scenery("Fern", 0f, .045f, null);
            foreach (string fern in new[] { "WoodFern0", "WoodFern1" }) Scenery(fern, .050f, .022f, root => { foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; });
            Scenery("GrassTuft", 0f, 0f, null);
        }

        /// <summary>The strongbox with its lid on it, hung at the back edge.</summary>
        /// <summary>A box, its lid at the back edge and what is seen in it: to be put anywhere (<see cref="Coffer"/>).</summary>
        /// <param name="high">Where the lid lies.</param>
        /// <param name="lies">Where the thing lies in it.</param>
        private static void MakeCoffer(string name, Game.Core.Hoard hoard, string box, string lid, float half, float deep, float high, string thing, Vector3 lies, float turned = 0f)
        {
            var root = new GameObject(name);
            PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{box}.prefab"), root.transform);
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform);
            hinge.localPosition = new Vector3(0f, high, -deep);
            PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{lid}.prefab"), hinge);
            var inside = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{thing}.prefab"), root.transform);
            inside.transform.localPosition = lies;
            inside.transform.localRotation = Quaternion.Euler(0f, turned, 0f);
            Paths.Wire(root.AddComponent<Coffer>(), ("place", hoard.Place), ("hinge", hinge), ("inside", inside), ("creak", Sound("wood_creak")), ("half", half), ("lid", deep * 2f));
            SavePrefab(root, name);
        }

        /// <summary>A curved blade on a staff: it reaches further than a sword, and is slower to come back.</summary>
        private static WeaponDefinition MakeNaginata()
        {
            var w = ScriptableObject.CreateInstance<WeaponDefinition>();
            (w.bladePrefab, w.bladeLength, w.leftGrip) = (Wrap("Naginata"), 1.12f, .30f);
            (w.damage, w.thrustDamage, w.guardPressure, w.staminaCost) = (12f, 13f, 17f, 17f);
            (w.windup, w.flowWindup, w.loadedWindup, w.strike, w.recovery) = (.62f, .48f, .44f, .25f, .60f);
            return Paths.Save(w, Paths.Data + "/Naginata.asset");
        }

        private static void MakeHorse()
        {
            var root = new GameObject("Horse");
            var child = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/Horse.fbx"), root.transform);
            PrefabUtility.UnpackPrefabInstance(child, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (child.TryGetComponent(out LODGroup imported)) Object.DestroyImmediate(imported);
            Transform Bone(string name) => child.GetComponentsInChildren<Transform>().First(t => t.name == name);
            Renderer[] skins = child.GetComponentsInChildren<Renderer>().OrderBy(r => r.name).ToArray();
            var group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.SetLODs(new[] { new LOD(.095f, new[] { skins[0] }), new LOD(.040f, new[] { skins[1] }), new LOD(.012f, new[] { skins[2] }) });
            group.RecalculateBounds();
            Paths.Wire(root.AddComponent<Horse>(), ("chest", Bone("Chest")), ("neck", Bone("Neck")), ("head", Bone("Head")), ("ears", new Object[] { Bone("EarL"), Bone("EarR") }),
                ("tail", new Object[] { Bone("Tail0"), Bone("Tail1"), Bone("Tail2") }), ("skins", skins.Cast<Object>().ToArray()));
            Box(root, new Vector3(0f, .8f, .1f), new Vector3(.6f, 1.6f, 2.2f));
            SavePrefab(root, "Horse");
        }

        private static void Scenery(string model, float lodSwitch, float cull, System.Action<GameObject> shape)
        {
            var root = new GameObject(model);
            var child = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/{model}.fbx"), root.transform);
            PrefabUtility.UnpackPrefabInstance(child, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (child.TryGetComponent(out LODGroup imported)) Object.DestroyImmediate(imported);
            foreach (MeshRenderer plain in child.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("_Solid")).ToArray()) // not to be seen: it stops people and the camera
            {
                plain.gameObject.AddComponent<MeshCollider>().sharedMesh = plain.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(plain);
            }
            Renderer[] renderers = child.GetComponentsInChildren<Renderer>().OrderBy(r => r.name).ToArray();
            if (model == "GrassTuft") // terrain details want the mesh on the root object
            {
                root.AddComponent<MeshFilter>().sharedMesh = child.GetComponentInChildren<MeshFilter>().sharedMesh;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = renderers[0].sharedMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Object.DestroyImmediate(child);
                SavePrefab(root, model);
                return;
            }
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(renderers.Length > 2
                ? new[] { new LOD(lodSwitch, new[] { renderers[0] }), new LOD(lodSwitch * .4f, new[] { renderers[1] }), new LOD(cull, new[] { renderers[2] }) }
                : renderers.Length > 1
                ? new[] { new LOD(lodSwitch, new[] { renderers[0] }), new LOD(cull, new[] { renderers[1] }) }
                : new[] { new LOD(cull, new[] { renderers[0] }) });
            // One version dissolves into the next within a moment, instead of leaping.
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.RecalculateBounds();
            shape?.Invoke(root);
            SavePrefab(root, model);
        }

        /// <summary>
        /// In a wood the shadows cost more than all else in the picture: every crown is drawn once more for each part of the shadow map. So the farthest version alone casts them, whichever is seen.
        /// </summary>
        private static void PlainShadow(GameObject root)
        {
            var group = root.GetComponent<LODGroup>();
            LOD[] versions = group.GetLODs();
            GameObject plain = Object.Instantiate(versions[versions.Length - 1].renderers[0].gameObject, versions[0].renderers[0].transform.parent);
            plain.name = "Shadow";
            var shadow = plain.GetComponent<Renderer>();
            shadow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            foreach (LOD version in versions) version.renderers[0].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the farthest is seen only beyond all shadows
            for (int i = 0; i + 1 < versions.Length; i++) versions[i].renderers = new[] { versions[i].renderers[0], shadow };
            group.SetLODs(versions);
        }

        private static void Trunk(GameObject root, float radius, float height)
        {
            var c = root.AddComponent<CapsuleCollider>();
            c.radius = radius;
            c.height = height;
            c.center = new Vector3(0f, height * .5f, 0f);
        }

        private static void Post(GameObject root, float x)
        {
            var c = root.AddComponent<CapsuleCollider>();
            c.radius = .22f;
            c.height = 4.6f;
            c.center = new Vector3(x, 2.2f, 0f);
        }

        private static void Box(GameObject root, Vector3 center, Vector3 size)
        {
            var c = root.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
        }

        private static void MeshShape(GameObject root)
        {
            MeshFilter filter = root.GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).Last();
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
        }

        private static GameObject SavePrefab(GameObject root, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
