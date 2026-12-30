using System.Linq;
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
            BeastSetup.Apply();
        }

        [MenuItem("Game/Rebuild Scenes Only")]
        public static void RebuildScenes()
        {
            ValeRegion.Build();
            CedarRegion.Build();
            BuildMain();
            StudioScene.Build();
            PrologueScene.Build();
            HorseSetup.BuildStudio();
            BeastSetup.BuildStudio();
            EditorBuildSettings.scenes = Scenes;
            AssetDatabase.SaveAssets();
            Debug.Log("World rebuilt");
        }

        /// <summary>Only the scene that never unloads: player, story, tools.</summary>
        [MenuItem("Game/Rebuild Main Scene Only")]
        public static void RebuildMain()
        {
            BuildMain();
            AssetDatabase.SaveAssets();
        }

        /// <summary>For the command line: the menu entry Redraw Map.</summary>
        public static void RedrawMap() => ValeRegion.RedrawMap();

        private static void BuildMain() => MainScene.Build(new[] { ValeRegion.DefinitionPath }.Concat(CedarRegion.Definitions).ToArray());

        /// <summary>Only the cedar forest, when nothing else has changed.</summary>
        [MenuItem("Game/Rebuild Forest Only")]
        public static void RebuildForest()
        {
            CedarRegion.Build();
            BuildMain();
            EditorBuildSettings.scenes = Scenes;
            AssetDatabase.SaveAssets();
        }

        /// <summary>The riding horse and the scene it lives in, when nothing else has changed.</summary>
        public static void RebuildHorse()
        {
            HorseSetup.Rebuild();
            BuildMain();
            AssetDatabase.SaveAssets();
        }

        private static EditorBuildSettingsScene[] Scenes => new[] { MainScene.SceneName, ValeRegion.SceneName, MotionStudio.SceneName, Prologue.SceneName, HorseStudio.SceneName, BeastStudio.SceneName }.Concat(CedarRegion.Scenes).Select(Scene).ToArray();

        [MenuItem("Game/Open Playable Scene")]
        public static void Open() => EditorSceneManager.OpenScene($"{Paths.Scenes}/{MainScene.SceneName}.unity");

        [MenuItem("Game/Build For Windows")]
        public static void BuildWindows() => Build("Builds/Windows", BuildOptions.CompressWithLz4HC);

        /// <summary>Slower, but its self-play report says what every kind of component costs.</summary>
        [MenuItem("Game/Build For Measuring")]
        public static void BuildMeasuring() => Build("Builds/Measuring", BuildOptions.Development);

        private static void Build(string folder, BuildOptions options)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(Scenes, s => s.path),
                locationPathName = folder + "/TheThirstingBlade.exe", options = options, target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"Build {report.summary.result}: {report.summary.totalSize / 1048576} MB in {report.summary.totalTime.TotalSeconds:0} s");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        private static EditorBuildSettingsScene Scene(string name) => new EditorBuildSettingsScene($"{Paths.Scenes}/{name}.unity", true);
    }
}
