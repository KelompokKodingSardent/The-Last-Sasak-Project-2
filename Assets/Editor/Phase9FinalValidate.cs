using System.IO;
using System.Text;
using TheLastSasak.Diagnostics;
using TheLastSasak.Editor.Integration;
using TheLastSasak.Editor.QualityGates;
using TheLastSasak.World.Events;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Phase 9 final validate. Menu-only — no InitializeOnLoad / flag auto-trigger.
/// </summary>
internal static class Phase9FinalValidate
{
    const string ReportPath = "Temp/phase9-final-report.txt";

    [MenuItem("The Last Sasak/Integration/T-120..T-128 Phase 9 Final Validate")]
    static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== Phase 9 Final Validate ===");

        // Force Level1 rewire so GreedBell placeholder is replaced.
        Level1VerticalSliceIntegration.Execute();
        Level1VerticalSliceIntegration.Validate();

        // Explicit GreedBell presence check
        string prev = SceneManager.GetActiveScene().path;
        EditorSceneManager.OpenScene(Level1VerticalSliceIntegration.Level1ScenePath, OpenSceneMode.Single);
        var greed = Object.FindFirstObjectByType<GreedBellController>(FindObjectsInactive.Include);
        sb.AppendLine(greed != null
            ? "GreedBellController: FOUND in Level1_VerticalSlice"
            : "GreedBellController: MISSING in Level1_VerticalSlice");
        if (!string.IsNullOrEmpty(prev))
            EditorSceneManager.OpenScene(prev, OpenSceneMode.Single);

        EditorApplication.ExecuteMenuItem("The Last Sasak/Integration/T-124 Validate Project (Unifier)");
        EditorApplication.ExecuteMenuItem("The Last Sasak/Quality Gates/T-128 Validate Curated Chunk Sequencer");

        var det = QualityGateRunner.EvaluateAllDeterministic();
        var perf = QualityGateRunner.EvaluatePerformanceScaffold();
        sb.AppendLine(QualityGateRunner.FormatReport(det, includePerformanceScaffold: false));
        sb.AppendLine(perf.ToString());
        sb.AppendLine(PerformanceStressHarness.EvaluateSubsystemContracts().Format(includeFps: false));

        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        File.WriteAllText(ReportPath, sb.ToString());
        Debug.Log(sb.ToString());
    }
}
