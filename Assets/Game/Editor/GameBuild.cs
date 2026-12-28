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
            RebuildPrefabs();
            RebuildScenes();
        }

        [MenuItem("Game/Rebuild Prefabs Only")]
        public static void RebuildPrefabs()
        {
            Paths.EnsureFolders();
            ProjectSetup.Apply();
            Props.MakeMaterials();
            ArtSetup.Apply();
            PrefabSetup.Apply();
            HorseSetup.Apply();
        }

        [MenuItem("Game/Rebuild Scenes Only")]
        public static void RebuildScenes()
        {
            ValeRegion.Build();
            MainScene.Build(ValeRegion.DefinitionPath);
            StudioScene.Build();
            PrologueScene.Build();
            HorseSetup.BuildStudio();
            EditorBuildSettings.scenes = new[] { Scene(MainScene.SceneName), Scene(ValeRegion.SceneName), Scene(MotionStudio.SceneName), Scene(Prologue.SceneName), Scene(HorseStudio.SceneName) };
            AssetDatabase.SaveAssets();
            Debug.Log("World rebuilt");
        }

        [MenuItem("Game/Open Playable Scene")]
        public static void Open() => EditorSceneManager.OpenScene($"{Paths.Scenes}/{MainScene.SceneName}.unity");

        [MenuItem("Game/Build For Windows")]
        public static void BuildWindows() => Build("Builds/Windows", BuildOptions.None);

        /// <summary>Slower, but its self-play report says what every kind of component costs.</summary>
        [MenuItem("Game/Build For Measuring")]
        public static void BuildMeasuring() => Build("Builds/Measuring", BuildOptions.Development);

        private static void Build(string folder, BuildOptions options)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene(MainScene.SceneName).path, Scene(ValeRegion.SceneName).path, Scene(MotionStudio.SceneName).path, Scene(Prologue.SceneName).path, Scene(HorseStudio.SceneName).path },
                locationPathName = folder + "/TheThirstingBlade.exe", options = options, target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"Build {report.summary.result}: {report.summary.totalSize / 1048576} MB in {report.summary.totalTime.TotalSeconds:0} s");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        private static EditorBuildSettingsScene Scene(string name) => new EditorBuildSettingsScene($"{Paths.Scenes}/{name}.unity", true);
    }
}
