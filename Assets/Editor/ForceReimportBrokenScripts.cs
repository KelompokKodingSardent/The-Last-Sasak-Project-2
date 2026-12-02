using UnityEditor;
using UnityEngine;

/// <summary>
/// Manual one-shot: reimport scripts that had invalid 33-char .meta GUIDs so they enter the compile set.
/// Must NOT auto-run on domain reload — ForceUpdate + Refresh caused an infinite compile loop
/// (see Editor.log: Assetdatabase observed changes in script compilation related files).
/// </summary>
internal static class ForceReimportBrokenScripts
{
    [MenuItem("The Last Sasak/Integration/Force Reimport Compile-Fix Scripts")]
    static void MenuReimport()
    {
        string[] paths =
        {
            "Assets/_Project/ScriptableObjects/Narrative/BossDialogueSO.cs",
            "Assets/_Project/ScriptableObjects/Narrative/MemoryFragmentSO.cs",
            "Assets/_Project/Scripts/UI/Options/AccessibilitySettings.cs",
            "Assets/_Project/Scripts/UI/Pause/PauseMenuUI.cs",
            "Assets/_Project/Scripts/Diagnostics/QualityGateRunner.cs",
            "Assets/_Project/Scripts/Diagnostics/PerformanceStressHarness.cs",
            "Assets/_Project/Tests/PlayMode/QualityGatePlayModeHarness.cs",
            "Assets/_Project/ScriptableObjects/Player/Stats/PlayerStatController.cs",
            "Assets/_Project/ScriptableObjects/Items/Artifact/ArtifactController.cs"
        };

        foreach (string path in paths)
        {
            if (System.IO.File.Exists(path))
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        AssetDatabase.Refresh();
        Debug.Log("[ForceReimportBrokenScripts] Reimported Narrative/Options/Pause + compile-fix scripts.");
    }
}
