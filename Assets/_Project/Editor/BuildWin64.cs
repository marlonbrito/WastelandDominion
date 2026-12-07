using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WastelandDominion.EditorTools
{
    /// <summary>Windows x64 player build. Usable from the menu and from -executeMethod in CI.</summary>
    public static class BuildWin64
    {
        const string ScenePath = "Assets/_Project/Scenes/Battlefield.unity";
        const string OutputFolder = "Builds/Win64";
        const string Executable = "WastelandDominion.exe";

        [MenuItem("Wasteland Dominion/Build Windows x64")]
        public static void BuildMenu()
        {
            Build();
        }

        public static void Build()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[WD] Cena não encontrada. Rode 'Wasteland Dominion/Configurar Projeto' primeiro.");
                if (Application.isBatchMode) EditorApplication.Exit(2);
                return;
            }

            Directory.CreateDirectory(OutputFolder);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputFolder + "/" + Executable,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log("[WD] Build " + summary.result + " | bytes=" + summary.totalSize + " | erros=" + summary.totalErrors + " | saida=" + options.locationPathName);

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }
    }
}
