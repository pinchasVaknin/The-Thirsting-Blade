using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Photographs both arms raised to every side, bare and dressed, close to the shoulders: here a shoulder that does not go along with its arm, an armpit
    /// that collapses or a sleeve that tears is seen at once. A row from the front, then the same from behind.
    /// </summary>
    public static class ArmSheet
    {
        private const int Size = 480, Across = 5;
        /// <summary>Upper arm and forearm of the left arm: aside, up, ahead.</summary>
        private static readonly (string name, Vector3 upper, Vector3 lower)[] Arms =
        {
            ("down", new Vector3(.12f, -1f, .02f), new Vector3(.05f, -1f, .2f)),
            ("side 45", new Vector3(1f, -1f, .1f), new Vector3(1f, -1f, .3f)),
            ("side 90", new Vector3(1f, 0f, .1f), new Vector3(1f, 0f, .25f)),
            ("side 135", new Vector3(1f, 1f, .1f), new Vector3(1f, 1.1f, .3f)),
            ("up", new Vector3(.2f, 1f, .1f), new Vector3(.05f, 1f, .2f)),
            ("front 90", new Vector3(.12f, 0f, 1f), new Vector3(.05f, .1f, 1f)),
            ("front 135", new Vector3(.15f, 1f, 1f), new Vector3(-.05f, 1.2f, 1f)),
            ("across", new Vector3(-.35f, -.1f, 1f), new Vector3(-1f, .1f, .6f)),
            ("elbow bent", new Vector3(.75f, -.1f, .7f), new Vector3(-.5f, 1f, .4f)),
            ("back", new Vector3(.25f, -1f, -.8f), new Vector3(.1f, -1f, -.1f))
        };

        [MenuItem("Game/Photograph Arms")]
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.75f, .75f, .8f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2.4f;
            sun.shadows = LightShadows.Soft;
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.5f, .52f, .55f);
            camera.orthographic = true;
            camera.orthographicSize = .62f;
            var target = new RenderTexture(Size, Size, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render(); // the very first picture comes out before the lighting is ready
            string folder = Path.GetFullPath("TestResults/Arms");
            Directory.CreateDirectory(folder);
            Photograph("Bare_Player", camera, sun, target, $"{folder}/Bare_Player.png"); // materials that were never drawn come out black; the second round is good
            foreach (string who in new[] { "Bare_Player", "Player", "Ronin" }) Photograph(who, camera, sun, target, $"{folder}/{who}.png");
        }

        private static void Photograph(string who, Camera camera, Light sun, RenderTexture target, string file)
        {
            GameObject person = Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/{who}.prefab"));
            var animator = person.GetComponentInChildren<Animator>();
            // Made while the body still stands in its T-pose.
            var joints = new HumanJoints(animator);
            ArmRig left = new ArmRig(animator, false, joints), right = new ArmRig(animator, true, joints);
            var twist = new TwistBones(animator);
            person.TryGetComponent(out GarmentCloth cloth);
            if (cloth != null) Call(cloth, "Awake");
            var sheet = new Texture2D(Size * Across, Size * 2 * (Arms.Length / Across), TextureFormat.RGB24, false);
            for (int i = 0; i < Arms.Length; i++)
            {
                (string _, Vector3 upper, Vector3 lower) = Arms[i];
                foreach (ArmRig arm in new[] { left, right })
                {
                    float side = arm == left ? -1f : 1f;
                    arm.RelaxShoulder(4.5f);
                    arm.Hang(Quaternion.identity, Vector3.Scale(upper, new Vector3(side, 1f, 1f)).normalized, Vector3.Scale(lower, new Vector3(side, 1f, 1f)).normalized, .3f);
                }
                twist.Apply();
                if (cloth != null) cloth.Settle();
                GameObject still = Freeze(person);
                for (int view = 0; view < 2; view++)
                {
                    Quaternion around = Quaternion.Euler(0f, view == 0 ? 200f : 20f, 0f);
                    camera.transform.SetPositionAndRotation(new Vector3(0f, 1.42f, 0f) - around * Vector3.forward * 5f, around);
                    sun.transform.rotation = around * Quaternion.Euler(40f, 35f, 0f);
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, Size, Size), i % Across * Size, (2 * (Arms.Length / Across - 1 - i / Across) + 1 - view) * Size);
                }
                Object.DestroyImmediate(still);
            }
            sheet.Apply();
            File.WriteAllBytes(file, sheet.EncodeToPNG());
            if (cloth != null) Call(cloth, "OnDestroy");
            Object.DestroyImmediate(person);
        }

        private static void Call(Component target, string method) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        /// <summary>Skinning normally happens once per frame; a baked copy shows the pose of this very moment.</summary>
        private static GameObject Freeze(GameObject person)
        {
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
                copy.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                skin.enabled = false;
            }
            return still;
        }
    }
}
