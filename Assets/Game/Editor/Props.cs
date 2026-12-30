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
            Lit("dummy_straw", new Color(1.35f, 1.12f, .74f), "thatch_slope", .06f);
            Lit("dummy_rope", new Color(.40f, .30f, .16f), null, .08f);
            Lit("dummy_stone", new Color(.80f, .80f, .80f), "rock", .12f);
            Lit("dummy_sack", new Color(.62f, .53f, .38f), "fabric", .06f);
            Lit("hammer_iron", new Color(.12f, .12f, .13f), null, .45f);
            Lit("bow_lacquer", new Color(.075f, .035f, .028f), null, .5f);
            Lit("bow_rattan", new Color(.52f, .38f, .20f), null, .25f);
            Lit("bow_grip", new Color(.20f, .12f, .08f), null, .15f);
            Lit("arrow_reed", new Color(.56f, .44f, .26f), null, .25f);
            Lit("fresh_wood", new Color(.93f, .80f, .55f), null, .15f);
            Lit("arrow_feather", new Color(.50f, .46f, .40f), null, .1f);
            Lit("quiver_hide", new Color(.24f, .15f, .09f), "fabric", .2f);
            Lit("bow_string", new Color(.62f, .56f, .44f), null, .1f);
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
            string half = $"{Paths.Models}/ArrowHalf.fbx"; // it bends in the game
            if (AssetImporter.GetAtPath(half) is ModelImporter bends && !bends.isReadable) { bends.isReadable = true; bends.SaveAndReimport(); }
            foreach (string name in new[] { "ArrowHalf", "ArrowBundle", "SmallSandal", "Hoe", "TeaBowl", "Hammer", "Mallet", "Token", "RedCloth", "WrappedStick", "CageDoor", "CageKey", "CageLock", "GateBar", "Bokken", "StrawMan", "WinderCrank", "WinderShaft", "WinderTable", "WinderWeight", "WinderRope", "Arrow", "Quiver", "RopeTurn", "RopeKnot" })
            {
                var root = new GameObject(name);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/{name}.fbx"), root.transform);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                if (model.TryGetComponent(out LODGroup group)) Object.DestroyImmediate(group);
                foreach (MeshRenderer far in model.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("_LOD") && !r.name.EndsWith("_LOD0")).ToArray()) Object.DestroyImmediate(far.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/{name}.prefab");
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Ren's bag as it stands before him: <see cref="BagModel"/> undoes the knot and opens the mouth.</summary>
        public static void MakeBag()
        {
            var root = new GameObject("Bag");
            Transform Part(string name)
            {
                var part = (GameObject)Object.Instantiate(Paths.Load<GameObject>($"{Paths.Models}/{name}.fbx"));
                var held = new GameObject(name).transform;
                held.SetParent(root.transform, false);
                part.transform.SetParent(held, true);
                return held;
            }
            Transform body = Part("BagBody"), left = Part("BagKnotL"), right = Part("BagKnotR");
            Part("BagFloor");
            // What is left and right for Blender need not be so here.
            if (left.GetComponentInChildren<Renderer>().bounds.center.x > right.GetComponentInChildren<Renderer>().bounds.center.x) (left, right) = (right, left);
            if (!body.GetComponentInChildren<SkinnedMeshRenderer>())
            {
                var plain = body.GetComponentInChildren<MeshRenderer>();
                (Mesh opens, Material[] slots, GameObject on) = (plain.GetComponent<MeshFilter>().sharedMesh, plain.sharedMaterials, plain.gameObject);
                Object.DestroyImmediate(plain);
                Object.DestroyImmediate(on.GetComponent<MeshFilter>());
                var made = on.AddComponent<SkinnedMeshRenderer>();
                (made.sharedMesh, made.sharedMaterials) = (opens, slots);
            }
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin.sharedMesh.blendShapeCount != 1) throw new System.InvalidOperationException("The bag has lost its shape 'Open'");
            skin.updateWhenOffscreen = true;
            Paths.Wire(root.AddComponent<BagModel>(), ("skin", skin), ("left", left), ("right", right));
            PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/Bag.prefab");
            Object.DestroyImmediate(root);
        }

        /// <summary>The bow bends by a shape of its model, so it keeps its skin; with it the quiver, the arrow on the string and the one that flies.</summary>
        public static void MakeBow()
        {
            var flying = (GameObject)PrefabUtility.InstantiatePrefab(Load("Arrow"));
            PrefabUtility.UnpackPrefabInstance(flying, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            flying.AddComponent<Arrow>();
            PrefabUtility.SaveAsPrefabAsset(flying, $"{Paths.Prefabs}/FlyingArrow.prefab");
            Object.DestroyImmediate(flying);

            var root = new GameObject("BowAndQuiver");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Models}/Bow.fbx"), root.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (model.TryGetComponent(out LODGroup group)) Object.DestroyImmediate(group);
            // A model without a skeleton comes in with a plain renderer, though its mesh has the shape.
            var plain = model.GetComponentInChildren<MeshRenderer>();
            (Mesh bends, Material[] slots, GameObject on) = (plain.GetComponent<MeshFilter>().sharedMesh, plain.sharedMaterials, plain.gameObject);
            if (bends.blendShapeCount != 1) throw new System.InvalidOperationException("The bow has lost its shape 'Drawn'");
            Object.DestroyImmediate(plain);
            Object.DestroyImmediate(on.GetComponent<MeshFilter>());
            var wood = on.AddComponent<SkinnedMeshRenderer>();
            (wood.sharedMesh, wood.sharedMaterials) = (bends, slots);
            wood.updateWhenOffscreen = true;
            var line = new GameObject("String").AddComponent<LineRenderer>();
            line.transform.SetParent(root.transform, false);
            (line.positionCount, line.widthMultiplier, line.useWorldSpace, line.sharedMaterial) = (3, .0045f, true, ArtSetup.Material("bow_string"));
            var quiver = (GameObject)PrefabUtility.InstantiatePrefab(Load("Quiver"), root.transform);
            var nocked = (GameObject)PrefabUtility.InstantiatePrefab(Load("Arrow"), root.transform);
            Paths.Wire(root.AddComponent<Bow>(), ("wood", wood), ("line", line), ("quiver", quiver.transform), ("nocked", nocked.transform), ("shot", Load("FlyingArrow").GetComponent<Arrow>()),
                ("bends", PrefabSetup.Sound("bow_bends")), ("looses", PrefabSetup.Sound("bow_string")), ("sticks", PrefabSetup.Sound("arrow_sticks")));
            PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/BowAndQuiver.prefab");
            Object.DestroyImmediate(root);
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
