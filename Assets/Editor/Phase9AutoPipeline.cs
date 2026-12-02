using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Phase 9 runner (T-120..T-128). Menu-only — no InitializeOnLoad / flag auto-trigger
/// (auto Refresh on reload previously contributed to compile loops).
/// </summary>
internal static class Phase9AutoPipeline
{
    const string ReportPath = "Temp/phase9-pipeline-report.txt";

    static readonly string[] IntegrationMenus =
    {
        "The Last Sasak/Integration/T-124 Generate All Remake Databases",
        "The Last Sasak/Integration/T-124 Validate Remake Databases",
        "The Last Sasak/Integration/T-120 Player Prefab Remake Pass",
        "The Last Sasak/Integration/T-120 Validate Player Prefabs",
        "The Last Sasak/Integration/T-121 Enemy Loot Prefab Remake Pass",
        "The Last Sasak/Integration/T-121 Validate Enemy Loot Prefabs",
        "The Last Sasak/Integration/T-122 EndlessArena P0 Integration",
        "The Last Sasak/Integration/T-122 Validate EndlessArena P0",
        "The Last Sasak/Integration/T-123 Level1 Vertical Slice Integration",
        "The Last Sasak/Integration/T-123 Validate Level1 Vertical Slice",
        "The Last Sasak/Integration/T-124 Validate Project (Unifier)"
    };

    static readonly string[] QualityMenus =
    {
        "The Last Sasak/Quality Gates/T-125 Ensure Scene QualityGateRunner",
        "The Last Sasak/Quality Gates/T-125 Run Deterministic Gates (45.1-45.10)",
        "The Last Sasak/Quality Gates/T-125 Run Pool Safety Logic (45.7)",
        "The Last Sasak/Quality Gates/T-125 Performance Stress Scaffold (45.11)",
        "The Last Sasak/Quality Gates/T-126 Run Performance Contracts (EditMode)",
        "The Last Sasak/Quality Gates/T-126 Ensure PerformanceStressHarness",
        "The Last Sasak/Quality Gates/T-127 P2 Polish Backlog Status",
        "The Last Sasak/Quality Gates/T-128 Validate Curated Chunk Sequencer"
    };

    [MenuItem("The Last Sasak/Integration/T-120..T-128 Run Full Phase 9 Pipeline")]
    public static void RunFromMenu()
    {
        RunPipeline();
    }

    public static void RunPipeline()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== Phase 9 Auto Pipeline ===");
        sb.AppendLine(DateTime.Now.ToString("u"));
        sb.AppendLine("Compiling=" + EditorApplication.isCompiling);

        int pass = 0, fail = 0, missing = 0;

        void RunMenus(string title, string[] menus)
        {
            sb.AppendLine();
            sb.AppendLine("--- " + title + " ---");
            foreach (string menu in menus)
            {
                bool ok;
                string status;
                try
                {
                    ok = EditorApplication.ExecuteMenuItem(menu);
                    status = ok ? "EXECUTED" : "MISSING_OR_FALSE";
                    if (!ok) missing++;
                    else pass++;
                }
                catch (Exception ex)
                {
                    ok = false;
                    status = "EXCEPTION: " + ex.Message;
                    fail++;
                }

                string line = (ok ? "PASS" : "FAIL") + " | " + status + " | " + menu;
                sb.AppendLine(line);
                if (ok) Debug.Log("[Phase9] " + line);
                else Debug.LogError("[Phase9] " + line);

                // Let Editor process logs / asset DB between heavy steps.
                AssetDatabase.SaveAssets();
            }
        }

        RunMenus("Integration T-120..T-124", IntegrationMenus);
        RunMenus("Quality Gates T-125..T-128", QualityMenus);

        try
        {
            EditorSceneManager.SaveOpenScenes();
        }
        catch (Exception ex)
        {
            sb.AppendLine("WARN SaveOpenScenes: " + ex.Message);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        sb.AppendLine();
        sb.AppendLine($"Summary executed={pass} missing={missing} exceptions={fail}");
        sb.AppendLine("DONE");

        Directory.CreateDirectory("Temp");
        File.WriteAllText(ReportPath, sb.ToString());
        Debug.Log(sb.ToString());
        Debug.Log("[Phase9AutoPipeline] Report written to " + ReportPath);
    }
}
