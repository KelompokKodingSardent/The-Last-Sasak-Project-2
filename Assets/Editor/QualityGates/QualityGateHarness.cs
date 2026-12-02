using System.Collections.Generic;
using System.Text;
using TheLastSasak.Diagnostics;
using UnityEditor;
using UnityEngine;

namespace TheLastSasak.Editor.QualityGates
{
    /// <summary>
    /// T-125 — Editor entry points for §45 Quality Gates / §43 stress scaffolds.
    /// Complements Integration validators from T-120–T-124.
    /// </summary>
    public static class QualityGateHarness
    {
        const string MenuRunDeterministic =
            "The Last Sasak/Quality Gates/T-125 Run Deterministic Gates (45.1-45.10)";
        const string MenuRunPoolLogic =
            "The Last Sasak/Quality Gates/T-125 Run Pool Safety Logic (45.7)";
        const string MenuRunPerformanceScaffold =
            "The Last Sasak/Quality Gates/T-125 Performance Stress Scaffold (45.11)";
        const string MenuEnsureSceneRunner =
            "The Last Sasak/Quality Gates/T-125 Ensure Scene QualityGateRunner";

        [MenuItem(MenuRunDeterministic)]
        public static void RunDeterministicGates()
        {
            List<QualityGateResult> results = QualityGateRunner.EvaluateAllDeterministic();
            string report = QualityGateRunner.FormatReport(results, includePerformanceScaffold: false);
            bool failed = false;
            for (int i = 0; i < results.Count; i++)
            {
                if (!results[i].Passed)
                {
                    failed = true;
                    break;
                }
            }

            if (failed)
                Debug.LogError(report);
            else
                Debug.Log(report);

            EditorUtility.DisplayDialog(
                "T-125 Quality Gates",
                failed ? "One or more gates FAILED — see Console." : "All deterministic gates PASSED (§45.1–45.10).",
                "OK");
        }

        [MenuItem(MenuRunPoolLogic)]
        public static void RunPoolSafetyLogic()
        {
            QualityGateResult result = QualityGateRunner.EvaluatePoolSafetyLogic();
            if (result.Passed)
                Debug.Log(result.ToString());
            else
                Debug.LogError(result.ToString());
        }

        [MenuItem(MenuRunPerformanceScaffold)]
        public static void RunPerformanceScaffold()
        {
            QualityGateResult result = QualityGateRunner.EvaluatePerformanceScaffold();
            var sb = new StringBuilder();
            sb.AppendLine(result.ToString());
            sb.AppendLine("Record Dev vs Release FPS separately on GTX 1050 Ti / Iris Xe baselines (§43.1).");
            sb.AppendLine("PlayMode stress: 50 enemies / 100 projectiles / 150 XP gems @ 1920×1080 for 60s.");
            if (result.Passed)
                Debug.Log(sb.ToString());
            else
                Debug.LogError(sb.ToString());
        }

        [MenuItem(MenuEnsureSceneRunner)]
        public static void EnsureSceneRunner()
        {
            QualityGateRunner existing = Object.FindFirstObjectByType<QualityGateRunner>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.Log("[T-125] QualityGateRunner already present in scene.");
                return;
            }

            var go = new GameObject("--- T-125 QualityGateRunner ---");
            go.AddComponent<QualityGateRunner>();
            go.AddComponent<SystemDiagnosticsRunner>();
            go.AddComponent<SeedReproducibilityHarness>();
            Undo.RegisterCreatedObjectUndo(go, "Create T-125 QualityGateRunner");
            Selection.activeGameObject = go;
            Debug.Log("[T-125] Created scene QualityGateRunner + SystemDiagnosticsRunner + SeedReproducibilityHarness.");
        }
    }
}
