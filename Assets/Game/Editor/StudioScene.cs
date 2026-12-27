using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>An empty hall with a one-metre grid, where movements are filmed and judged.</summary>
    internal static class StudioScene
    {
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.62f, .66f, .72f);
            RenderSettings.ambientEquatorColor = new Color(.45f, .46f, .48f);
            RenderSettings.ambientGroundColor = new Color(.25f, .24f, .23f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, 35f, 0f);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = Vector3.down * .5f;
            floor.transform.localScale = new Vector3(60f, 1f, 60f);
            floor.GetComponent<Renderer>().sharedMaterial = ArtSetup.Material("studio_floor");
            for (int i = -30; i <= 30; i++) { Line(new Vector3(i, 0f, 0f), new Vector3(.015f, .004f, 60f)); Line(new Vector3(0f, 0f, i), new Vector3(60f, .004f, .015f)); }

            var view = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            view.gameObject.AddComponent<AudioListener>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.36f, .39f, .43f);
            view.fieldOfView = 42f;
            view.nearClipPlane = .1f;
            Paths.Wire(new GameObject("Studio").AddComponent<MotionStudio>(), ("blue", Paths.Load<GameObject>(Paths.Prefabs + "/Player.prefab")), ("red", Paths.Load<GameObject>(Paths.Prefabs + "/Ronin.prefab")), ("bareBlue", Paths.Load<GameObject>(Paths.Prefabs + "/Bare_Player.prefab")), ("bareRed", Paths.Load<GameObject>(Paths.Prefabs + "/Bare_Ronin.prefab")), ("view", view));
            EditorSceneManager.SaveScene(scene, $"{Paths.Scenes}/{MotionStudio.SceneName}.unity");
        }

        private static void Line(Vector3 at, Vector3 size)
        {
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(line.GetComponent<Collider>());
            line.name = "Line";
            line.transform.position = at;
            line.transform.localScale = size;
            line.GetComponent<Renderer>().sharedMaterial = ArtSetup.Material("studio_line");
        }
    }
}
