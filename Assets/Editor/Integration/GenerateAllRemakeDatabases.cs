using System;
using System.Text;
using TheLastSasak.EditorTools;
using UnityEditor;
using UnityEngine;

namespace TheLastSasak.Editor.Integration
{
    /// <summary>
    /// T-124 — Idempotent master runner for every Phase 1+ SO / presentation generator (§46.4).
    /// Prefer this over hand-creating ScriptableObject databases via MCP.
    /// </summary>
    public static class GenerateAllRemakeDatabases
    {
        const string MenuGenerateAll = "The Last Sasak/Integration/T-124 Generate All Remake Databases";
        const string MenuValidateDatabases = "The Last Sasak/Integration/T-124 Validate Remake Databases";

        /// <summary>Ordered for cross-asset dependencies (combos → weapons → enemies → progression → world).</summary>
        static readonly Action[] Generators =
        {
            GenerateAttackComboDatabase.Generate,
            GeneratePlayerMovementConfig.Generate,
            GeneratePlayerBaseStats.Generate,
            GenerateVerticalSliceWeapons.Generate,
            GenerateArmorAffixDatabase.Generate,
            GenerateVerticalSliceArtifacts.Generate,
            GenerateAnomalyDatabase.Generate,
            GenerateJampiStampEvolutionDatabase.Generate,
            GenerateLevel1EnemyRoster.Generate,
            GeneratePatihWanaraPatterns.Generate,
            GenerateChunkMetadataLibrary.Generate,
            GenerateProgressionEconomyConfigs.Generate,
            GeneratePoolCatalogCaps.Generate,
            GeneratePresentationConfigs.Generate,
            GenerateLootEconomyTables.Generate,
            GenerateLevel01Config.Generate,
            GenerateNarrativeDialogueDatabase.Generate,
            GenerateCombatAudioMixer.Generate,
            GeneratePlayerAnimatorController.Generate,
            GeneratePlayerInputActions.Generate,
        };

        static readonly (string Label, string Path, bool Folder)[] RequiredAssets =
        {
            ("Attack combos folder", SasakEditorPaths.CombatCombos, true),
            ("Keris weapon", "Assets/_Project/Data/Weapons/WPN-001_Keris.asset", false),
            ("Player movement config", "Assets/_Project/Data/player/Player Movement Config.asset", false),
            ("Player base stats", "Assets/_Project/Data/player/PlayerBaseStats_Default.asset", false),
            ("Level 1 Komodo", "Assets/_Project/Data/Enemies/Level1/ENM-VS_Acid_Komodo_Hatchling.asset", false),
            ("Wanara boss", "Assets/_Project/Data/Bosses/BOS-100_Patih_Wanara.asset", false),
            ("Level 01 config", "Assets/_Project/Data/Levels/LVL-01_Hutan_Kesultanan.asset", false),
            ("Pool catalog", "Assets/_Project/Data/Systems/PoolCatalog_VS_Baseline.asset", false),
            ("XP progression", SasakEditorPaths.ProgressionConfigs + "/CFG-VS_XpProgression.asset", false),
            ("Dinar economy", SasakEditorPaths.ProgressionConfigs + "/CFG-VS_DinarEconomy.asset", false),
            ("Greed Bell config", SasakEditorPaths.ProgressionConfigs + "/CFG-VS_GreedBell.asset", false),
            ("Level-Up draft config", SasakEditorPaths.ProgressionConfigs + "/CFG-VS_LevelUpDraft.asset", false),
        };

        [MenuItem(MenuGenerateAll)]
        public static void GenerateAll()
        {
            var report = new StringBuilder();
            report.AppendLine("[T-124] Generate All Remake Databases");
            int ok = 0;
            int fail = 0;

            for (int i = 0; i < Generators.Length; i++)
            {
                Action gen = Generators[i];
                string name = gen.Method.DeclaringType != null ? gen.Method.DeclaringType.Name : gen.Method.Name;
                try
                {
                    gen.Invoke();
                    ok++;
                    report.AppendLine($"  OK {name}");
                }
                catch (Exception ex)
                {
                    fail++;
                    report.AppendLine($"  FAIL {name}: {ex.GetBaseException().Message}");
                    Debug.LogException(ex);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            report.AppendLine($"Done. ok={ok} fail={fail}");
            if (fail > 0)
                Debug.LogError(report.ToString());
            else
                Debug.Log(report.ToString());
        }

        [MenuItem(MenuValidateDatabases)]
        public static void ValidateDatabases()
        {
            var report = new StringBuilder();
            report.AppendLine("[T-124] Remake Database Validation");
            bool pass = true;

            for (int i = 0; i < RequiredAssets.Length; i++)
            {
                (string label, string path, bool folder) = RequiredAssets[i];
                if (folder)
                {
                    if (!AssetDatabase.IsValidFolder(path))
                    {
                        report.AppendLine($"  ERROR missing folder {label}: {path}");
                        pass = false;
                    }
                    else
                    {
                        report.AppendLine($"  OK folder {label}");
                    }

                    continue;
                }

                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) == null)
                {
                    report.AppendLine($"  ERROR missing {label}: {path}");
                    pass = false;
                }
                else
                {
                    report.AppendLine($"  OK {label}");
                }
            }

            // Count critical types
            int combos = AssetDatabase.FindAssets("t:AttackComboSO", new[] { "Assets/_Project/Data" }).Length;
            int jampi = AssetDatabase.FindAssets("t:JampiDefinitionSO", new[] { "Assets/_Project/Data" }).Length;
            int stamps = AssetDatabase.FindAssets("t:StampDefinitionSO", new[] { "Assets/_Project/Data" }).Length;
            int chunks = AssetDatabase.FindAssets("t:ChunkMetadataSO", new[] { "Assets/_Project/Data" }).Length;
            int anomalies = AssetDatabase.FindAssets("t:AnomalyDefinitionSO", new[] { "Assets/_Project/Data" }).Length;
            report.AppendLine($"  counts: AttackComboSO={combos} Jampi={jampi} Stamps={stamps} Chunks={chunks} Anomalies={anomalies}");

            if (combos == 0 || jampi == 0 || chunks == 0)
            {
                report.AppendLine("  ERROR expected generated SO counts > 0 — run Generate All");
                pass = false;
            }

            // Pool catalog prefab refs (soft after T-121)
            var catalog = AssetDatabase.LoadAssetAtPath<PoolCatalogSO>(
                "Assets/_Project/Data/Systems/PoolCatalog_VS_Baseline.asset");
            if (catalog != null)
            {
                int entryCount = catalog.Entries != null ? catalog.Entries.Count : 0;
                report.AppendLine($"  PoolCatalog entries={entryCount} EnemyCap={catalog.EnemyActiveCap} XpGemCap={catalog.XpGemActiveCap}");
            }

            if (pass)
                Debug.Log(report + "PASS");
            else
                Debug.LogError(report + "FAIL");
        }
    }
}
