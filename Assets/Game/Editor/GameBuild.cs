using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Menu "Game": rebuild everything the code generates, open the playable scene, or make a Windows build.</summary>
    public static class GameBuild
    {
        [MenuItem("Game/Rebuild World")]
        public static void RebuildWorld()
        {
            Paths.EnsureFolders();
            ProjectSetup.Apply();
            ArtSetup.Apply();
            PrefabSetup.Apply();
            RebuildScenes();
        }

        [MenuItem("Game/Rebuild Scenes Only")]
        public static void RebuildScenes()
        {
            ValeRegion.Build();
            MainScene.Build(ValeRegion.DefinitionPath);
            StudioScene.Build();
            EditorBuildSettings.scenes = new[] { Scene(MainScene.SceneName), Scene(ValeRegion.SceneName), Scene(MotionStudio.SceneName) };
            AssetDatabase.SaveAssets();
            Debug.Log("World rebuilt");
        }

        [MenuItem("Game/Open Playable Scene")]
        public static void Open() => EditorSceneManager.OpenScene($"{Paths.Scenes}/{MainScene.SceneName}.unity");

        [MenuItem("Game/Build For Windows")]
        public static void BuildWindows()
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene(MainScene.SceneName).path, Scene(ValeRegion.SceneName).path, Scene(MotionStudio.SceneName).path },
                locationPathName = "Builds/Windows/SamuraiWorld.exe", target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"Build {report.summary.result}: {report.summary.totalSize / 1048576} MB in {report.summary.totalTime.TotalSeconds:0} s");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        private static EditorBuildSettingsScene Scene(string name) => new EditorBuildSettingsScene($"{Paths.Scenes}/{name}.unity", true);
    }
}
