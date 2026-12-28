using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Small things that people of the village use, made by make_village.py. They move, so the light of the game falls on them and none is painted in.</summary>
    internal static class Props
    {
        /// <summary>Before the models are imported, which look for their materials by name.</summary>
        public static void MakeMaterials()
        {
            Lit("quilt", new Color(.30f, .36f, .52f), "fabric", .08f).SetFloat("_Cull", 0f);
            Lit("bowl_glaze", new Color(.30f, .20f, .13f), null, .6f);
            Lit("hammer_wood", new Color(.42f, .28f, .16f), null, .2f);
            Lit("hammer_iron", new Color(.12f, .12f, .13f), null, .45f);
            Lit("burned", new Color(.035f, .022f, .016f), null, .1f);
            Lit("black_rag", new Color(.035f, .035f, .042f), "fabric", .08f).SetFloat("_Cull", 0f);
            var crack = new Material(Shader.Find("Game/Crack"));
            crack.SetTexture("_Map", Paths.Load<Texture2D>(Paths.Textures + "/crack_map.png"));
            Paths.Save(crack, $"{Paths.Materials}/crack.mat");
        }

        /// <summary>Needs the people: it is draped over them.</summary>
        public static void MakeQuilt()
        {
            var quilt = new GameObject("Quilt");
            var cloth = quilt.AddComponent<SkinnedMeshRenderer>();
            string at = $"{Paths.Models}/Quilt.asset";
            AssetDatabase.DeleteAsset(at);
            AssetDatabase.CreateAsset(QuiltMesh.Make(out byte[] heights), at);
            cloth.sharedMesh = Paths.Load<Mesh>(at);
            cloth.localBounds = cloth.sharedMesh.bounds;
            cloth.sharedMaterial = ArtSetup.Material("quilt");
            var cover = new SerializedObject(quilt.AddComponent<QuiltCover>());
            cover.FindProperty("cloth").objectReferenceValue = cloth;
            SerializedProperty list = cover.FindProperty("heights");
            list.arraySize = heights.Length;
            for (int i = 0; i < heights.Length; i++) list.GetArrayElementAtIndex(i).intValue = heights[i];
            cover.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(quilt, $"{Paths.Prefabs}/Quilt.prefab");
            Object.DestroyImmediate(quilt);
        }

        public static void MakePrefabs()
        {
            foreach (string name in new[] { "TeaBowl", "Hammer", "Token", "RedCloth", "WrappedStick", "CageDoor", "CageKey", "CageLock", "GateBar" })
            {
                var root = new GameObject(name);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/{name}.fbx"), root.transform);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (model.TryGetComponent(out LODGroup group)) Object.DestroyImmediate(group);
                foreach (MeshRenderer far in model.GetComponentsInChildren<MeshRenderer>().Where(r => !r.name.EndsWith("_LOD0")).ToArray()) Object.DestroyImmediate(far.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/{name}.prefab");
                Object.DestroyImmediate(root);
            }
        }

        public static GameObject Load(string name) => Paths.Load<GameObject>($"{Paths.Prefabs}/{name}.prefab");

        private static Material Lit(string name, Color color, string texture, float smoothness)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            if (texture != null) m.SetTexture("_BaseMap", Paths.Load<Texture2D>($"{Paths.Textures}/{texture}.png"));
            return Paths.Save(m, $"{Paths.Materials}/{name}.mat");
        }
    }
}
