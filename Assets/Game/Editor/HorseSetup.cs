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
        private const string Name = "RidingHorse", Skin = "riding_horse";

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
            var model = (ModelImporter)AssetImporter.GetAtPath($"{Paths.Models}/{Name}.fbx");
            model.animationType = ModelImporterAnimationType.Generic;
            model.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            model.importAnimation = model.importCameras = model.importLights = model.isReadable = false;
            model.importNormals = ModelImporterNormals.Import;
            model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Skin), coat);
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
            group.SetLODs(new[] { new LOD(.14f, new Renderer[] { skins[0] }), new LOD(.045f, new Renderer[] { skins[1] }), new LOD(.010f, new Renderer[] { skins[2] }) });
            group.RecalculateBounds();
            var solid = root.AddComponent<BoxCollider>();
            (solid.center, solid.size) = (new Vector3(0f, 1.05f, -.18f), new Vector3(.56f, .80f, 1.75f));
            var motor = root.AddComponent<HorseMotor>();
            Paths.Wire(motor, ("definition", definition));
            Paths.Wire(root.AddComponent<HorseBody>(), ("motor", motor));
            PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/{Name}.prefab");
            Object.DestroyImmediate(root);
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
            Paths.Wire(new GameObject("Studio").AddComponent<HorseStudio>(), ("horse", horse.GetComponent<HorseBody>()), ("view", view), ("floor", ArtSetup.Material("studio_floor")));
            EditorSceneManager.SaveScene(scene, $"{Paths.Scenes}/{HorseStudio.SceneName}.unity");
        }

        private static Camera Light()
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
