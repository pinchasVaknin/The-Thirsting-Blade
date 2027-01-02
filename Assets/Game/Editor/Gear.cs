using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// What is worn on the head: masks, scarves. The models of make_gear.py lie where they are worn while the body is at rest; here they are given to its bones.
    /// </summary>
    internal static class Gear
    {
        /// <summary>A mask goes with the head alone.</summary>
        public static void Mask(GameObject person, string name) => Wear(person, name, 0f, 0f);

        /// <summary>A scarf goes with the head at its upper rim, with the chest at its lower one, and with the neck between them.</summary>
        public static void Scarf(GameObject person, string name) => Wear(person, name, .62f, .30f);

        /// <summary>A hat goes with the head; each of them has his own, for heads and hair are not alike.</summary>
        public static void Hat(GameObject person) => Wear(person, "StrawHat_" + person.name, 0f, 0f);

        /// <summary>What is worn over the shirt (vest, cape) goes with whatever of the trunk lies under it, without a simulation of its own.</summary>
        public static void Over(GameObject person, string name)
        {
            var animator = person.GetComponentInChildren<Animator>();
            Transform body = animator.transform;
            HumanBodyBones[] named = { HumanBodyBones.Chest, HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.UpperChest, HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder };
            Transform[] bones = named.Select(b => animator.GetBoneTransform(b)).Where(b => b != null).ToArray();
            (Mesh mesh, Material[] materials) = Brought(body, name);
            var near = Trunk(person, body, bones);
            mesh.boneWeights = mesh.vertices.Select(at =>
            {
                // The mean of what lies near: with the nearest alone its folds would show in the fur.
                var sums = new float[bones.Length];
                foreach ((Vector3 place, BoneWeight w) in near)
                {
                    float off = (place - at).sqrMagnitude;
                    if (off > .04f) continue;
                    float counts = Mathf.Exp(-off / .0025f);
                    sums[w.boneIndex0] += w.weight0 * counts;
                    sums[w.boneIndex1] += w.weight1 * counts;
                    sums[w.boneIndex2] += w.weight2 * counts;
                    sums[w.boneIndex3] += w.weight3 * counts;
                }
                int[] most = Enumerable.Range(0, sums.Length).OrderByDescending(i => sums[i]).Take(4).ToArray();
                float all = most.Sum(i => sums[i]);
                if (all <= 0f) return new BoneWeight { boneIndex0 = 0, weight0 = 1f };
                return new BoneWeight { boneIndex0 = most[0], weight0 = sums[most[0]] / all, boneIndex1 = most[1], weight1 = sums[most[1]] / all, boneIndex2 = most[2], weight2 = sums[most[2]] / all, boneIndex3 = most[3], weight3 = sums[most[3]] / all };
            }).ToArray();
            Hang(person, body, name, mesh, bones, materials);
        }

        /// <summary>
        /// The bundle and the mat go with his back as one thing, on a bone of their own that lies as he stands: the quiver hangs on it too (<see cref="Bow"/>). The strap lies on the kimono and goes with whatever is below it.
        /// </summary>
        public static void Bag(GameObject person)
        {
            var animator = person.GetComponentInChildren<Animator>();
            Transform body = animator.transform;
            HumanBodyBones[] named = { HumanBodyBones.Chest, HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.UpperChest, HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder };
            Transform[] bones = named.Select(b => animator.GetBoneTransform(b)).Where(b => b != null).ToArray();
            var carried = new GameObject(BagModel.Carried).transform;
            carried.SetParent(bones[0], false);
            carried.SetPositionAndRotation(body.position, body.rotation);
            bones = bones.Append(carried).ToArray();
            var near = Trunk(person, body, bones);
            var model = (GameObject)Object.Instantiate(Paths.Load<GameObject>($"{Paths.Models}/BagWorn.fbx"), body);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var filter = model.GetComponentInChildren<MeshFilter>();
            Material[] materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            Matrix4x4 place = body.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            Mesh mesh = Object.Instantiate(filter.sharedMesh);
            mesh.name = "BagWorn";
            mesh.vertices = mesh.vertices.Select(v => place.MultiplyPoint3x4(v)).ToArray();
            mesh.normals = mesh.normals.Select(n => place.MultiplyVector(n).normalized).ToArray();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var bound = Enumerable.Repeat(new BoneWeight { boneIndex0 = bones.Length - 1, weight0 = 1f }, mesh.vertexCount).ToArray();
            Vector3[] all = mesh.vertices;
            foreach (int i in mesh.GetTriangles(System.Array.FindIndex(materials, m => m.name == "bag_strap")).Distinct())
            {
                float least = float.MaxValue;
                foreach ((Vector3 at, BoneWeight weight) in near) { float off = (at - all[i]).sqrMagnitude; if (off < least) (least, bound[i]) = (off, weight); }
            }
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * body.localToWorldMatrix).ToArray();
            mesh.boneWeights = bound;
            Object.DestroyImmediate(model);
            string file = $"{Paths.Models}/BagWorn_worn.asset";
            AssetDatabase.DeleteAsset(file);
            var keeps = new SerializedObject(mesh); // the check of what he wears reads its shape in the game
            keeps.FindProperty("m_IsReadable").boolValue = true;
            keeps.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(mesh, file);
            var worn = new GameObject(BagModel.Worn) { layer = person.layer };
            worn.transform.SetParent(body, false);
            var skin = worn.AddComponent<SkinnedMeshRenderer>();
            (skin.sharedMesh, skin.bones, skin.rootBone, skin.sharedMaterials) = (mesh, bones, bones[0], materials);
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.4f);
        }

        /// <param name="head">From this share of its height on it goes with the head; below <paramref name="chest"/> with the chest.</param>
        private static void Wear(GameObject person, string name, float head, float chest)
        {
            var animator = person.GetComponentInChildren<Animator>();
            Transform body = animator.transform;
            (Mesh mesh, Material[] materials) = Brought(body, name);
            Transform[] bones = { animator.GetBoneTransform(HumanBodyBones.Head), animator.GetBoneTransform(HumanBodyBones.Neck), animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest) };
            float low = mesh.bounds.min.y, high = mesh.bounds.size.y;
            mesh.boneWeights = mesh.vertices.Select(v =>
            {
                float at = (v.y - low) / high, middle = (head + chest) * .5f;
                if (head <= 0f) return new BoneWeight { boneIndex0 = 0, weight0 = 1f };
                float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(middle, head, at)), down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(middle, chest, at));
                return new BoneWeight { boneIndex0 = 0, weight0 = up, boneIndex1 = 1, weight1 = 1f - up - down, boneIndex2 = 2, weight2 = down };
            }).ToArray();
            Hang(person, body, name, mesh, bones, materials);
        }

        /// <summary>A model as it lies where it is worn, in the place of the body at rest.</summary>
        private static (Mesh, Material[]) Brought(Transform body, string name)
        {
            var model = (GameObject)Object.Instantiate(Paths.Load<GameObject>($"{Paths.Models}/{name}.fbx"), body);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var filter = model.GetComponentInChildren<MeshFilter>();
            Material[] materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            Mesh source = filter.sharedMesh;
            Matrix4x4 place = body.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var mesh = new Mesh { name = name };
            mesh.vertices = source.vertices.Select(v => place.MultiplyPoint3x4(v)).ToArray();
            mesh.normals = source.normals.Select(n => place.MultiplyVector(n).normalized).ToArray();
            mesh.uv = source.uv;
            mesh.triangles = source.triangles;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Object.DestroyImmediate(model);
            return (mesh, materials);
        }

        private static void Hang(GameObject person, Transform body, string name, Mesh mesh, Transform[] bones, Material[] materials)
        {
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * body.localToWorldMatrix).ToArray();
            string file = $"{Paths.Models}/{name}_worn.asset";
            AssetDatabase.DeleteAsset(file);
            AssetDatabase.CreateAsset(mesh, file);

            var worn = new GameObject(name) { layer = person.layer };
            worn.transform.SetParent(body, false);
            var skin = worn.AddComponent<SkinnedMeshRenderer>();
            (skin.sharedMesh, skin.bones, skin.rootBone, skin.sharedMaterials, skin.updateWhenOffscreen) = (mesh, bones, bones[0], materials, false);
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.2f);
        }

        /// <summary>Every corner of his clothes that hangs on these bones alone, and by how much on each.</summary>
        private static System.Collections.Generic.List<(Vector3 At, BoneWeight Weight)> Trunk(GameObject person, Transform body, Transform[] bones)
        {
            var near = new System.Collections.Generic.List<(Vector3 At, BoneWeight Weight)>();
            foreach (SkinnedMeshRenderer cloth in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int[] ours = cloth.bones.Select(b => System.Array.IndexOf(bones, b)).ToArray();
                Matrix4x4[] rest = cloth.sharedMesh.bindposes;
                Vector3[] places = cloth.sharedMesh.vertices;
                BoneWeight[] weights = cloth.sharedMesh.boneWeights;
                for (int i = 0; i < places.Length; i++)
                {
                    BoneWeight w = weights[i];
                    int Of(int bone, float weight) => weight > 0f ? ours[bone] : 0;
                    (int a, int b, int c, int d) = (Of(w.boneIndex0, w.weight0), Of(w.boneIndex1, w.weight1), Of(w.boneIndex2, w.weight2), Of(w.boneIndex3, w.weight3));
                    if (a < 0 || b < 0 || c < 0 || d < 0) continue; // sleeves and arms
                    Vector3 at = body.InverseTransformPoint(cloth.bones[w.boneIndex0].TransformPoint(rest[w.boneIndex0].MultiplyPoint3x4(places[i])));
                    near.Add((at, new BoneWeight { boneIndex0 = a, weight0 = w.weight0, boneIndex1 = b, weight1 = w.weight1, boneIndex2 = c, weight2 = w.weight2, boneIndex3 = d, weight3 = w.weight3 }));
                }
            }
            return near;
        }
    }
}
