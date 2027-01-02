using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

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
            Picture(skin + "_shut", TextureImporterType.Default, 1024);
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
            group.size = bear ? 2.6f : 1.6f;
            var trunk = root.AddComponent<CapsuleCollider>();
            (trunk.direction, trunk.center, trunk.radius, trunk.height) = bear ? (2, new Vector3(0f, .95f, -.07f), .39f, 1.82f) : (2, new Vector3(0f, .62f, -.04f), .15f, 1.0f);
            var head = root.AddComponent<SphereCollider>();
            (head.center, head.radius) = bear ? (new Vector3(0f, 1.08f, .89f), .23f) : (new Vector3(0f, .83f, .52f), .12f);
            var motor = root.AddComponent<HorseMotor>();
            Paths.Wire(motor, ("definition", definition));
            Paths.Wire(root.AddComponent<BeastBody>(), ("motor", motor), ("definition", definition), ("face", skins[0]));
            Fights(root, bear, skins[0]);
            PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        /// <summary>Where the eyes are painted, in pixels from the upper left; as in make_beast_lids.py.</summary>
        private static readonly Vector2[] BearEyes = { new Vector2(153.6f, 510.2f), new Vector2(198.9f, 549.2f) }, WolfEyes = { new Vector2(676.6f, 689.1f), new Vector2(777.5f, 678.1f) };

        private static Transform Skull(SkinnedMeshRenderer face) => face.bones.First(b => b.name == "Head");

        /// <summary>The place on the body that shows this place of the picture, seen from the skull.</summary>
        private static Vector3 InSkull(SkinnedMeshRenderer face, Vector2 at)
        {
            using Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(face.sharedMesh);
            Mesh.MeshData mesh = data[0];
            using var places = new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount, Unity.Collections.Allocator.Temp);
            using var pictures = new Unity.Collections.NativeArray<Vector2>(mesh.vertexCount, Unity.Collections.Allocator.Temp);
            mesh.GetVertices(places);
            mesh.GetUVs(0, pictures);
            int best = 0;
            for (int i = 1; i < places.Length; i++) if ((pictures[i] - at).sqrMagnitude < (pictures[best] - at).sqrMagnitude) best = i;
            return face.sharedMesh.bindposes[System.Array.IndexOf(face.bones, Skull(face))].MultiplyPoint3x4(places[best]);
        }

        /// <summary>The picture of the animal without its pelt: flesh with white skin over it, streaked along the body. Head and paws keep their fur, as a hunter leaves them.</summary>
        private static void Flayed(string kind, SkinnedMeshRenderer face, float skull, Vector2[] eyes)
        {
            const int n = 1024;
            var picture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            picture.LoadImage(System.IO.File.ReadAllBytes($"{Paths.Textures}/{kind}_shut.png"));
            Color[] fur = picture.GetPixels();
            int wide = picture.width, high = picture.height;
            var keeps = new float[n * n];
            var place = new Vector3[n * n];
            Mesh whole = face.sharedMesh;
            int head = System.Array.IndexOf(face.bones, Skull(face));
            Vector3 brow = (InSkull(face, new Vector2(eyes[0].x, 1024f - eyes[0].y) / 1024f) + InSkull(face, new Vector2(eyes[1].x, 1024f - eyes[1].y) / 1024f)) * .5f;
            int[] paws = Enumerable.Range(0, face.bones.Length).Where(b => face.bones[b].name.StartsWith("Toes")).ToArray();
            Matrix4x4[] binds = whole.bindposes;
            using (Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(whole))
            {
                Mesh.MeshData mesh = data[0];
                using var places = new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount, Unity.Collections.Allocator.Temp);
                using var pictures = new Unity.Collections.NativeArray<Vector2>(mesh.vertexCount, Unity.Collections.Allocator.Temp);
                mesh.GetVertices(places);
                mesh.GetUVs(0, pictures);
                float Fur(Vector3 at)
                {
                    float of = Mathf.InverseLerp(skull * 1.45f, skull * 1.15f, Vector3.Distance(binds[head].MultiplyPoint3x4(at), brow));
                    foreach (int paw in paws) of = Mathf.Max(of, Mathf.InverseLerp(skull * 1.25f, skull * .95f, binds[paw].MultiplyPoint3x4(at).magnitude));
                    return of;
                }
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    if (face.sharedMaterials[sub].name.Contains("mouth")) continue;
                    using var corners = new Unity.Collections.NativeArray<int>(mesh.GetSubMesh(sub).indexCount, Unity.Collections.Allocator.Temp);
                    mesh.GetIndices(corners, sub);
                    for (int t = 0; t < corners.Length; t += 3)
                    {
                        Vector2 a = pictures[corners[t]] * n, b = pictures[corners[t + 1]] * n, c = pictures[corners[t + 2]] * n;
                        Vector3 pa = places[corners[t]], pb = places[corners[t + 1]], pc = places[corners[t + 2]];
                        float fa = Fur(pa), fb = Fur(pb), fc = Fur(pc), area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                        if (Mathf.Abs(area) < 1e-6f) continue;
                        const float beyond = 2f; // over the seams of the picture
                        for (int y = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y, c.y) - beyond)); y <= Mathf.Min(n - 1, Mathf.Max(a.y, b.y, c.y) + beyond); y++)
                        for (int x = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x, c.x) - beyond)); x <= Mathf.Min(n - 1, Mathf.Max(a.x, b.x, c.x) + beyond); x++)
                        {
                            float px = x + .5f, py = y + .5f, v = ((px - a.x) * (c.y - a.y) - (py - a.y) * (c.x - a.x)) / area, w = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) / area, u = 1f - v - w;
                            bool inside = u >= 0f && v >= 0f && w >= 0f;
                            if (!inside && (place[y * n + x] != Vector3.zero || Mathf.Min(u, v, w) < -.6f)) continue;
                            (keeps[y * n + x], place[y * n + x]) = (Mathf.Clamp01(fa * u + fb * v + fc * w), pa * u + pb * v + pc * w + Vector3.one * 1e-5f);
                        }
                    }
                }
            }
            static float Cloud(Vector3 p) => (Mathf.PerlinNoise(p.x + 31f, p.y + 17f) + Mathf.PerlinNoise(p.y + 5f, p.z + 43f) + Mathf.PerlinNoise(p.z + 71f, p.x + 11f)) / 3f;
            // Metres in the model may be anything: measured by the skull.
            var flesh = new Color[n * n];
            Vector3 along = binds[head].inverse.MultiplyVector(Vector3.up).normalized;
            for (int i = 0; i < flesh.Length; i++)
            {
                Color hair = fur[(i / n) * high / n * wide + (i % n) * wide / n];
                Vector3 at = place[i] / (binds[head].inverse.lossyScale.x * skull);
                float broad = Cloud(at * 2.6f), fine = Cloud(at * 16f + along * broad * 6f), skin = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .66f, broad * .6f + fine * .4f));
                Color raw = Color.Lerp(new Color(.27f, .085f, .07f), new Color(.40f, .15f, .125f), Mathf.InverseLerp(.3f, .7f, fine));
                raw = Color.Lerp(raw, new Color(.55f, .40f, .36f), .18f + skin * .45f);
                float rough = keeps[i] + (Cloud(at * 14f) - .5f) * .6f, keep = place[i] == Vector3.zero ? 1f : Mathf.InverseLerp(.40f, .58f, rough);
                flesh[i] = Color.Lerp(raw, hair, keep);
            }
            var into = new Texture2D(n, n, TextureFormat.RGB24, false);
            into.SetPixels(flesh);
            string path = $"{Paths.Textures}/{kind}_flayed.png";
            System.IO.File.WriteAllBytes(path, into.EncodeToPNG());
            Object.DestroyImmediate(into);
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path);
            Picture(kind + "_flayed", TextureImporterType.Default, 1024);
        }

        /// <summary>What makes it an opponent: life, paw or jaws as a weapon, how it goes about it, its voice.</summary>
        private static void Fights(GameObject root, bool bear, SkinnedMeshRenderer face)
        {
            string name = root.name;
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            (weapon.damage, weapon.thrustDamage, weapon.guardPressure, weapon.staminaCost) = bear ? (24f, 24f, 34f, 0f) : (9f, 9f, 14f, 0f);
            (weapon.windup, weapon.flowWindup, weapon.loadedWindup, weapon.strike, weapon.recovery) = (.24f, .24f, .24f, .34f, bear ? .5f : .3f);
            CharacterDefinition character = PrefabSetup.MakeCharacter(name + "Fighter", Paths.Save(weapon, $"{Paths.Data}/{name}Attack.asset"), c =>
            {
                (c.displayName, c.faction, c.heals, c.stubborn) = (name, Faction.Beast, 0f, bear);
                (c.health, c.balance) = bear ? (170f, 160f) : (30f, 60f);
            });
            var upright = root.AddComponent<CharacterController>(); // every fighter has one; an animal goes on its own legs
            (upright.radius, upright.height, upright.center, upright.enabled) = (.25f, .8f, new Vector3(0f, .6f, 0f), false);
            var fighter = root.AddComponent<Combatant>();
            Paths.Wire(fighter, ("definition", character));
            var voice = root.AddComponent<AudioSource>();
            (voice.playOnAwake, voice.spatialBlend, voice.minDistance, voice.maxDistance, voice.rolloffMode) = (false, 1f, bear ? 6f : 5f, 90f, AudioRolloffMode.Logarithmic);
            var fights = root.AddComponent<BeastFighter>();
            string kind = name.ToLowerInvariant();
            Paths.Wire(fights, ("trunk", bear ? .47f : .21f), ("skull", bear ? .29f : .16f), ("lenient", bear ? 0f : .26f), ("beyond", bear ? .3f : .2f), ("light", bear ? .25f : .9f), ("stubborn", bear), ("hurries", bear ? 5.2f : 6.5f), ("circlesAt", bear ? 1.6f : 2.8f),
                ("voice", voice), ("calls", PrefabSetup.Sound(kind + "_calls")), ("growls", PrefabSetup.Sound(kind + "_growls")), ("yelps", PrefabSetup.Sound(kind + "_yelps")));
            Paths.Wire(fights, ("shut", Paths.Load<Texture2D>($"{Paths.Textures}/{kind}_shut.png")));
            Flayed(kind, face, bear ? .29f : .16f, bear ? BearEyes : WolfEyes);
            Paths.Wire(fights, ("flayed", Paths.Load<Texture2D>($"{Paths.Textures}/{kind}_flayed.png")));
            var numbers = new SerializedObject(fights);
            Vector3[] eyes = (bear ? BearEyes : WolfEyes).Select(at => InSkull(face, new Vector2(at.x, 1024f - at.y) / 1024f)).OrderBy(e => root.transform.InverseTransformPoint(Skull(face).TransformPoint(e)).x).ToArray();
            SerializedProperty into = numbers.FindProperty("eyes");
            into.arraySize = 2;
            for (int i = 0; i < 2; i++) into.GetArrayElementAtIndex(i).vector3Value = eyes[i];
            void Set(string what, float value) => numbers.FindProperty("style." + what).floatValue = value;
            Set("Reaches", bear ? 1.52f : 1.15f); Set("Stops", bear ? 1.4f : .95f); // the claws come 1.5 m far; from further off it struck the air
            Set("LeapsFrom", bear ? 0f : 2.7f); Set("LeapsTo", bear ? 0f : 3.9f);
            Set("Circles", bear ? 0f : 3.4f);
            Set("ShortestPause", bear ? .9f : 1.0f); Set("LongestPause", bear ? 2.1f : 2.8f);
            Set("Aims", bear ? 22f : 24f);
            numbers.ApplyModifiedPropertiesWithoutUndo();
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
