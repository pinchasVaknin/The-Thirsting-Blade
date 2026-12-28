using System;
using System.IO;
using System.Reflection;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>Photographs every character from all sides in each calm stance, so a badly rigged model is seen before it reaches the game.</summary>
    public static class PoseSheet
    {
        private const int Size = 420;
        private static readonly (string name, float duel, float speed)[] Stances = { ("idle", 0f, 0f), ("walk", 0f, 1.55f), ("run", 0f, 4.4f), ("ready", 1f, 0f) };
        private static readonly float[] Angles = { 0f, 45f, 90f, 180f };

        [MenuItem("Game/Photograph Characters")]
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.6f, .6f, .65f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.45f, .47f, .5f);
            camera.orthographic = true;
            var target = new RenderTexture(Size, Size, 24);
            camera.targetTexture = target;
            camera.Render(); // the very first picture comes out before the lighting is ready
            string folder = Path.GetFullPath("TestResults/Poses");
            Directory.CreateDirectory(folder);

            foreach (string who in new[] { "Body", "Player", "Ronin", "Dressed_Ronin" })
            {
                GameObject person = Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/{who}.prefab"));
                var animator = person.GetComponentInChildren<Animator>();
                WakeUp(person);
                var sheet = new Texture2D(Size * Angles.Length, Size * (Stances.Length + 1), TextureFormat.RGB24, false);
                for (int row = 0; row <= Stances.Length; row++)
                {
                    if (row > 0) Pose(animator, Stances[row - 1]);
                    GameObject still = Freeze(person);
                    for (int i = 0; i < Angles.Length; i++)
                    {
                        // The top row is the untouched model; the others are the animated stances.
                        Quaternion around = Quaternion.Euler(0f, 180f + Angles[i], 0f);
                        camera.orthographicSize = 1f;
                        camera.transform.SetPositionAndRotation(new Vector3(0f, .95f, 0f) - around * Vector3.forward * 5f, around);
                        sun.transform.rotation = around * Quaternion.Euler(35f, 30f, 0f);
                        camera.Render();
                        RenderTexture.active = target;
                        sheet.ReadPixels(new Rect(0, 0, Size, Size), i * Size, (Stances.Length - row) * Size);
                    }
                    Object.DestroyImmediate(still);
                }
                sheet.Apply();
                File.WriteAllBytes($"{folder}/{who}.png", sheet.EncodeToPNG());
                Debug.Log($"POSES {who} " + Describe(animator));
                if (who == "Body" || who == "Player") PhotographSword(person, animator, camera, sun, target, $"{folder}/{who}_sword.png");
                Object.DestroyImmediate(person);
            }
        }

        /// <summary>The sword in every direction, seen from the front: guards, raised cuts, and cuts passing through the target.</summary>
        private static void PhotographSword(GameObject person, Animator animator, Camera camera, Light sun, RenderTexture target, string file)
        {
            var sword = person.GetComponent<SwordAnimator>();
            var sheet = new Texture2D(Size * 8, Size * 3, TextureFormat.RGB24, false);
            Quaternion around = Quaternion.Euler(0f, 205f, 0f);
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.05f, .1f) - around * Vector3.forward * 5f, around);
            sun.transform.rotation = around * Quaternion.Euler(35f, 30f, 0f);
            for (int row = 0; row < 3; row++)
            for (int i = 0; i < 8; i++)
            {
                BladeLine line = BladeLine.At(i * 45f);
                animator.Rebind();
                animator.SetFloat("Duel", 1f);
                for (int k = 0; k < 12; k++) animator.Update(.05f);
                sword.Show(row == 0 ? SwordPoses.Guard(line, 1f) : SwordPoses.Cut(line, row == 1 ? 0f : .6f));
                GameObject still = Freeze(person);
                camera.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, Size, Size), i * Size, (2 - row) * Size);
                Object.DestroyImmediate(still);
            }
            sheet.Apply();
            File.WriteAllBytes(file, sheet.EncodeToPNG());
        }

        private static void Pose(Animator animator, (string name, float duel, float speed) stance)
        {
            animator.Rebind();
            animator.SetFloat("Duel", stance.duel);
            animator.SetFloat("Speed", stance.speed);
            animator.SetFloat("PlayRate", 1f);
            for (int i = 0; i < 12; i++) animator.Update(.05f);
            Call(animator.GetComponentInParent<SwordAnimator>(), "LateUpdate");
            Debug.Log($"POSES {animator.transform.parent.name} {stance.name} " + Describe(animator));
        }

        /// <summary>Components do not start by themselves outside play mode, so start the ones that shape the body.</summary>
        internal static void WakeUp(GameObject person)
        {
            foreach (Type type in new[] { typeof(CharacterMotor), typeof(Combatant), typeof(BodyAnimator), typeof(SwordAnimator), typeof(GarmentCloth), typeof(HangingCloth) })
                if (person.TryGetComponent(type, out Component part)) Call(part, "Awake");
        }

        internal static void Call(Component target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        /// <summary>Skinning normally happens once per frame; a baked copy shows the pose of this very moment.</summary>
        internal static GameObject Freeze(GameObject person)
        {
            foreach (ICloth cloth in person.GetComponents<ICloth>()) cloth.Settle();
            var still = new GameObject("Still");
            foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                var copy = new GameObject(skin.name);
                copy.transform.SetParent(still.transform);
                copy.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                copy.transform.localScale = skin.transform.lossyScale;
                copy.AddComponent<MeshFilter>().sharedMesh = mesh;
                var seen = copy.AddComponent<MeshRenderer>();
                seen.sharedMaterials = skin.sharedMaterials;
                var own = new MaterialPropertyBlock(); // shut eyes
                for (int slot = 0; slot < seen.sharedMaterials.Length; slot++)
                {
                    skin.GetPropertyBlock(own, slot);
                    if (!own.isEmpty) seen.SetPropertyBlock(own, slot);
                }
                skin.enabled = false;
            }
            return still;
        }

        private static string Describe(Animator a)
        {
            string At(HumanBodyBones b) => a.GetBoneTransform(b).position.ToString("F2");
            return $"neck {At(HumanBodyBones.Neck)} head {At(HumanBodyBones.Head)} chest {At(HumanBodyBones.Chest)} armL {At(HumanBodyBones.LeftUpperArm)} elbowL {At(HumanBodyBones.LeftLowerArm)} handL {At(HumanBodyBones.LeftHand)} handR {At(HumanBodyBones.RightHand)}";
        }
    }
}
