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

        /// <param name="head">From this share of its height on it goes with the head; below <paramref name="chest"/> with the chest.</param>
        private static void Wear(GameObject person, string name, float head, float chest)
        {
            var animator = person.GetComponentInChildren<Animator>();
            Transform body = animator.transform;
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

            Transform[] bones = { animator.GetBoneTransform(HumanBodyBones.Head), animator.GetBoneTransform(HumanBodyBones.Neck), animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest) };
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * body.localToWorldMatrix).ToArray();
            float low = mesh.bounds.min.y, high = mesh.bounds.size.y;
            mesh.boneWeights = mesh.vertices.Select(v =>
            {
                float at = (v.y - low) / high, middle = (head + chest) * .5f;
                if (head <= 0f) return new BoneWeight { boneIndex0 = 0, weight0 = 1f };
                float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(middle, head, at)), down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(middle, chest, at));
                return new BoneWeight { boneIndex0 = 0, weight0 = up, boneIndex1 = 1, weight1 = 1f - up - down, boneIndex2 = 2, weight2 = down };
            }).ToArray();
            string file = $"{Paths.Models}/{name}_worn.asset";
            AssetDatabase.DeleteAsset(file);
            AssetDatabase.CreateAsset(mesh, file);

            var worn = new GameObject(name) { layer = person.layer };
            worn.transform.SetParent(body, false);
            var skin = worn.AddComponent<SkinnedMeshRenderer>();
            (skin.sharedMesh, skin.bones, skin.rootBone, skin.sharedMaterials, skin.updateWhenOffscreen) = (mesh, bones, bones[0], materials, false);
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.2f);
        }
    }
}
