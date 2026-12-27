using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.EditorTools
{
    /// <summary>Takes pictures of the first region in the light of the game. Nothing is saved to the scenes.</summary>
    internal sealed class Photographer
    {
        private const int Width = 1600, Height = 900;
        private readonly Camera _camera;
        private readonly RenderTexture _target;
        private readonly string _folder;

        public Photographer(string folder, float fieldOfView = 50f)
        {
            EditorSceneManager.OpenScene($"{Paths.Scenes}/{MainScene.SceneName}.unity", OpenSceneMode.Single);
            EditorSceneManager.OpenScene($"{Paths.Scenes}/{ValeRegion.SceneName}.unity", OpenSceneMode.Additive);
            foreach (Animator person in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) person.gameObject.SetActive(false);
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.fieldOfView = fieldOfView;
            _camera.nearClipPlane = .1f;
            _camera.farClipPlane = 260f;
            _camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            _camera.targetTexture = _target = new RenderTexture(Width, Height, 24);
            Directory.CreateDirectory(_folder = folder);
        }

        public void Shoot(string name, Vector3 eye, Vector3 at)
        {
            _camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            _camera.Render(); // the first picture comes out before the lighting is ready
            _camera.Render();
            RenderTexture.active = _target;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            File.WriteAllBytes($"{_folder}/{name}.png", picture.EncodeToPNG());
        }

        public static Vector3 Ground(Vector3 p)
        {
            p.y = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y;
            return p;
        }
    }
}
