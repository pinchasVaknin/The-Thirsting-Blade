using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>The riding horse (Tools/AssetPipeline/import_horse.py): its material, its prefab, and the ground on which its movement is judged.</summary>
    public static class HorseSetup
    {
        private const string Name = "RidingHorse", Skin = "riding_horse", Tack = "tack";

        [MenuItem("Game/Rebuild Horse Only")]
        public static void Rebuild()
        {
            Apply();
            BuildStudio();
            if (EditorBuildSettings.scenes.All(s => !s.path.EndsWith($"/{HorseStudio.SceneName}.unity")))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene($"{Paths.Scenes}/{HorseStudio.SceneName}.unity", true)).ToArray();
            AssetDatabase.SaveAssets();
        }

        internal static bool IsModel(string path) => path.EndsWith($"/{Name}.fbx");

        internal static void Apply()
        {
            foreach (string picture in new[] { Skin, Skin + "_n" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath($"{Paths.Textures}/{picture}.png");
                TextureImporterType type = picture == Skin ? TextureImporterType.Default : TextureImporterType.NormalMap;
                if (importer.textureType == type && importer.anisoLevel == 4) continue;
                (importer.textureType, importer.anisoLevel, importer.maxTextureSize) = (type, 4, 1024);
                importer.SaveAndReimport();
            }
            Material coat = ArtSetup.Lit(Skin, Color.white, Skin, .42f);
            coat.SetFloat("_EnvironmentReflections", 0f); // or the belly shines like lacquer when seen along it
            coat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            var leather = (TextureImporter)AssetImporter.GetAtPath($"{Paths.Textures}/{Tack}.png");
            if (leather.maxTextureSize != 1024 || leather.anisoLevel != 4) { (leather.maxTextureSize, leather.anisoLevel) = (1024, 4); leather.SaveAndReimport(); }
            Material tack = ArtSetup.Lit(Tack, Color.white, null, 1f); // how smooth each strip is stands in the picture itself
            tack.SetTexture("_BaseMap", Paths.Load<Texture2D>($"{Paths.Textures}/{Tack}.png"));
            tack.SetFloat("_SmoothnessTextureChannel", 1f);
            tack.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            tack.SetFloat("_Cull", (float)CullMode.Off);
            Material cord = ArtSetup.Lit("rein", new Color(.11f, .035f, .03f), null, .2f);
            var model = (ModelImporter)AssetImporter.GetAtPath($"{Paths.Models}/{Name}.fbx");
            model.animationType = ModelImporterAnimationType.Generic;
            model.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            model.importAnimation = model.importCameras = model.importLights = model.isReadable = false;
            model.importNormals = ModelImporterNormals.Import;
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Skin), coat);
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Tack), tack);
            model.SaveAndReimport();

            var definition = AssetDatabase.LoadAssetAtPath<HorseDefinition>($"{Paths.Data}/{Name}.asset"); // its numbers are set by hand: never overwritten
            if (definition == null) definition = Paths.Save(ScriptableObject.CreateInstance<HorseDefinition>(), $"{Paths.Data}/{Name}.asset");

            var root = new GameObject(Name) { layer = Layers.CharacterIndex };
            var child = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/{Name}.fbx"), root.transform);
            PrefabUtility.UnpackPrefabInstance(child, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (child.TryGetComponent(out LODGroup imported)) Object.DestroyImmediate(imported);
            if (child.TryGetComponent(out Animator idle)) Object.DestroyImmediate(idle); // it is moved by HorseBody alone
            SkinnedMeshRenderer[] skins = child.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).ToArray();
            foreach (SkinnedMeshRenderer skin in skins) skin.localBounds = Wide(skin);
            var group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.SetLODs(new[] { new LOD(.14f, Version(skins, 0)), new LOD(.045f, Version(skins, 1)), new LOD(.010f, Version(skins, 2)) });
            group.RecalculateBounds();
            var trunk = root.AddComponent<CapsuleCollider>();
            (trunk.direction, trunk.center, trunk.radius, trunk.height) = (2, new Vector3(0f, 1.02f, -.05f), .34f, 2.15f);
            var head = root.AddComponent<SphereCollider>();
            (head.center, head.radius) = (new Vector3(0f, 1.45f, 1.02f), .24f);
            var motor = root.AddComponent<HorseMotor>();
            Paths.Wire(motor, ("definition", definition));
            var body = root.AddComponent<HorseBody>();
            Paths.Wire(body, ("motor", motor));
            Paths.Wire(root.AddComponent<ReinCords>(), ("body", body), ("left", Rein(root, "ReinL", cord)), ("right", Rein(root, "ReinR", cord)));
            Paths.Wire(root.AddComponent<Steed>(), ("motor", motor), ("body", body), ("trunk", trunk), ("head", head), ("bandage", BandageMesh.Put(root, skins[0])),
                ("hooves", PrefabSetup.Sounds("hoof_0", "hoof_1", "hoof_2", "hoof_3")), ("blows", PrefabSetup.Sound("horse_blow")));
            PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/{Name}.prefab");
            Object.DestroyImmediate(root);
            for (int i = 0; i < Coats.Length; i++) MakeTied(i);
        }

        /// <summary>Coats of the horses that stand in the stable of the fort, over the same picture.</summary>
        private static readonly Color[] Coats = { new Color(.52f, .47f, .45f), new Color(1.25f, 1.05f, .88f), new Color(.92f, .74f, .62f), new Color(.34f, .31f, .31f) };

        /// <summary>A horse that is tied and only stands there (<see cref="Horse"/>): "TiedHorse0" and so on.</summary>
        private static void MakeTied(int coat)
        {
            Material dyed = ArtSetup.Lit($"tied_horse_{coat}", Coats[coat], Skin, .38f);
            dyed.SetFloat("_EnvironmentReflections", 0f);
            dyed.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            var root = new GameObject("TiedHorse" + coat);
            var child = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/{Name}.fbx"), root.transform);
            PrefabUtility.UnpackPrefabInstance(child, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (child.TryGetComponent(out LODGroup imported)) Object.DestroyImmediate(imported);
            if (child.TryGetComponent(out Animator idle)) Object.DestroyImmediate(idle);
            Transform Bone(string name) => child.GetComponentsInChildren<Transform>().First(t => t.name == name);
            SkinnedMeshRenderer[] skins = child.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).ToArray();
            foreach (SkinnedMeshRenderer skin in skins)
            {
                skin.localBounds = Wide(skin);
                skin.sharedMaterials = System.Array.ConvertAll(skin.sharedMaterials, m => m.name == Skin ? dyed : m);
            }
            var group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.SetLODs(new[] { new LOD(.14f, Version(skins, 0)), new LOD(.045f, Version(skins, 1)), new LOD(.012f, Version(skins, 2)) });
            group.RecalculateBounds();
            Paths.Wire(root.AddComponent<Horse>(), ("chest", Bone("Breath")), ("neck", Bone("Neck0")), ("head", Bone("Head")), ("ears", new Object[] { Bone("EarL"), Bone("EarR") }),
                ("tail", new Object[] { Bone("Tail0"), Bone("Tail1"), Bone("Tail2") }), ("skins", skins.Cast<Object>().ToArray()));
            var trunk = root.AddComponent<BoxCollider>();
            (trunk.center, trunk.size) = (new Vector3(0f, .9f, 0f), new Vector3(.62f, 1.8f, 2.2f));
            PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/{root.name}.prefab");
            Object.DestroyImmediate(root);
        }

        private static Renderer[] Version(SkinnedMeshRenderer[] skins, int lod) => skins.Where(s => s.name.EndsWith("_LOD" + lod)).ToArray<Renderer>();

        private static LineRenderer Rein(GameObject root, string name, Material material)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(root.transform, false);
            line.sharedMaterial = material;
            line.widthMultiplier = .016f;
            line.positionCount = 12;
            line.numCornerVertices = 1;
            line.useWorldSpace = true;
            line.textureMode = LineTextureMode.Tile;
            line.shadowCastingMode = ShadowCastingMode.On;
            return line;
        }

        /// <summary>Room for a stretched gallop and a raised head, so that it is not taken for out of the picture.</summary>
        private static Bounds Wide(SkinnedMeshRenderer skin)
        {
            Bounds b = skin.localBounds;
            b.Expand(b.size.magnitude * .25f);
            return b;
        }

        internal static void BuildStudio()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera view = Light();
            var horse = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{Name}.prefab"));
            Object.DestroyImmediate(horse.GetComponent<Steed>()); // here it is led by the keys, and has no will of its own
            Object.DestroyImmediate(horse.GetComponent<HorseBandage>());
            foreach (Transform part in horse.GetComponentsInChildren<Transform>()) if (part.name == "Bandage") { part.gameObject.SetActive(false); break; }
            Paths.Wire(new GameObject("Studio").AddComponent<HorseStudio>(), ("horse", horse.GetComponent<HorseBody>()), ("view", view), ("floor", ArtSetup.Material("studio_floor")));
            EditorSceneManager.SaveScene(scene, $"{Paths.Scenes}/{HorseStudio.SceneName}.unity");
        }

        internal static Camera Light()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.62f, .66f, .72f);
            RenderSettings.ambientEquatorColor = new Color(.45f, .46f, .48f);
            RenderSettings.ambientGroundColor = new Color(.25f, .24f, .23f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            (sun.type, sun.intensity, sun.shadows) = (LightType.Directional, 1.5f, LightShadows.Soft);
            sun.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            var view = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            view.gameObject.AddComponent<AudioListener>();
            (view.clearFlags, view.backgroundColor, view.fieldOfView, view.nearClipPlane, view.farClipPlane) = (CameraClearFlags.SolidColor, new Color(.50f, .54f, .58f), 40f, .1f, 300f);
            return view;
        }

        /// <summary>Every pace from three sides and what is measured, in TestResults/Horse: the same as "-horse &lt;folder&gt;" of the game, without a build.</summary>
        [MenuItem("Game/Photograph Horse")]
        public static void Photograph()
        {
            EditorSceneManager.OpenScene($"{Paths.Scenes}/{HorseStudio.SceneName}.unity");
            HorseStudio.MakeGround(ArtSetup.Material("studio_floor"));
            Debug.Log("HORSE " + HorseStudio.Try(Object.FindFirstObjectByType<HorseBody>(), Camera.main, "TestResults/Horse"));
        }

        /// <summary>For trying things quickly: rebuild, then photograph.</summary>
        public static void RebuildAndPhotograph()
        {
            Rebuild();
            Photograph();
        }
    }
}
