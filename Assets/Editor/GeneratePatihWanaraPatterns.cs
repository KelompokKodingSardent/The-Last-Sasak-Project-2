using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using TheLastSasak.Enemy;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for Patih Wanara BossPatternSO + BOS-100 wiring
/// (Re-make §21.1–21.6 / §11.4 / T-20). Creates Ground Slam, Triple Claw, Pillar Sweep;
/// sets Boss HP 1400 and Phase 2 threshold 50%. MenuItem only — do not hand-create via MCP.
/// </summary>
public static class GeneratePatihWanaraPatterns
{
    public const string BossesFolder = SasakEditorPaths.Bosses;
    public const string PatternsFolder = SasakEditorPaths.BossPatterns;

    private const string MenuPath = "The Last Sasak/Data/Generate Patih Wanara Patterns";

    private const string WanaraPath = BossesFolder + "/BOS-100_Patih_Wanara.asset";
    private const string GroundSlamPath = PatternsFolder + "/ATK-VS_Wanara_Ground_Slam.asset";
    private const string TripleClawPath = PatternsFolder + "/ATK-VS_Wanara_Triple_Claw.asset";
    private const string PillarSweepPath = PatternsFolder + "/ATK-VS_Wanara_Pillar_Sweep.asset";

    /// <summary>
    /// Optional T-10 cinematic boss parry combo — looked up safely; missing asset logs a warning.
    /// </summary>
    private const string CinematicBossParryComboPath =
        SasakEditorPaths.CombatCombos + "/ATK-Keris_Cinematic_Boss_Parry.asset";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(BossesFolder);
        SasakEditorPaths.EnsureFolder(PatternsFolder);

        BossPatternSO groundSlam = WriteGroundSlam();
        BossPatternSO tripleClaw = WriteTripleClaw();
        BossPatternSO pillarSweep = WritePillarSweep();

        EnemyDefinitionSO wanara = AlignPatihWanaraBoss(
            groundSlam,
            tripleClaw,
            pillarSweep);

        WarnIfMissingCinematicBossParryCombo();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        float thresholdHp = wanara != null ? wanara.GetPhase2ThresholdHp() : 0f;
        float clawTotal = tripleClaw != null ? tripleClaw.ComputeTotalDurationSeconds() : 0f;

