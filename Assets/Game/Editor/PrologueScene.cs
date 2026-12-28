using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>The yard of the Stillwater School in a winter night, for <see cref="Prologue"/>. It lies far from the valley. The gate stands at 0, inside is -z.</summary>
    internal static class PrologueScene
    {
        private static readonly Vector3 Far = new Vector3(600f, 0f, 0f);
        private const float Half = 60f;
        private static readonly string[] Five = { "Smith", "Merchant", "Weaver", "Farmer", "Merchant" };
        private static readonly float[] Sizes = { 1.05f, 1.0f, 1.0f, 1.03f, .97f };

        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Random.InitState(7);
            Transform root = new GameObject("Prologue").transform;
            root.position = Far;
            Ground(root);
            GameObject Put(string prefab, float x, float z, float yaw, float scale = 1f, float up = 0f)
            {
                var o = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{prefab}.prefab"), root);
                o.transform.SetPositionAndRotation(Far + new Vector3(x, up, z), Quaternion.Euler(0f, yaw, 0f));
                o.transform.localScale = Vector3.one * scale;
                return o;
            }
            Put("SchoolGate", 0f, 0f, 0f);
            Transform right = Put("SchoolLeaf", 1.44f, 0f, 0f).transform, left = Put("SchoolLeaf", -1.44f, 0f, 0f).transform;
            left.localScale = new Vector3(-1f, 1f, 1f);
            foreach (Collider c in right.GetComponentsInChildren<Collider>().Concat(left.GetComponentsInChildren<Collider>())) Object.DestroyImmediate(c);
            Transform bar = Put("GateBar", 0f, -.15f, 0f, 1f, 1.28f).transform;
            for (int i = 0; i < 6; i++) foreach (float s in new[] { -1f, 1f }) Put("SchoolWall", s * (3.42f + 3f * i), 0f, 0f);
            for (int i = 0; i < 8; i++) foreach (float s in new[] { -1f, 1f }) Put("SchoolWall", s * 19.9f, -1.5f - 3f * i, 90f);
            Put("Minka", 1f, -27f, 0f);
            Put("Storehouse", -14.5f, -15f, 90f);
            foreach (float z in new[] { -5.4f, -9.6f, -16.6f }) foreach (float s in new[] { -1f, 1f }) if (z > -9f || s < 0f) Put("StoneLantern", s * 2.9f, z, 0f);
            for (int i = 0; i < 46; i++)
            {
                float x = Random.Range(-42f, 42f), z = Random.Range(3f, 34f);
                if (Mathf.Abs(x) < 3.4f + z * .05f) continue;
                Put(PrefabSetup.Pines[i % 3], x, z, Random.Range(0f, 360f), Random.Range(.9f, 1.3f));
            }
            for (int i = 0; i < 22; i++) Put(PrefabSetup.Pines[i % 3], Random.Range(-34f, 34f), Random.Range(-46f, -36f), Random.Range(0f, 360f), Random.Range(1f, 1.4f));

            VillagerBody Person(string prefab, float x, float z, float yaw, float scale = 1f)
            {
                GameObject body = Put(prefab, x, z, yaw, scale, .02f);
                PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                Object.DestroyImmediate(body.GetComponent<VillagerMind>());
                Paths.Wire(body.GetComponent<CharacterMotor>(), ("acceleration", 9f), ("turnSpeed", 330f));
                return body.GetComponent<VillagerBody>();
            }
            VillagerBody ren = Person("YoungRen", -.1f, -2.1f, 0f), master = Person("Shigen", .9f, -12.6f, 62f);
            var five = new List<Object>();
            var round = new List<Object>();
            var blades = new List<Object>();
            Vector3 middle = Far + new Vector3(1.0f, 0f, -12.4f);
            float[] stands = { 200f, 245f, 284f, 112f, 156f }; // the way in is left open
            for (int i = 0; i < Five.Length; i++)
            {
                VillagerBody one = Person(Five[i], i % 2 == 0 ? -.95f : .85f, 6.6f + i * .9f, 180f, Sizes[i]);
                one.name = "One of the five " + i;
                Cover(one.gameObject);
                five.Add(one);
                Transform spot = new GameObject("Stands " + i).transform;
                spot.SetParent(root);
                spot.position = middle + Quaternion.Euler(0f, stands[i], 0f) * Vector3.forward * (i == 0 ? 1.75f : 2.05f);
                spot.rotation = Quaternion.LookRotation(middle - spot.position);
                round.Add(spot);
                var hand = one.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
                var blade = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>(Paths.Prefabs + "/Katana.prefab"), hand);
                Vector3 ahead = one.transform.forward;
                Transform lower = hand.parent;
                blade.transform.rotation = Quaternion.LookRotation(Vector3.down + ahead * .55f, ahead);
                blade.transform.position = hand.position + (hand.position - lower.position).normalized * .085f + blade.transform.forward * .11f;
                blades.Add(blade.transform);
            }
            // The sword lies on the side from which the boy comes.
            var sword = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>(Paths.Prefabs + "/Katana.prefab"), root);
            sword.name = "The sword";
            sword.transform.SetPositionAndRotation(Far + new Vector3(.05f, .035f, -11.75f), Quaternion.LookRotation(new Vector3(.92f, 0f, -.35f), new Vector3(.35f, .1f, .92f)));

            var film = root.gameObject.AddComponent<Prologue>();
            Paths.Wire(film, ("ren", ren), ("master", master), ("five", five.ToArray()), ("round", round.ToArray()), ("leftLeaf", left), ("rightLeaf", right), ("bar", bar), ("sword", sword.transform), ("blades", blades.ToArray()),
                ("snow", Snow(root)), ("gate", PrefabSetup.Sound("gate_opens")), ("shout", PrefabSetup.Sound("opened")), ("clashes", PrefabSetup.Sounds("clash_0", "clash_1", "clash_2")));
            EditorSceneManager.SaveScene(scene, $"{Paths.Scenes}/{Prologue.SceneName}.unity");
        }

        private static void Ground(Transform root)
        {
            const int n = 90;
            var points = new Vector3[(n + 1) * (n + 1)];
            var uvs = new Vector2[points.Length];
            var faces = new int[n * n * 6];
            for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float x = (i / (float)n * 2f - 1f) * Half, z = (j / (float)n * 2f - 1f) * Half, edge = Mathf.InverseLerp(26f, 60f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
                points[j * (n + 1) + i] = new Vector3(x, edge * edge * 6f * Mathf.PerlinNoise(x * .06f + 9f, z * .06f + 9f), z);
                uvs[j * (n + 1) + i] = new Vector2(x, z) / 2.4f;
            }
            for (int j = 0, k = 0; j < n; j++)
            for (int i = 0; i < n; i++, k += 6)
            {
                int a = j * (n + 1) + i;
                (faces[k], faces[k + 1], faces[k + 2], faces[k + 3], faces[k + 4], faces[k + 5]) = (a, a + n + 1, a + 1, a + 1, a + n + 1, a + n + 2);
            }
            var mesh = new Mesh { name = "Snow", indexFormat = IndexFormat.UInt32, vertices = points, uv = uvs, triangles = faces };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            string path = $"{Paths.Models}/PrologueSnow.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var ground = new GameObject("Snow", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)) { layer = LayerMask.NameToLayer("Default") };
            ground.transform.SetParent(root, false);
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshCollider>().sharedMesh = mesh;
            ground.GetComponent<MeshRenderer>().sharedMaterial = ArtSetup.Material("snow_ground");
        }

        private static ParticleSystem Snow(Transform root)
        {
            var system = new GameObject("Falling snow").AddComponent<ParticleSystem>();
            system.transform.SetParent(root, false);
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSize = new ParticleSystem.MinMaxCurve(.014f, .040f);
            main.startSpeed = 0f;
            main.startLifetime = 7f;
            main.maxParticles = 1400;
            main.prewarm = true;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 190f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 6f, 15f);
            ParticleSystem.VelocityOverLifetimeModule falls = system.velocityOverLifetime;
            falls.enabled = true;
            falls.space = ParticleSystemSimulationSpace.World;
            falls.x = new ParticleSystem.MinMaxCurve(-.10f, .30f); falls.y = new ParticleSystem.MinMaxCurve(-1.0f, -.6f); falls.z = new ParticleSystem.MinMaxCurve(-.15f, .15f);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = .18f;
            noise.frequency = .5f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ArtSetup.Material("snow");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }

        /// <summary>In dark cloth from head to foot, only the eyes are free: a shell round the head, cut from the head itself, and no hair to be seen.</summary>
        private static void Cover(GameObject who)
        {
            var animator = who.GetComponentInChildren<Animator>();
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            Material dark = ArtSetup.Material("night_cloth"), wrap = ArtSetup.Material("night_wrap");
            foreach (SkinnedMeshRenderer skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Material[] looks = skin.sharedMaterials;
                int face = System.Array.FindIndex(looks, m => m.name.EndsWith("_skin"));
                if (face >= 0) Wrap(skin, face, head, animator, wrap);
                bool hides = looks.Any(m => m.name.EndsWith("_hair"));
                if (hides) skin.sharedMesh = Without(skin.sharedMesh, looks, who.name);
                skin.sharedMaterials = System.Array.ConvertAll(looks, m => m.name.EndsWith("_skin") || m.name.EndsWith("_eye") || m.name.EndsWith("_brow") || m.name.EndsWith("_hair") || m.name.EndsWith("_sandal") ? m : dark);
            }
        }

        private static Mesh Kept(Mesh mesh, string name)
        {
            string path = $"{Paths.Models}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh Without(Mesh from, Material[] looks, string who)
        {
            Mesh mesh = Object.Instantiate(from);
            for (int i = 0; i < looks.Length; i++) if (looks[i].name.EndsWith("_hair")) mesh.SetTriangles(new int[0], i);
            return Kept(mesh, $"Covered {who} {from.name}");
        }

        private static void Wrap(SkinnedMeshRenderer skin, int face, Transform head, Animator animator, Material look)
        {
            Mesh from = skin.sharedMesh;
            var posed = new Mesh();
            skin.BakeMesh(posed, true);
            Vector3[] at = posed.vertices, out_ = posed.normals, points = from.vertices, normals = from.normals;
            BoneWeight[] weights = from.boneWeights;
            int bone = System.Array.IndexOf(skin.bones, head), neck = System.Array.IndexOf(skin.bones, animator.GetBoneTransform(HumanBodyBones.Neck));
            Transform body = animator.transform;
            Vector3 Seen(Vector3 p) => Quaternion.Inverse(body.rotation) * (skin.transform.TransformPoint(p) - head.position) / body.lossyScale.y;
            // Where the eyes are: the middle of what looks out of the head.
            SkinnedMeshRenderer eyes = animator.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.sharedMaterials.Any(m => m.name.EndsWith("_eye")));
            var eyeMesh = new Mesh();
            eyes.BakeMesh(eyeMesh, true);
            int slot = System.Array.FindIndex(eyes.sharedMaterials, m => m.name.EndsWith("_eye"));
            Vector3[] eyePoints = eyeMesh.vertices;
            float high = eyes.sharedMesh.GetTriangles(slot).Average(i => (Quaternion.Inverse(body.rotation) * (eyes.transform.TransformPoint(eyePoints[i]) - head.position) / body.lossyScale.y).y);
            float OnHead(int v) { BoneWeight w = weights[v]; float s = 0f; foreach ((int b, float a) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) }) if (b == bone || b == neck) s += a; return s; }
            bool Free(Vector3 p) => Mathf.Abs(p.y - high - .003f) < .021f && p.z > .035f && Mathf.Abs(p.x) < .068f;
            var faces = new List<int>();
            int[] all = from.GetTriangles(face);
            for (int i = 0; i < all.Length; i += 3)
            {
                int a = all[i], b = all[i + 1], c = all[i + 2];
                if (OnHead(a) < .35f || OnHead(b) < .35f || OnHead(c) < .35f) continue;
                Vector3 middle = (Seen(at[a]) + Seen(at[b]) + Seen(at[c])) / 3f;
                if (!Free(middle)) { faces.Add(a); faces.Add(b); faces.Add(c); }
            }
            float scale = 1f / skin.transform.lossyScale.y;
            for (int v = 0; v < points.Length; v++)
            {
                Vector3 p = Seen(at[v]);
                // Cloth over a head: thicker where the hair is under it, and it spans what is hollow.
                float thick = .009f + .016f * Mathf.InverseLerp(.0f, -.07f, p.z - .02f) * Mathf.InverseLerp(-.06f, .03f, p.y - high) + .012f * Mathf.InverseLerp(high + .03f, high + .10f, p.y) + .0025f * Mathf.Sin(p.y * 260f + p.x * 55f);
                points[v] += normals[v] * (thick * scale);
            }
            Mesh shell = Object.Instantiate(from);
            shell.vertices = points;
            shell.subMeshCount = 1;
            shell.SetTriangles(faces, 0);
            shell.RecalculateNormals();
            var cover = new GameObject("Cover").AddComponent<SkinnedMeshRenderer>();
            cover.gameObject.layer = skin.gameObject.layer;
            cover.transform.SetParent(skin.transform.parent, false);
            cover.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            cover.transform.localScale = skin.transform.localScale;
            cover.sharedMesh = Kept(shell, $"Cover {skin.GetComponentInParent<VillagerBody>().name}");
            (cover.bones, cover.rootBone, cover.localBounds, cover.sharedMaterial) = (skin.bones, skin.rootBone, skin.localBounds, look);
        }
    }
}
