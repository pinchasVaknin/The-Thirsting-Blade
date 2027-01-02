using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>The scene that never unloads: player, camera, sky, light, sound and interface. Regions stream in around it.</summary>
    internal static class MainScene
    {
        public const string SceneName = "Main";

        public static void Build(params string[] regionPaths)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene unloads unused assets, so regions are loaded only now.
            Object[] regions = System.Array.ConvertAll(regionPaths, path => (Object)Paths.Load<RegionDefinition>(path));
            Light sun = MakeLight();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>(Paths.Prefabs + "/Player.prefab"));
            player.transform.position = ValeRegion.PlayerStart;
            var combatant = player.GetComponent<Combatant>();

            var view = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            view.gameObject.AddComponent<AudioListener>();
            view.nearClipPlane = .12f;
            view.farClipPlane = 260f;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            view.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var systems = new GameObject("Systems");
            Volume look = MakeVolume("Look", 0f, 1f, profile =>
            {
                profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
                var color = profile.Add<ColorAdjustments>(true);
                color.postExposure.Override(.55f);
                color.contrast.Override(8f);
                color.saturation.Override(6f);
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(1.05f);
                bloom.intensity.Override(.35f);
                bloom.scatter.Override(.6f);
                bloom.downscale.Override(BloomDownscaleMode.Quarter);
                bloom.maxIterations.Override(4);
                profile.Add<Vignette>(true).intensity.Override(.2f);
            });
            Volume snapshot = MakeVolume("SnapshotLook", 10f, 0f, profile =>
            {
                var focus = profile.Add<DepthOfField>(true);
                focus.mode.Override(DepthOfFieldMode.Gaussian);
                focus.gaussianStart.Override(9f);
                focus.gaussianEnd.Override(20f);
                focus.gaussianMaxRadius.Override(1f);
                profile.Add<Vignette>(true).intensity.Override(.38f);
            });
            look.transform.SetParent(systems.transform);
            snapshot.transform.SetParent(systems.transform);

            var rig = systems.AddComponent<CameraRig>();
            Paths.Wire(rig, ("view", view), ("player", combatant), ("snapshotLook", snapshot));
            Paths.Wire(systems.AddComponent<EncounterDirector>(), ("cameraRig", rig));
            Paths.Wire(player.GetComponent<PlayerController>(), ("cameraRig", rig));
            systems.AddComponent<GameTime>();
            systems.AddComponent<FrameMeter>();

            Paths.Wire(systems.AddComponent<ContactEffects>(),
                ("sparks", Burst("Sparks", "sparks", .012f, .035f, 2.5f, 7f, .35f, 1.2f, true)),
                ("blood", Burst("Blood", "blood", .02f, .06f, .8f, 3f, .5f, 1.6f, false)),
                ("flash", Burst("Flash", "sparks", .45f, .6f, 0f, .01f, .10f, 0f, false)),
                ("clashes", PrefabSetup.Sounds("clash_0", "clash_1", "clash_2")), ("parry", PrefabSetup.Sound("parry")), ("hit", PrefabSetup.Sound("hit")),
                ("opened", PrefabSetup.Sound("opened")), ("decisive", PrefabSetup.Sound("decisive")), ("cameraRig", rig),
                ("straw", Burst("Straw", "straw_bits", .008f, .022f, .6f, 2.4f, .9f, 1.1f, true)), ("thud", PrefabSetup.Sound("straw_thud")), ("knock", PrefabSetup.Sound("wood_knock")));

            var streamer = systems.AddComponent<RegionStreamer>();
            Paths.Wire(streamer, ("regions", regions), ("player", player.transform));
            var hud = new GameObject("Hud").AddComponent<Hud>();
            Sprite mark = Paths.Load<Sprite>(Paths.Textures + "/mark.png");
            Sprite book = Paths.Load<Sprite>(Paths.Textures + "/book.png");
            Paths.Wire(hud, ("player", combatant), ("view", view), ("life", ArtSetup.Material("life")), ("shards", Paths.Load<TextAsset>(Paths.Textures + "/life_shards.txt")), ("way", mark), ("book", book), ("aim", Paths.Load<Sprite>(Paths.Textures + "/aim.png")),
                ("found", new Object[] { Paths.Load<Sprite>(Paths.Textures + "/found_key.png"), Paths.Load<Sprite>(Paths.Textures + "/found_old_knife.png"), Paths.Load<Sprite>(Paths.Textures + "/found_hunter_knife.png"), Paths.Load<Sprite>(Paths.Textures + "/found_wolf_pelt.png"), Paths.Load<Sprite>(Paths.Textures + "/found_bear_pelt.png"), Paths.Load<Sprite>(Paths.Textures + "/found_fang.png"), Paths.Load<Sprite>(Paths.Textures + "/found_meat.png"), Paths.Load<Sprite>(Paths.Textures + "/found_token.png"), Paths.Load<Sprite>(Paths.Textures + "/found_bow.png"), Paths.Load<Sprite>(Paths.Textures + "/found_arrows.png"), Paths.Load<Sprite>(Paths.Textures + "/found_coins.png"), Paths.Load<Sprite>(Paths.Textures + "/found_comb.png"), Paths.Load<Sprite>(Paths.Textures + "/found_sandal.png"), Paths.Load<Sprite>(Paths.Textures + "/found_map.png") }));
            var menu = new GameObject("Menu").AddComponent<Menu>();
            var map = new GameObject("Map").AddComponent<MapView>();
            Paths.Wire(map, ("player", player.GetComponent<PlayerController>()), ("hud", hud), ("menu", menu), ("region", regions[0]), ("forest", Paths.Load<RegionDefinition>(Chart.ForestPath)), ("chart", ArtSetup.Material("chart")), ("paper", Paths.Load<Texture2D>(Paths.Textures + "/chart_paper.png")), ("mark", mark), ("book", book));
            var talk = systems.AddComponent<TalkDirector>();
            Paths.Wire(talk, ("player", player.GetComponent<PlayerController>()), ("hud", hud), ("cameraRig", rig));
            var session = systems.AddComponent<GameSession>();
            Paths.Wire(session, ("streamer", streamer), ("player", combatant), ("hud", hud));
            var practice = systems.AddComponent<Practice>();
            Paths.Wire(practice, ("player", player.GetComponent<PlayerController>()), ("hud", hud), ("talk", talk), ("cameraRig", rig), ("wooden", Props.Load("Bokken")), ("learned", PrefabSetup.Sound("opened")));
            Paths.Wire(systems.AddComponent<PracticeWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("practice", practice), ("talk", talk), ("hud", hud));
            var ambush = systems.AddComponent<Ambush>();
            Paths.Wire(ambush, ("player", player.GetComponent<PlayerController>()), ("session", session), ("talk", talk), ("hud", hud),
                ("bow", Props.Load("BowAndQuiver")), ("ropeTurn", Props.Load("RopeTurn")), ("ropeKnot", Props.Load("RopeKnot")),
                ("men", new Object[] { Props.Load("BanditYoung"), Props.Load("BanditOld"), Props.Load("BanditBoss") }), ("pulls", PrefabSetup.Sound("wood_creak")), ("drip", PrefabSetup.Sound("drip")), ("bloodRises", PrefabSetup.Sound("blood_rises")), ("heartbeat", PrefabSetup.Sound("heartbeat")),
                ("crack", ArtSetup.Material("crack")), ("wetBlood", ArtSetup.Material("wet_blood")));
            Paths.Wire(systems.AddComponent<BanditWatch>(), ("player", player.GetComponent<PlayerController>()), ("ambush", ambush), ("talk", talk), ("hud", hud));
            var story = systems.AddComponent<StoryDirector>();
            Paths.Wire(story, ("player", player.GetComponent<PlayerController>()), ("session", session), ("hud", hud), ("talk", talk), ("cameraRig", rig), ("menu", menu), ("map", map), ("sun", sun),
                ("cloth", ArtSetup.Material("black_rag")), ("crack", ArtSetup.Material("crack")), ("wetBlood", ArtSetup.Material("wet_blood")), ("redEyes", Paths.Load<Texture2D>(Paths.Textures + "/Samurai_eye_red.png")),
                ("heartbeat", PrefabSetup.Sound("heartbeat")), ("wakes", PrefabSetup.Sound("sword_wakes")), ("pluck", PrefabSetup.Sound("pluck")), ("lockOpens", PrefabSetup.Sound("lock_opens")), ("cageOpens", PrefabSetup.Sound("cage_opens")),
                ("drip", PrefabSetup.Sound("drip")), ("bloodRises", PrefabSetup.Sound("blood_rises")), ("steelBreaks", PrefabSetup.Sound("steel_breaks")));
            var pair = systems.AddComponent<Ambush>();
            Paths.Wire(pair, ("player", player.GetComponent<PlayerController>()), ("session", session), ("talk", talk), ("hud", hud), ("ropeTurn", Props.Load("RopeTurn")), ("ropeKnot", Props.Load("RopeKnot")),
                ("men", new Object[] { Props.Load("GuardOld"), Props.Load("GuardYoung") }), ("coins", new[] { 11, 7 }), ("ties", "E  Tie him to the wall"), ("pulls", PrefabSetup.Sound("wood_creak")), ("drip", PrefabSetup.Sound("drip")), ("bloodRises", PrefabSetup.Sound("blood_rises")), ("heartbeat", PrefabSetup.Sound("heartbeat")),
                ("crack", ArtSetup.Material("crack")), ("wetBlood", ArtSetup.Material("wet_blood")));
            var gate = systems.AddComponent<TollGate>();
            Paths.Wire(gate, ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("session", session), ("talk", talk), ("hud", hud), ("guards", pair),
                ("leaf", Props.Load("TollLeaf")), ("bar", Props.Load("TollBar")), ("coins", Props.Load("CoinString")), ("opens", PrefabSetup.Sound("gate_opens")), ("knocks", PrefabSetup.Sound("wood_knock")), ("clinks", PrefabSetup.Sound("coins")));
            var three = systems.AddComponent<Ambush>();
            Paths.Wire(three, ("player", player.GetComponent<PlayerController>()), ("session", session), ("talk", talk), ("hud", hud), ("bow", Props.Load("BowAndQuiver")), ("ropeTurn", Props.Load("RopeTurn")), ("ropeKnot", Props.Load("RopeKnot")),
                ("men", new Object[] { Props.Load("CampCook"), Props.Load("CampGuard"), Props.Load("CampArcher") }), ("coins", new[] { 9, 13, 16 }), ("atOnce", true), ("arrows", 6), ("ties", "E  Tie him to the watch post"), ("pulls", PrefabSetup.Sound("wood_creak")), ("drip", PrefabSetup.Sound("drip")), ("bloodRises", PrefabSetup.Sound("blood_rises")), ("heartbeat", PrefabSetup.Sound("heartbeat")),
                ("crack", ArtSetup.Material("crack")), ("wetBlood", ArtSetup.Material("wet_blood")));
            Paths.Wire(systems.AddComponent<SwordCharge>(), ("player", player.GetComponent<PlayerController>()), ("smoke", ArtSetup.Material("smoke")), ("sparks", ArtSetup.Material("sparks")), ("burns", PrefabSetup.Sound("steel_burns")), ("isHot", PrefabSetup.Sound("steel_hot")));
            Paths.Wire(systems.AddComponent<ChargeWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("ambush", ambush));
            var archer = systems.AddComponent<RenArcher>();
            Paths.Wire(archer, ("player", player.GetComponent<PlayerController>()), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("bow", Props.Load("BowAndQuiver")), ("heart", PrefabSetup.Sound("heartbeat")));
            Paths.Wire(systems.AddComponent<BowWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("ambush", ambush), ("archer", archer));
            var camp = systems.AddComponent<BanditCamp>();
            Paths.Wire(camp, ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("session", session), ("talk", talk), ("men", three), ("knocks", PrefabSetup.Sound("wood_knock")));
            Paths.Wire(systems.AddComponent<CampWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("camp", camp));
            var meeting = systems.AddComponent<SandalMeeting>();
            Paths.Wire(meeting, ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("session", session), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("ambush", three), ("man", Props.Load("Daikichi")), ("sandal", Props.Load("SmallSandal")));
            var bear = systems.AddComponent<BearAttack>();
            Paths.Wire(bear, ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("session", session), ("talk", talk), ("hud", hud), ("bear", Props.Load("Bear").GetComponent<BeastFighter>()));
            var wolves = systems.AddComponent<WolvesOfTheRoad>();
            Paths.Wire(wolves, ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("session", session), ("wolf", Props.Load("Wolf").GetComponent<BeastFighter>()));
            var services = systems.AddComponent<LastServices>();
            var flaying = systems.AddComponent<Flaying>();
            Paths.Wire(flaying, ("player", player.GetComponent<PlayerController>()), ("cameraRig", rig), ("hud", hud), ("oldKnife", Props.Load("OldKnife")), ("hunterKnife", Props.Load("HunterKnife")), ("wolfPelt", Props.Load("FoldedWolf")), ("bearPelt", Props.Load("FoldedBear")),
                ("cuts", PrefabSetup.Sound("knife_cuts")), ("folds", PrefabSetup.Sound("cloth_winds")));
            Paths.Wire(systems.AddComponent<LyingGoods>(), ("player", player.GetComponent<PlayerController>()), ("talk", talk), ("hud", hud));
            Paths.Wire(services, ("flaying", flaying), ("player", player.GetComponent<PlayerController>()), ("talk", talk), ("cameraRig", rig), ("hud", hud));
            Paths.Wire(systems.AddComponent<BearWatch>(), ("services", services), ("flaying", flaying), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("bear", bear), ("wolves", wolves));
            var homecoming = systems.AddComponent<Homecoming>();
            Paths.Wire(homecoming, ("player", player.GetComponent<PlayerController>()), ("talk", talk), ("meeting", meeting), ("hoe", Props.Load("Hoe")));
            Paths.Wire(systems.AddComponent<SandalWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("meeting", meeting), ("homecoming", homecoming));
            var folk = systems.AddComponent<ForestFolk>();
            Paths.Wire(folk, ("player", player.GetComponent<PlayerController>()), ("talk", talk), ("leaf", Props.Load("TollLeaf")), ("bar", Props.Load("TollBar")), ("opens", PrefabSetup.Sound("gate_opens")), ("knocks", PrefabSetup.Sound("wood_knock")));
            Paths.Wire(systems.AddComponent<HamletWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("folk", folk));
            var scroll = new GameObject("Scroll").AddComponent<ScrollView>();
            Paths.Wire(scroll, ("player", player.GetComponent<PlayerController>()), ("hud", hud), ("menu", menu), ("look", ArtSetup.Material("scroll_sheet")), ("rustles", PrefabSetup.Sound("cloth_winds")), ("burns", PrefabSetup.Sound("paper_burns")),
                ("films", new[] { "cut", "thrust", "guard", "kick", "charge" }.Select(n => (Object)Paths.Load<Texture2D>($"{Paths.Textures}/film_{n}.png")).ToArray()),
                ("pictures", new[] { "cut", "thrust", "guard", "kick", "charge", "bow", "hunter", "turn", "blot0", "blot1", "blot2", "blot3" }.Select(n => (Object)Paths.Load<Sprite>($"{Paths.Textures}/skill_{n}.png")).ToArray()));
            var bag = new GameObject("Bag").AddComponent<BagView>();
            Paths.Wire(bag, ("player", player.GetComponent<PlayerController>()), ("hud", hud), ("menu", menu), ("cameraRig", rig), ("talk", talk), ("meeting", meeting), ("scroll", scroll), ("bag", Props.Load("Bag")), ("straw", ArtSetup.Material("bag_mat")), ("hem", ArtSetup.Material("bag_strap")), ("paper", ArtSetup.Material("scroll_sheet")),
                ("rolled", Props.Load("Scroll")), ("coins", Props.Load("CoinString")), ("comb", Props.Load("Comb")), ("sandal", Props.Load("SmallSandal")), ("map", Props.Load("FoldedMap")), ("fang", Props.Load("Fang")), ("meat", Props.Load("Meat")), ("wolf", Props.Load("FoldedWolf")), ("bear", Props.Load("FoldedBear")), ("oldKnife", Props.Load("OldKnife")), ("hunterKnife", Props.Load("HunterKnife")),
                ("arrow", Props.Load("Arrow")), ("rustles", PrefabSetup.Sound("cloth_winds")), ("clinks", PrefabSetup.Sound("coins")));
            Paths.Wire(systems.AddComponent<BagWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("bag", bag), ("scroll", scroll));
            var lessons = systems.AddComponent<BowLessons>();
            Paths.Wire(lessons, ("player", player.GetComponent<PlayerController>()), ("talk", talk), ("hud", hud), ("archer", archer), ("bear", bear), ("coins", PrefabSetup.Sound("coins")));
            var atGate = systems.AddComponent<Ambush>();
            Paths.Wire(atGate, ("player", player.GetComponent<PlayerController>()), ("session", session), ("talk", talk), ("hud", hud), ("ropeTurn", Props.Load("RopeTurn")), ("ropeKnot", Props.Load("RopeKnot")),
                ("men", new Object[] { Props.Load("FortSergeant"), Props.Load("FortLong") }), ("coins", new[] { 18, 9 }), ("ties", "E  Tie him to the stable"), ("pulls", PrefabSetup.Sound("wood_creak")), ("drip", PrefabSetup.Sound("drip")), ("bloodRises", PrefabSetup.Sound("blood_rises")), ("heartbeat", PrefabSetup.Sound("heartbeat")),
                ("crack", ArtSetup.Material("crack")), ("wetBlood", ArtSetup.Material("wet_blood")));
            var inYard = systems.AddComponent<Ambush>();
            Paths.Wire(inYard, ("player", player.GetComponent<PlayerController>()), ("session", session), ("talk", talk), ("hud", hud), ("bow", Props.Load("BowAndQuiver")), ("atOnce", true), ("arrows", 8), ("ropeTurn", Props.Load("RopeTurn")), ("ropeKnot", Props.Load("RopeKnot")),
                ("men", new Object[] { Props.Load("FortHeavy"), Props.Load("FortSword"), Props.Load("FortArcher") }), ("coins", new[] { 12, 15, 10 }), ("ties", "E  Tie him to the watch post"), ("pulls", PrefabSetup.Sound("wood_creak")), ("drip", PrefabSetup.Sound("drip")), ("bloodRises", PrefabSetup.Sound("blood_rises")), ("heartbeat", PrefabSetup.Sound("heartbeat")),
                ("crack", ArtSetup.Material("crack")), ("wetBlood", ArtSetup.Material("wet_blood")));
            var goesRound = systems.AddComponent<Ambush>();
            Paths.Wire(goesRound, ("player", player.GetComponent<PlayerController>()), ("session", session), ("talk", talk), ("hud", hud), ("ropeTurn", Props.Load("RopeTurn")), ("ropeKnot", Props.Load("RopeKnot")),
                ("men", new Object[] { Props.Load("FortRounder") }), ("coins", new[] { 8 }), ("ties", "E  Tie him to a tree"), ("pulls", PrefabSetup.Sound("wood_creak")), ("drip", PrefabSetup.Sound("drip")), ("bloodRises", PrefabSetup.Sound("blood_rises")), ("heartbeat", PrefabSetup.Sound("heartbeat")),
                ("crack", ArtSetup.Material("crack")), ("wetBlood", ArtSetup.Material("wet_blood")));
            var fort = systems.AddComponent<FortGuards>();
            Paths.Wire(fort, ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("session", session), ("talk", talk), ("posts", new Object[] { atGate, inYard, goesRound }), ("knocks", PrefabSetup.Sound("wood_knock")));
            Paths.Wire(systems.AddComponent<FortWatch>(), ("guards", fort), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig));
            Paths.Wire(systems.AddComponent<LessonWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("archer", archer), ("bear", bear), ("lessons", lessons));
            Paths.Wire(systems.AddComponent<Savings>(), ("player", player.GetComponent<PlayerController>()), ("talk", talk), ("hud", hud), ("coins", Props.Load("CoinString")));
            Paths.Wire(systems.AddComponent<Chests>(), ("player", player.GetComponent<PlayerController>()), ("talk", talk), ("hud", hud));
            Paths.Wire(systems.AddComponent<ChestWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig));
            Paths.Wire(systems.AddComponent<TollWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("gate", gate));
            var trap = systems.AddComponent<RoadTrap>();
            Paths.Wire(trap, ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("session", session), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("ambush", ambush),
                ("cart", Props.Load("CapsizedCart")), ("load", Props.Load("SpilledLoad")), ("half", Props.Load("ArrowHalf")), ("cutCheek", Paths.Load<Texture2D>(Paths.Textures + "/Samurai_skin_cut.png")), ("grazedCheek", Paths.Load<Texture2D>(Paths.Textures + "/Samurai_skin_grazed.png")),
                ("creaks", PrefabSetup.Sound("wood_creak")), ("knocks", PrefabSetup.Sound("wood_knock")), ("thuds", PrefabSetup.Sound("straw_thud")), ("rings", PrefabSetup.Sound("parry")), ("grazes", PrefabSetup.Sound("pluck")));
            Paths.Wire(systems.AddComponent<RoadWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("trap", trap), ("talk", talk), ("hud", hud), ("cameraRig", rig));
            Paths.Wire(systems.AddComponent<MoveWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("talk", talk), ("hud", hud), ("cameraRig", rig));
            Paths.Wire(systems.AddComponent<StoryWatch>(), ("player", player.GetComponent<PlayerController>()), ("cameraRig", rig), ("story", story), ("talk", talk));
            Paths.Wire(systems.AddComponent<MenuWatch>(), ("player", player.GetComponent<PlayerController>()), ("menu", menu));
            Paths.Wire(systems.AddComponent<PeopleWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("cameraRig", rig));
            Paths.Wire(systems.AddComponent<PopWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("cameraRig", rig));
            Paths.Wire(systems.AddComponent<SelfPlay>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("cameraRig", rig));

            Paths.Wire(systems.AddComponent<ForestWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("cameraRig", rig));
            StoryPlaces.SetFar();
            Paths.Wire(systems.AddComponent<WoodMist>(), ("player", player.transform));
            Paths.Wire(systems.AddComponent<LandSeams>(), ("player", player.transform));
            var horsemanship = systems.AddComponent<Horsemanship>();
            Paths.Wire(horsemanship, ("player", player.GetComponent<PlayerController>()), ("talk", talk), ("hud", hud), ("cameraRig", rig), ("whistle", PrefabSetup.Sound("whistle")), ("winds", PrefabSetup.Sound("cloth_winds")));
            Paths.Wire(systems.AddComponent<RideWatch>(), ("player", player.GetComponent<PlayerController>()), ("streamer", streamer), ("horsemanship", horsemanship), ("talk", talk), ("hud", hud), ("cameraRig", rig));

            var wind = systems.AddComponent<AudioSource>();
            wind.clip = PrefabSetup.Sound("wind");
            wind.loop = true;
            wind.volume = .16f;
            Leaves(view.transform);
            EditorSceneManager.SaveScene(scene, $"{Paths.Scenes}/{SceneName}.unity");
        }

        private static Light MakeLight()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(27f, -128f, 0f);
            sun.color = new Color(1f, .83f, .62f);
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .92f;

            var sky = Paths.Save(new Material(Shader.Find("Skybox/Procedural")), Paths.Materials + "/sky.mat");
            sky.SetFloat("_SunSize", .045f);
            sky.SetFloat("_AtmosphereThickness", 1.25f);
            sky.SetColor("_SkyTint", new Color(.50f, .47f, .46f));
            sky.SetColor("_GroundColor", new Color(.62f, .66f, .72f)); // mist: it is seen between far trees where the land ends
            sky.SetFloat("_Exposure", 1.05f);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.66f, .74f, .90f);
            RenderSettings.ambientEquatorColor = new Color(.60f, .58f, .55f);
            RenderSettings.ambientGroundColor = new Color(.30f, .27f, .22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.66f, .69f, .72f);
            RenderSettings.fogDensity = .0085f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            return sun;
        }

        private static Volume MakeVolume(string name, float priority, float weight, System.Action<VolumeProfile> fill)
        {
            string path = $"{Paths.Settings}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            fill(profile);
            foreach (VolumeComponent part in profile.components) AssetDatabase.AddObjectToAsset(part, profile);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject(name).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = priority;
            volume.weight = weight;
            volume.sharedProfile = profile;
            return volume;
        }

        private static ParticleSystem Burst(string name, string material, float minSize, float maxSize, float minSpeed, float maxSpeed, float life, float gravity, bool streaks)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .4f, life);
            main.gravityModifier = gravity;
            main.maxParticles = 120;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 48f;
            shape.radius = .01f;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ArtSetup.Material(material);
            renderer.renderMode = streaks ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.lengthScale = 1.5f;
            renderer.velocityScale = .035f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }

        private static void Leaves(Transform view)
        {
            var system = new GameObject("Drifting leaves").AddComponent<ParticleSystem>();
            system.transform.SetParent(view, false);
            system.transform.localPosition = new Vector3(0f, 4f, 9f);
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .075f);
            main.startSpeed = 0f;
            main.startLifetime = 9f;
            main.gravityModifier = .02f;
            main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 5f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 4f, 18f);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = .5f;
            noise.frequency = .3f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ArtSetup.Material("falling_leaf");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
