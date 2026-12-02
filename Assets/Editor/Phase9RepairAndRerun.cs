using System;
using System.IO;
using System.Text;
using TheLastSasak.Diagnostics;
using TheLastSasak.Editor.Integration;
using TheLastSasak.Editor.QualityGates;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Repair remaining Phase 9 gaps (GreedBell/loot prefabs, harness refs, 45.11) then re-validate.
/// Menu-only — no InitializeOnLoad / flag auto-trigger.
/// </summary>
internal static class Phase9RepairAndRerun
{
    const string ReportPath = "Temp/phase9-repair-report.txt";

    [MenuItem("The Last Sasak/Integration/T-120..T-128 Repair Remaining Phase 9 Gaps")]
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== Phase 9 Repair ===");
        sb.AppendLine(DateTime.Now.ToString("u"));

        try
        {
            EnemyLootPrefabRemakePass.ExecuteRemakePass();
            sb.AppendLine("T-121 Remake: invoked");
        }
        catch (Exception ex)
        {
            sb.AppendLine("T-121 Remake EXCEPTION: " + ex);
            Debug.LogException(ex);
        }

        bool greedOk = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.GreedBellPath) != null;
        bool xpOk = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.XpGemPath) != null;
        bool windOk = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.WindWavePath) != null;
        sb.AppendLine($"Prefabs greed={greedOk} xp={xpOk} wind={windOk}");

        try
        {
            Level1VerticalSliceIntegration.Execute();
            sb.AppendLine("T-123 Integration: invoked");
        }
        catch (Exception ex)
        {
            sb.AppendLine("T-123 Integration EXCEPTION: " + ex);
            Debug.LogException(ex);
        }

        try
        {
            Level1VerticalSliceIntegration.Validate();
            sb.AppendLine("T-123 Validate: invoked");
        }
        catch (Exception ex)
        {
            sb.AppendLine("T-123 Validate EXCEPTION: " + ex);
            Debug.LogException(ex);
        }

        AssignStressHarnessPrefabs(sb);

        QualityGateResult perf = QualityGateRunner.EvaluatePerformanceScaffold();
        sb.AppendLine(perf.ToString());
        if (perf.Passed) Debug.Log(perf.ToString());
        else Debug.LogError(perf.ToString());

        // Avoid modal DisplayDialog paths used by MenuItem wrappers.
        var det = QualityGateRunner.EvaluateAllDeterministic();
        sb.AppendLine(QualityGateRunner.FormatReport(det, includePerformanceScaffold: true));
        var contracts = PerformanceStressHarness.EvaluateSubsystemContracts();
        sb.AppendLine("[T-126] " + contracts.Format(includeFps: false));
        CuratedChunkSequencerMenu.ValidateSequencer();

        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        sb.AppendLine("DONE");
        Directory.CreateDirectory("Temp");
        File.WriteAllText(ReportPath, sb.ToString());
        Debug.Log(sb.ToString());
    }

    static void AssignStressHarnessPrefabs(StringBuilder sb)
    {
        PerformanceStressHarness harness = UnityEngine.Object.FindFirstObjectByType<PerformanceStressHarness>();
        if (harness == null)
        {
            PerformanceStressMenu.EnsureHarness();
            harness = UnityEngine.Object.FindFirstObjectByType<PerformanceStressHarness>();
        }

        if (harness == null)
        {
            sb.AppendLine("WARN: no PerformanceStressHarness");
            return;
        }

        GameObject enemy = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Prefabs/Greybox/Enemy_Melee.prefab");
        GameObject projectile = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.SpiritArrowPath);
        if (projectile == null)
            projectile = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.WindWavePath);
        GameObject xp = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyLootPrefabRemakePass.XpGemPath);

        var so = new SerializedObject(harness);
        AssignIfNull(so, "enemyPrefab", enemy, sb);
        AssignIfNull(so, "projectilePrefab", projectile, sb);
        AssignIfNull(so, "xpGemPrefab", xp, sb);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(harness);
        EditorSceneManager.MarkSceneDirty(harness.gameObject.scene);
        sb.AppendLine($"Harness assigned enemy={enemy != null} proj={projectile != null} xp={xp != null}");
    }

    static void AssignIfNull(SerializedObject so, string prop, GameObject value, StringBuilder sb)
    {
        SerializedProperty p = so.FindProperty(prop);
        if (p == null)
        {
            sb.AppendLine("WARN missing property " + prop);
            return;
        }

        if (p.objectReferenceValue == null && value != null)
            p.objectReferenceValue = value;
    }
}