        Debug.Log(
            $"[{nameof(GeneratePatihWanaraPatterns)}] Patterns under {PatternsFolder}. " +
            $"GroundSlam dmg={groundSlam?.Damage:F0} R={groundSlam?.MaxRadius:F1}m " +
            $"thick={groundSlam?.RingThickness:F1}m tele={groundSlam?.TelegraphDuration:F2}s " +
            $"expand={groundSlam?.WaveExpansionSpeed:F1}m/s active={groundSlam?.ActiveDuration:F2}s. " +
            $"TripleClaw steps={tripleClaw?.ComboSteps?.Count ?? 0} total={clawTotal:F2}s " +
            $"cinematic={tripleClaw?.HasCinematicBossParryOpportunity}. " +
            $"PillarSweep dmg={pillarSweep?.Damage:F0} arc={pillarSweep?.SweepArcDegrees:F0}° " +
            $"P2-only hpBelow={pillarSweep?.RequiresHpBelowNormalized:P0} " +
            $"punishNoToken={pillarSweep?.PunishDoesNotConsumeAttackToken}. " +
            $"Wanara HP={wanara?.MaxHealth:F0} Phase2@={thresholdHp:F0} " +
            $"duration={wanara?.RemakeTargetDurationMinSeconds:F0}-{wanara?.RemakeTargetDurationMaxSeconds:F0}s.");
    }

    private static BossPatternSO WriteGroundSlam()
    {
        BossPatternSO pattern = SasakEditorPaths.LoadOrCreate<BossPatternSO>(GroundSlamPath);
        Undo.RecordObject(pattern, "Apply Remake Wanara Ground Slam");
        pattern.EditorConfigureWanaraGroundSlam();
        EditorUtility.SetDirty(pattern);
        return pattern;
    }

    private static BossPatternSO WriteTripleClaw()
    {
        BossPatternSO pattern = SasakEditorPaths.LoadOrCreate<BossPatternSO>(TripleClawPath);
        Undo.RecordObject(pattern, "Apply Remake Wanara Triple Claw");
        pattern.EditorConfigureWanaraTripleClaw();
        EditorUtility.SetDirty(pattern);
        return pattern;
    }

    private static BossPatternSO WritePillarSweep()
    {
        BossPatternSO pattern = SasakEditorPaths.LoadOrCreate<BossPatternSO>(PillarSweepPath);
        Undo.RecordObject(pattern, "Apply Remake Wanara Pillar Sweep");
        pattern.EditorConfigureWanaraPillarSweep();
        EditorUtility.SetDirty(pattern);
        return pattern;
    }

    private static EnemyDefinitionSO AlignPatihWanaraBoss(
        BossPatternSO groundSlam,
        BossPatternSO tripleClaw,
        BossPatternSO pillarSweep)
    {
        // Prefer existing BOS-100 (T-19 may have aligned sheet stats). Create only if absent.
        EnemyDefinitionSO boss = AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(WanaraPath);
        if (boss == null)
        {
            Debug.LogWarning(
                $"[{nameof(GeneratePatihWanaraPatterns)}] Missing {WanaraPath}. " +
                "Creating boss asset; run 'Generate Level 1 Enemy Roster' (T-19) first for full sheet alignment.");
            SasakEditorPaths.EnsureFolder(BossesFolder);
            boss = SasakEditorPaths.LoadOrCreate<EnemyDefinitionSO>(WanaraPath);
        }

        Undo.RecordObject(boss, "Apply Remake Patih Wanara Boss Patterns");

        // Re-assert §20 / §21 sheet HP / XP / Dinar (absolute, not multiplier-derived).
        float midDamage = (CombatTaxonomy.PatihWanaraDamageMin + CombatTaxonomy.PatihWanaraDamageMax) * 0.5f;
        boss.EditorConfigureRemakeLevel1Roster(
            id: string.IsNullOrWhiteSpace(boss.DesignId) ? "bos.vs.patih.wanara" : boss.DesignId,
            displayName: "Patih Wanara",
            english: "Patih Wanara",
            rosterArchetype: EnemyRosterArchetype.Boss,
            enemyTier: EnemyTier.Boss,
            enemyRole: EnemyRole.Boss,
            hp: CombatTaxonomy.PatihWanaraHp,
            damage: midDamage,
            xp: CombatTaxonomy.PatihWanaraXp,
            dinar: CombatTaxonomy.PatihWanaraDinar,
            poise: 0f,
            pattern: "Ground Slam (Unparryable ring) / Triple Claw (Claw3 cinematic) / Pillar Sweep (P2 Unparryable)",
            telegraphText: "Deep-red ring / orange-gold claws / gold resonance on Claw3 / P2 teak arc",
            roleSummary: "Level 1 Boss — §21 patterns + §11.4 Phase 2 @ 50% HP.",
            resistHitstunWhilePoise: false,
            legacyArchetype: EnemyArchetype.Boss,
            patterns: boss.AttackPatterns ?? new List<EnemyAttackPatternSO>());

        var remakePatterns = new List<BossPatternSO>();
        if (groundSlam != null) remakePatterns.Add(groundSlam);
        if (tripleClaw != null) remakePatterns.Add(tripleClaw);
        if (pillarSweep != null) remakePatterns.Add(pillarSweep);

        boss.EditorConfigureRemakeBossPatterns(
            patterns: remakePatterns,
            phase2HpThresholdNormalized: CombatTaxonomy.PatihWanaraPhase2HpThresholdNormalized,
            targetDurationMinSeconds: CombatTaxonomy.PatihWanaraTargetDurationMinSeconds,
            targetDurationMaxSeconds: CombatTaxonomy.PatihWanaraTargetDurationMaxSeconds,
            patternBlurb:
                "Ground Slam (Unparryable expanding ring) · Triple Claw (parryable; Claw3 cinematic) · " +
                "Pillar Sweep (Phase 2 Unparryable 180°)",
            telegraphBlurb:
                "Unparryable deep-red ring · Parryable orange-gold claws · Claw3 bright-gold resonance ring · " +
                "P2 Unparryable teak arc",
            phase1Description:
                "Phase 1 — Ground Slam + Triple Claw (both phases). Target duration 90–150s (§21.1).",
            phase2Description:
                "Phase 2 @ 50% Max HP (§11.4 gate) — Pillar Sweep Unparryable unlocked; damage disabled during transition.");

        // Wire legacy BossStages so BossPhaseController can unlock Pillar Sweep at 50% (bridge until T-77).
        if (boss.BossStages == null)
            boss.BossStages = new List<BossStageConfig>();
        boss.BossStages.Clear();
        boss.BossStages.Add(new BossStageConfig
        {
            stageName = "Phase 2 — Pillar Sweep Unlocked",
            hpThresholdNormalized = CombatTaxonomy.PatihWanaraPhase2HpThresholdNormalized,
            staggerBreaksRequired = 0,
            moveSpeedMultiplier = 1.05f,
            cooldownMultiplier = 0.90f,
            decisionDelayMultiplier = 0.85f,
            damageMultiplier = 1.0f,
            stageTransitionPattern = null,
            unlockedPatterns = new List<EnemyAttackPatternSO>()
        });

        // Preserve / set boss title via ApplyDesignData (title is a private serialized field).
        string resolvedTitle = string.IsNullOrWhiteSpace(boss.Title) ? "Patih Wanara" : boss.Title;
        boss.ApplyDesignData(
            id: boss.DesignId,
            displayName: boss.DisplayName,
            english: boss.EnglishName,
            level: 1,
            area: boss.AreaName,
            enemyTier: EnemyTier.Boss,
            enemyRole: EnemyRole.Boss,
            hpMult: 1f,
            dmgMult: 1f,
            pattern: boss.AttackPattern,
            telegraphText: boss.Telegraph,
            weak: boss.Weakness,
            resist: boss.Resistance,
            immune: boss.Immunities,
            dropTable: boss.DropTableId,
            lore: boss.LoreId,
            note: boss.DesignNote,
            bossTitle: resolvedTitle,
            phases: 2,
            phase1: boss.Phase1Desc,
            phase2: boss.Phase2Desc,
            phase3: boss.Phase3Desc,
            enrage: boss.EnrageTimer,
            targetSeconds: boss.TargetCombatSeconds,
            reward: boss.MainReward,
            designMoveSpeed: 0f,
            expReward: CombatTaxonomy.PatihWanaraXp,
            currencyReward: CombatTaxonomy.PatihWanaraDinar,
            levelBaseEnemyHp: 0f,
            levelBaseEnemyDamage: 0f);

        // Re-assert absolute §20 / §21 sheet stats (ApplyDesignData only fills template defaults).
        boss.MaxHealth = CombatTaxonomy.PatihWanaraHp;
        boss.AttackDamage = midDamage;
        boss.ExpReward = CombatTaxonomy.PatihWanaraXp;
        boss.DinarReward = CombatTaxonomy.PatihWanaraDinar;

        EditorUtility.SetDirty(boss);
        return boss;
    }

    private static void WarnIfMissingCinematicBossParryCombo()
    {
        AttackComboSO cinematic = AssetDatabase.LoadAssetAtPath<AttackComboSO>(CinematicBossParryComboPath);
        if (cinematic == null)
        {
            Debug.LogWarning(
                $"[{nameof(GeneratePatihWanaraPatterns)}] Optional T-10 combo missing at " +
                $"{CinematicBossParryComboPath}. Run 'Generate Attack Combo Database' to author " +
                "ATK-Keris_Cinematic_Boss_Parry for Claw 3 counter wiring (T-57). Pattern data itself is complete.");
        }
    }
}
