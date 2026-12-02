using TheLastSasak.Diagnostics;
using UnityEditor;
using UnityEngine;

namespace TheLastSasak.Editor.QualityGates
{
    /// <summary>
    /// T-126 — Editor entry for §43 / §45.11 performance stress contracts.
    /// </summary>
    public static class PerformanceStressMenu
    {
        const string MenuContracts =
            "The Last Sasak/Quality Gates/T-126 Run Performance Contracts (EditMode)";
        const string MenuEnsureHarness =
            "The Last Sasak/Quality Gates/T-126 Ensure PerformanceStressHarness";
        const string MenuPlayModeHint =
            "The Last Sasak/Quality Gates/T-126 PlayMode Stress Instructions";

        [MenuItem(MenuContracts)]
        public static void RunContracts()
        {
            PerformanceStressReport report = PerformanceStressHarness.EvaluateSubsystemContracts();
            string text = "[T-126] " + report.Format(includeFps: false);
            if (report.PassedContracts)
                Debug.Log(text);
            else
                Debug.LogError(text);

            EditorUtility.DisplayDialog(
                "T-126 Performance Contracts",
                report.PassedContracts
                    ? "Subsystem contracts PASSED (caps, SpatialGrid, EnemyBrain throttle, AudioDirector, AnomalyTick)."
                    : "Contracts FAILED — see Console.",
                "OK");
        }

        [MenuItem(MenuEnsureHarness)]
        public static void EnsureHarness()
        {
            PerformanceStressHarness existing = Object.FindFirstObjectByType<PerformanceStressHarness>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.Log("[T-126] PerformanceStressHarness already present.");
                return;
            }

            var go = new GameObject("--- T-126 PerformanceStressHarness ---");
            go.AddComponent<PerformanceStressHarness>();
            Undo.RegisterCreatedObjectUndo(go, "Create T-126 PerformanceStressHarness");
            Selection.activeGameObject = go;
            Debug.Log("[T-126] Created PerformanceStressHarness. Assign enemy/projectile/XP prefabs, Enter Play Mode, ContextMenu Run.");
        }

        [MenuItem(MenuPlayModeHint)]
        public static void ShowPlayModeInstructions()
        {
            EditorUtility.DisplayDialog(
                "T-126 PlayMode / Player Build Stress",
                "1) Run T-126 Ensure PerformanceStressHarness and assign pool prefabs.\n" +
                "2) Set Game View to 1920×1080.\n" +
                "3) Enter Play Mode → ContextMenu 'T-126 Run Performance Stress' (60s default).\n" +
                "4) Development Build: profile GC.Alloc hot-path after prewarm (0 B/frame target).\n" +
                "5) Release Build: record avg FPS ≥60 and 1% low ≥55 on GTX 1050 Ti / Iris Xe.\n" +
                "Editor profiling alone is not final evidence (§43.4).",
                "OK");
        }
    }
}
