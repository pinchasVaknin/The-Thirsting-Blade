using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>The bear and the wolf (Tools/AssetPipeline/import_beast.py): their materials, their prefabs, and the ground on which their movement is judged.</summary>
    public static class BeastSetup
    {
        private const string Mouth = "beast_mouth";
        private static readonly string[] Names = { "Bear", "Wolf" };

        [MenuItem("Game/Rebuild Beasts Only")]
        public static void Rebuild()
        {
            Apply();
            BuildStudio();
            if (EditorBuildSettings.scenes.All(s => !s.path.EndsWith($"/{BeastStudio.SceneName}.unity")))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene($"{Paths.Scenes}/{BeastStudio.SceneName}.unity", true)).ToArray();
            AssetDatabase.SaveAssets();
        }

        internal static bool IsModel(string path) => Names.Any(n => path.EndsWith($"/{n}.fbx"));

        internal static void Apply()
        {
            Picture(Mouth, TextureImporterType.Default, 128);
            Material mouth = ArtSetup.Lit(Mouth, Color.white, Mouth, .5f);
            foreach (string name in Names) Make(name, mouth);
        }

        private static void Picture(string name, TextureImporterType type, int size)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{Paths.Textures}/{name}.png");
            if (importer.textureType == type && importer.anisoLevel == 4 && importer.maxTextureSize == size) return;
            (importer.textureType, importer.anisoLevel, importer.maxTextureSize) = (type, 4, size);
            importer.SaveAndReimport();
        }

        private static void Make(string name, Material mouth)
        {
            string skin = name.ToLowerInvariant();
            Picture(skin, TextureImporterType.Default, 1024);
            Picture(skin + "_n", TextureImporterType.NormalMap, 1024);
            Material coat = ArtSetup.Lit(skin, Color.white, skin, .36f);
            coat.SetFloat("_EnvironmentReflections", 0f); // fur does not shine like lacquer when seen along it
            coat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            var model = (ModelImporter)AssetImporter.GetAtPath($"{Paths.Models}/{name}.fbx");
            model.animationType = ModelImporterAnimationType.Generic;
            model.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            model.importAnimation = model.importCameras = model.importLights = model.isReadable = false;
            model.importBlendShapes = true; // the lips drawn up
            model.importNormals = ModelImporterNormals.Import;
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), skin), coat);
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Mouth), mouth);
            model.SaveAndReimport();

            var definition = AssetDatabase.LoadAssetAtPath<BeastDefinition>($"{Paths.Data}/{name}.asset"); // its numbers are set by hand: never overwritten
            if (definition == null) definition = Paths.Save(First(name), $"{Paths.Data}/{name}.asset");

            bool bear = definition.kind == BeastKind.Bear;
            var root = new GameObject(name) { layer = Layers.CharacterIndex };
            var child = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/{name}.fbx"), root.transform);
            PrefabUtility.UnpackPrefabInstance(child, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (child.TryGetComponent(out LODGroup imported)) Object.DestroyImmediate(imported);
            if (child.TryGetComponent(out Animator idle)) Object.DestroyImmediate(idle); // it is moved by BeastBody alone
            SkinnedMeshRenderer[] skins = child.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).ToArray();
            foreach (SkinnedMeshRenderer one in skins)
            {
                Bounds room = one.localBounds; // for a bear on its hind legs, and a leap
                room.Expand(room.size.magnitude * .7f);
                one.localBounds = room;
            }
            var group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.SetLODs(new[] { new LOD(.070f, new Renderer[] { skins[0] }), new LOD(.030f, new Renderer[] { skins[1] }), new LOD(.008f, new Renderer[] { skins[2] }) });
            group.RecalculateBounds();
            group.size = bear ? 1.9f : 1.6f;
            var trunk = root.AddComponent<CapsuleCollider>();
            (trunk.direction, trunk.center, trunk.radius, trunk.height) = bear ? (2, new Vector3(0f, .70f, -.05f), .29f, 1.35f) : (2, new Vector3(0f, .62f, -.04f), .15f, 1.0f);
            var head = root.AddComponent<SphereCollider>();
            (head.center, head.radius) = bear ? (new Vector3(0f, .80f, .66f), .17f) : (new Vector3(0f, .83f, .52f), .12f);
            var motor = root.AddComponent<HorseMotor>();
            Paths.Wire(motor, ("definition", definition));
            Paths.Wire(root.AddComponent<BeastBody>(), ("motor", motor), ("definition", definition), ("face", skins[0]));
            PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        /// <summary>The numbers each begins with; from then on they are changed in the asset.</summary>
        private static BeastDefinition First(string name)
        {
            var d = ScriptableObject.CreateInstance<BeastDefinition>();
            if (name == "Bear")
            {
                (d.kind, d.stalks) = (BeastKind.Bear, .6f);
                d.paces = new HorsePaces { walk = 1.05f, trot = 2.4f, gallop = 7.2f, trotFrom = 1.7f, gallopFrom = 3.6f };
                (d.startsWith, d.gathers, d.brakes, d.turns, d.grip) = (1.6f, 3.4f, 4.6f, 80f, 5f);
            }
            else
            {
                (d.kind, d.stalks) = (BeastKind.Wolf, .7f);
                d.paces = new HorsePaces { walk = 1.25f, trot = 3f, gallop = 9.5f, trotFrom = 1.9f, gallopFrom = 4.3f };
                (d.startsWith, d.gathers, d.brakes, d.turns, d.grip) = (2.4f, 5.5f, 6.5f, 130f, 8f);
            }
            return d;
        }

        internal static void BuildStudio()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera view = HorseSetup.Light();
            BeastBody[] beasts = Names.Select(n => ((GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{n}.prefab"))).GetComponent<BeastBody>()).ToArray();
            Paths.Wire(new GameObject("Studio").AddComponent<BeastStudio>(), ("beasts", beasts), ("view", view), ("floor", ArtSetup.Material("studio_floor")));
            EditorSceneManager.SaveScene(scene, $"{Paths.Scenes}/{BeastStudio.SceneName}.unity");
        }

        /// <summary>Every movement from three sides and what is measured, in TestResults/Beasts: the same as "-beasts &lt;folder&gt;" of the game, without a build.
        /// "-only leap,howl" photographs only these, "-kind Wolf" takes only one of the two, "-trace" writes every leg in every frame.</summary>
        [MenuItem("Game/Photograph Beasts")]
        public static void Photograph()
        {
            EditorSceneManager.OpenScene($"{Paths.Scenes}/{BeastStudio.SceneName}.unity");
            HorseStudio.MakeGround(ArtSetup.Material("studio_floor"));
            string[] args = System.Environment.GetCommandLineArgs();
            string After(string word) { int at = System.Array.IndexOf(args, word); return at >= 0 && at + 1 < args.Length ? args[at + 1] : null; }
            BeastBody[] beasts = Object.FindObjectsByType<BeastBody>(FindObjectsSortMode.None).OrderBy(b => b.name).Where(b => After("-kind") == null || b.name == After("-kind")).ToArray();
            if (args.Contains("-trace")) BeastTrial.Trace = new System.Text.StringBuilder("kind,part,frame,time,leg,air,held,at,duty,heel,short,y,a0,a1,a2,a3,a4\n");
            Debug.Log("BEASTS " + BeastStudio.Try(beasts, Camera.main, "TestResults/Beasts", After("-only")?.Split(',')));
            if (BeastTrial.Trace != null) System.IO.File.WriteAllText("TestResults/Beasts/trace.csv", BeastTrial.Trace.ToString());
        }

        /// <summary>For trying things quickly: rebuild, then photograph.</summary>
        public static void RebuildAndPhotograph()
        {
            Rebuild();
            Photograph();
        }
    }
}
