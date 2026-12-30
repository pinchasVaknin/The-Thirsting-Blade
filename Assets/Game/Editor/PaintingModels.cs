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
            MakeSkills(camera, sun, film, ("cut", Falls(-52f, .62f), false), ("thrust", SwordPoses.Cut(BladeLine.Thrust, .75f), false), ("guard", Guards(-38f), false), ("kick", SwordPoses.Ready, true), ("charge", SwordPoses.Raised(BladeLine.At(-28f), true), false), ("turn", Falls(90f, .55f), false));
            MakeFilms(camera, sun);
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
                HideBag(person);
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

        /// <summary>Whoever shows how to fight carries nothing.</summary>
        private static void HideBag(GameObject person)
        {
            foreach (Renderer one in person.GetComponentsInChildren<Renderer>()) if (one.name == BagModel.Worn) one.gameObject.SetActive(false);
        }

        public const int Moments = 25;
        private const int Small = 320;

        /// <summary>The movements that are seen behind the burning scroll, before red and before green: from the difference make_skill_textures.py knows where he is.</summary>
        private static void MakeFilms(Camera camera, Light sun)
        {
            RenderTexture before = camera.targetTexture;
            Color behind = camera.backgroundColor;
            float size = camera.orthographicSize;
            var film = new RenderTexture(Small, Small, 24);
            camera.targetTexture = film;
            float Eased(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
            BladeLine falls = BladeLine.At(-52f), guards = BladeLine.At(-38f);
            foreach (string name in new[] { "cut", "thrust", "guard", "kick", "charge" })
            {
                GameObject person = Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/Player.prefab"));
                var animator = person.GetComponentInChildren<Animator>();
                PoseSheet.WakeUp(person);
                HideBag(person);
                Quaternion around = Quaternion.Euler(0f, name == "guard" ? -140f : -78f, 0f);
                camera.orthographicSize = 1.06f;
                camera.transform.SetPositionAndRotation(new Vector3(0f, .98f, .34f) - around * Vector3.forward * 5f, around);
                sun.transform.rotation = Quaternion.Euler(48f, -120f, 0f);
                animator.Rebind();
                animator.SetFloat("Duel", 1f);
                for (int k = 0; k < 12; k++) animator.Update(.05f);
                Fighter me = person.GetComponent<Combatant>().Fighter;
                for (int i = 0; i < Moments; i++)
                {
                    float t = i / (Moments - 1f);
                    BladeLine line = name == "thrust" ? BladeLine.Thrust : falls;
                    SwordPose pose = name switch
                    {
                        "guard" => SwordPose.Blend(SwordPoses.Ready, SwordPoses.Guard(guards, 1f), Eased(.12f, .42f, t) * (1f - Eased(.78f, 1f, t))),
                        "kick" => SwordPoses.Ready,
                        // Held back for a long time, and gone in a moment.
                        "charge" => t < .62f ? SwordPoses.Windup(SwordPoses.Ready, BladeLine.At(-28f), Eased(0f, .24f, t) + .06f * Eased(.2f, .6f, t), true) : t < .84f ? SwordPoses.Cut(BladeLine.At(-28f), Mathf.InverseLerp(.62f, .84f, t), true) : SwordPose.Blend(SwordPoses.Cut(BladeLine.At(-28f), 1f, true), SwordPoses.Ready, Eased(.86f, 1f, t)),
                        _ => t < .34f ? SwordPose.Blend(SwordPoses.Ready, SwordPoses.Cut(line, 0f), Eased(0f, .32f, t)) : t < .72f ? SwordPoses.Cut(line, Mathf.InverseLerp(.34f, .72f, t)) : SwordPose.Blend(SwordPoses.Cut(line, 1f), SwordPoses.Ready, Eased(.76f, 1f, t))
                    };
                    if (name == "kick")
                    {
                        if (i == 3) me.TryKick();
                        else if (i > 3) for (int k = 0; k < 5; k++) me.Tick(.01f);
                    }
                    person.GetComponent<SwordAnimator>().Show(pose);
                    GameObject still = PoseSheet.Freeze(person);
                    foreach (bool red in new[] { true, false })
                    {
                        camera.backgroundColor = red ? Color.red : Color.green;
                        camera.Render();
                        RenderTexture.active = film;
                        var picture = new Texture2D(Small, Small, TextureFormat.RGB24, false);
                        picture.ReadPixels(new Rect(0, 0, Small, Small), 0, 0);
                        File.WriteAllBytes($"{Folder}/film_{name}_{i:00}_{(red ? "r" : "g")}.png", picture.EncodeToPNG());
                        Object.DestroyImmediate(picture);
                    }
                    Object.DestroyImmediate(still);
                }
                Object.DestroyImmediate(person);
            }
            (camera.targetTexture, camera.backgroundColor, camera.orthographicSize) = (before, behind, size);
        }

        /// <summary>For the scroll of what Ren can do: make_skill_textures.py draws them with ink.</summary>
        private static void MakeSkills(Camera camera, Light sun, RenderTexture film, params (string Name, SwordPose Pose, bool Kicks)[] all)
        {
            foreach ((string name, SwordPose pose, bool kicks) in all)
            {
                GameObject person = Object.Instantiate(Paths.Load<GameObject>($"{Paths.Prefabs}/Player.prefab"));
                var animator = person.GetComponentInChildren<Animator>();
                PoseSheet.WakeUp(person);
                HideBag(person);
                Quaternion around = Quaternion.Euler(0f, name == "guard" ? -140f : -78f, 0f);
                camera.transform.SetPositionAndRotation(new Vector3(0f, 1.15f, .15f) - around * Vector3.forward * 5f, around);
                sun.transform.rotation = Quaternion.Euler(48f, -120f, 0f);
                animator.Rebind();
                animator.SetFloat("Duel", 1f);
                for (int k = 0; k < 12; k++) animator.Update(.05f);
                if (kicks) { Fighter me = person.GetComponent<Combatant>().Fighter; me.TryKick(); for (int k = 0; k < 33; k++) me.Tick(.01f); }
                person.GetComponent<SwordAnimator>().Show(pose);
                GameObject still = PoseSheet.Freeze(person);
                camera.Render();
                RenderTexture.active = film;
                var picture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                File.WriteAllBytes($"{Folder}/skill_{name}.png", picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
                Object.DestroyImmediate(still);
                Object.DestroyImmediate(person);
            }
        }
    }
}
