using System.IO;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// The models for the pictures in the practice house: fighters in poses of the game itself, seen from the side, so that what hangs there is what can be done.
    /// Tools/AssetPipeline/make_paintings.py paints from them with a brush.
    /// </summary>
    public static class PaintingModels
    {
        private const int Size = 720;
        public const string Folder = "TestResults/Paintings";

        [MenuItem("Game/Photograph Models For Paintings")]
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.75f, .75f, .75f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            (sun.type, sun.intensity) = (LightType.Directional, 1.5f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            (camera.clearFlags, camera.backgroundColor, camera.orthographic, camera.orthographicSize) = (CameraClearFlags.SolidColor, new Color(1f, 0f, 1f), true, 1.45f);
            var film = new RenderTexture(Size, Size, 24);
            camera.targetTexture = film;
            camera.Render(); // the very first picture comes out before the lighting is ready
            Directory.CreateDirectory(Folder);

            SwordPose Raised(float angle) => SwordPoses.Cut(BladeLine.At(angle), 0f);
            SwordPose Falls(float angle, float t = .5f) => SwordPoses.Cut(BladeLine.At(angle), t);
            SwordPose Guards(float angle) => SwordPoses.Guard(BladeLine.At(angle), 1f);
            // The one on the left, and the one on the right.
            var pairs = new[]
            {
                (Raised(0f), Guards(0f)), (Falls(90f, .4f), Guards(-90f)), (SwordPoses.Cut(BladeLine.Thrust, .75f), Guards(90f)),
                (SwordPoses.Ready, Raised(-45f)), (Raised(180f), SwordPoses.Ready), (Falls(0f, .55f), Falls(45f, .1f))
            };
            foreach (bool left in new[] { true, false })
            {
                string who = left ? "Player" : "Dressed_Ronin";
                GameObject person = Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/{who}.prefab"));
                var animator = person.GetComponentInChildren<Animator>();
                PoseSheet.WakeUp(person);
                var sword = person.GetComponent<SwordAnimator>();
                // He looks along z: seen from his left he looks to the left, and from his right to the right.
                Quaternion around = Quaternion.Euler(0f, left ? -78f : 78f, 0f);
                camera.transform.SetPositionAndRotation(new Vector3(0f, 1.2f, .15f) - around * Vector3.forward * 5f, around);
                sun.transform.rotation = Quaternion.Euler(48f, left ? -120f : 120f, 0f);
                for (int i = 0; i < pairs.Length; i++)
                {
                    animator.Rebind();
                    animator.SetFloat("Duel", 1f);
                    for (int k = 0; k < 12; k++) animator.Update(.05f);
                    sword.Show(left ? pairs[i].Item1 : pairs[i].Item2);
                    GameObject still = PoseSheet.Freeze(person);
                    camera.Render();
                    RenderTexture.active = film;
                    var picture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
                    picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                    File.WriteAllBytes($"{Folder}/{i}_{(left ? "left" : "right")}.png", picture.EncodeToPNG());
                    Object.DestroyImmediate(picture);
                    Object.DestroyImmediate(still);
                }
                Object.DestroyImmediate(person);
            }
        }
    }
}
