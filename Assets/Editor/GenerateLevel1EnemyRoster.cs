using System.Collections.Generic;
using TheLastSasak.Data;
using TheLastSasak.EditorTools;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Idempotent generator for Vertical Slice Level 1 enemy roster
/// (Re-make §20.0–20.4 / §17.1 / T-19). Creates/aligns:
/// Acid Komodo Hatchling, Saw-Backed Babirusa, Concrete Orangutan, Rust Bear Elite,
/// and aligns Patih Wanara sheet stats (patterns → T-20). Marks non-L1 enemies deferred.
/// MenuItem only — do not hand-create SO databases via MCP.
/// </summary>
public static class GenerateLevel1EnemyRoster
{
    public const string EnemiesFolder = SasakEditorPaths.Enemies;
    public const string Level1Folder = EnemiesFolder + "/Level1";
    public const string PatternsFolder = Level1Folder + "/Patterns";
    public const string BossesFolder = SasakEditorPaths.Bosses;

    private const string MenuPath = "The Last Sasak/Data/Generate Level 1 Enemy Roster";

    private const string KomodoPath = Level1Folder + "/ENM-VS_Acid_Komodo_Hatchling.asset";
    private const string BabirusaPath = Level1Folder + "/ENM-VS_Saw_Backed_Babirusa.asset";
    private const string OrangutanPath = Level1Folder + "/ENM-VS_Concrete_Orangutan.asset";
    private const string RustBearPath = Level1Folder + "/ENM-VS_Rust_Bear.asset";
    private const string WanaraPath = BossesFolder + "/BOS-100_Patih_Wanara.asset";

    private const string KomodoBitePath = PatternsFolder + "/ATK-VS_Komodo_Bite.asset";
    private const string BabirusaChargePath = PatternsFolder + "/ATK-VS_Babirusa_Charge.asset";
    private const string OrangutanThrowPath = PatternsFolder + "/ATK-VS_Orangutan_Concrete_Throw.asset";
    private const string RustBearClawPath = PatternsFolder + "/ATK-VS_RustBear_Claw_Cone.asset";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(EnemiesFolder);
        SasakEditorPaths.EnsureFolder(Level1Folder);
        SasakEditorPaths.EnsureFolder(PatternsFolder);
        SasakEditorPaths.EnsureFolder(BossesFolder);

        EnemyAttackPatternSO komodoBite = WriteKomodoBite();
        EnemyAttackPatternSO babirusaCharge = WriteBabirusaCharge();
        EnemyAttackPatternSO orangutanThrow = WriteOrangutanThrow();
        EnemyAttackPatternSO rustBearClaw = WriteRustBearClaw();

        EnemyDefinitionSO komodo = WriteKomodo(komodoBite);
        EnemyDefinitionSO babirusa = WriteBabirusa(babirusaCharge);
        EnemyDefinitionSO orangutan = WriteOrangutan(orangutanThrow);
        EnemyDefinitionSO rustBear = WriteRustBear(rustBearClaw);
        EnemyDefinitionSO wanara = AlignPatihWanaraSheetStats();

        MarkNonLevel1EnemiesDeferred();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GenerateLevel1EnemyRoster)}] L1 roster under {Level1Folder}. " +
            $"Komodo HP={komodo?.MaxHealth:F0} Dmg={komodo?.AttackDamage:F0} XP={komodo?.ExpReward} Dinar={komodo?.DinarReward} " +
            $"(tele={CombatTaxonomy.AcidKomodoBiteTelegraphSeconds:F2}s). " +
            $"Babirusa HP={babirusa?.MaxHealth:F0} Dmg={babirusa?.AttackDamage:F0} " +
            $"(pillar stun={CombatTaxonomy.SawBackedBabirusaPillarStunSeconds:F1}s). " +
            $"Orangutan HP={orangutan?.MaxHealth:F0} reflectable={orangutanThrow?.ProjectileReflectableByParry}. " +
            $"RustBear HP={rustBear?.MaxHealth:F0} Poise={rustBear?.MaxPoise:F0} " +
            $"resistHitstun={rustBear?.ResistsOrdinaryHitstunWhilePoiseAboveZero}. " +
            $"Wanara HP={wanara?.MaxHealth:F0} XP={wanara?.ExpReward} (patterns → T-20).");
    }

    private static EnemyAttackPatternSO WriteKomodoBite()
    {
        EnemyAttackPatternSO pattern = SasakEditorPaths.LoadOrCreate<EnemyAttackPatternSO>(KomodoBitePath);
        Undo.RecordObject(pattern, "Apply Remake Komodo Bite");
        pattern.EditorConfigureRemakeLevel1Pattern(
            name: "Acid Komodo — Bite",
            authoredBaseDamage: CombatTaxonomy.AcidKomodoHatchlingDamage,
            telegraphDurationSeconds: CombatTaxonomy.AcidKomodoBiteTelegraphSeconds,
            delivery: AttackDeliveryType.Melee,
            legacyShape: TelegraphShape.Cone,
            shapeType: TelegraphShapeType.Cone,
            threat: AttackThreatClass.StandardParryableMelee,
            telegraphClass: TelegraphClass.Parryable,
            rangeMeters: 1.6f,
            angleDegrees: 70f,
            widthMeters: 1.0f,
            knockback: 1.2f,
            pillarStunSeconds: 0f,
            reflectableProjectile: false,
            minRange: 0.4f,
            maxRange: 1.8f,
            patternCooldown: 1.1f);
        EditorUtility.SetDirty(pattern);
        return pattern;
    }

    private static EnemyAttackPatternSO WriteBabirusaCharge()
    {
        EnemyAttackPatternSO pattern = SasakEditorPaths.LoadOrCreate<EnemyAttackPatternSO>(BabirusaChargePath);
        Undo.RecordObject(pattern, "Apply Remake Babirusa Charge");
        pattern.EditorConfigureRemakeLevel1Pattern(
            name: "Saw-Backed Babirusa — Charge",
            authoredBaseDamage: CombatTaxonomy.SawBackedBabirusaDamage,
            telegraphDurationSeconds: CombatTaxonomy.SawBackedBabirusaChargeTelegraphSeconds,
            delivery: AttackDeliveryType.Melee,
            legacyShape: TelegraphShape.Line,
            shapeType: TelegraphShapeType.Line,
            threat: AttackThreatClass.StandardParryableMelee,
            telegraphClass: TelegraphClass.Unparryable,
            rangeMeters: 6.0f,
            angleDegrees: 20f,
            widthMeters: 1.4f,
            knockback: 2.0f,
            pillarStunSeconds: CombatTaxonomy.SawBackedBabirusaPillarStunSeconds,
            reflectableProjectile: false,
            minRange: 2.0f,
            maxRange: 8.0f,
            patternCooldown: 2.4f);
        EditorUtility.SetDirty(pattern);
        return pattern;
    }

    private static EnemyAttackPatternSO WriteOrangutanThrow()
    {
        EnemyAttackPatternSO pattern = SasakEditorPaths.LoadOrCreate<EnemyAttackPatternSO>(OrangutanThrowPath);
        Undo.RecordObject(pattern, "Apply Remake Orangutan Throw");
        pattern.EditorConfigureRemakeLevel1Pattern(
            name: "Concrete Orangutan — Concrete Throw",
            authoredBaseDamage: CombatTaxonomy.ConcreteOrangutanDamage,
            telegraphDurationSeconds: CombatTaxonomy.ConcreteOrangutanThrowTelegraphSeconds,
            delivery: AttackDeliveryType.Projectile,
            legacyShape: TelegraphShape.Circle,
            shapeType: TelegraphShapeType.Circle,
            threat: AttackThreatClass.ReflectableProjectile,
            telegraphClass: TelegraphClass.Parryable,
            rangeMeters: 9.0f,
            angleDegrees: 30f,
            widthMeters: 0.8f,
            knockback: 0.6f,
            pillarStunSeconds: 0f,
            reflectableProjectile: true,
            minRange: 3.5f,
            maxRange: 10.0f,
            patternCooldown: 1.6f);
        EditorUtility.SetDirty(pattern);
        return pattern;
    }

    private static EnemyAttackPatternSO WriteRustBearClaw()
    {
        EnemyAttackPatternSO pattern = SasakEditorPaths.LoadOrCreate<EnemyAttackPatternSO>(RustBearClawPath);
        Undo.RecordObject(pattern, "Apply Remake Rust Bear Claw");
        pattern.EditorConfigureRemakeLevel1Pattern(
            name: "Rust Bear — Short Claw Cone",
            authoredBaseDamage: CombatTaxonomy.RustBearDamage,
            telegraphDurationSeconds: CombatTaxonomy.RustBearClawTelegraphSeconds,
            delivery: AttackDeliveryType.Melee,
            legacyShape: TelegraphShape.Cone,
            shapeType: TelegraphShapeType.Cone,
            threat: AttackThreatClass.StandardParryableMelee,
            telegraphClass: TelegraphClass.Parryable,
            rangeMeters: 2.4f,
            angleDegrees: 80f,
            widthMeters: 1.6f,
            knockback: 1.5f,
            pillarStunSeconds: 0f,
            reflectableProjectile: false,
            minRange: 0.6f,
            maxRange: 2.8f,
            patternCooldown: 1.5f);
        EditorUtility.SetDirty(pattern);
        return pattern;
    }

    private static EnemyDefinitionSO WriteKomodo(EnemyAttackPatternSO bite)
    {
        EnemyDefinitionSO enemy = SasakEditorPaths.LoadOrCreate<EnemyDefinitionSO>(KomodoPath);
        Undo.RecordObject(enemy, "Apply Remake Acid Komodo Hatchling");
        enemy.EditorConfigureRemakeLevel1Roster(
            id: "enm.vs.acid.komodo.hatchling",
            displayName: "Acid Komodo Hatchling",
            english: "Acid Komodo Hatchling",
            rosterArchetype: EnemyRosterArchetype.Chaser,
            enemyTier: EnemyTier.Normal,
            enemyRole: EnemyRole.Assassin,
            hp: CombatTaxonomy.AcidKomodoHatchlingHp,
            damage: CombatTaxonomy.AcidKomodoHatchlingDamage,
            xp: CombatTaxonomy.AcidKomodoHatchlingXp,
            dinar: CombatTaxonomy.AcidKomodoHatchlingDinar,
            poise: 0f,
            pattern: "Bite — fast close-range pressure",
            telegraphText: $"Orange telegraph {CombatTaxonomy.AcidKomodoBiteTelegraphSeconds:F2}s",
            roleSummary: "Fast close-range pressure.",
            resistHitstunWhilePoise: false,
            legacyArchetype: EnemyDefinitionSO.ToLegacyArchetype(EnemyRosterArchetype.Chaser),
            patterns: new List<EnemyAttackPatternSO> { bite });
        enemy.MoveSpeed = 4.6f;
        enemy.AttackRange = 1.7f;
        enemy.IdealCombatDistance = 1.6f;
        enemy.PreferredZone = PreferredCombatZone.Front;
        enemy.CanSideDash = true;
        EditorUtility.SetDirty(enemy);
        return enemy;
    }

    private static EnemyDefinitionSO WriteBabirusa(EnemyAttackPatternSO charge)
    {
        EnemyDefinitionSO enemy = SasakEditorPaths.LoadOrCreate<EnemyDefinitionSO>(BabirusaPath);
        Undo.RecordObject(enemy, "Apply Remake Saw-Backed Babirusa");
        enemy.EditorConfigureRemakeLevel1Roster(
            id: "enm.vs.saw.backed.babirusa",
            displayName: "Saw-Backed Babirusa",
            english: "Saw-Backed Babirusa",
            rosterArchetype: EnemyRosterArchetype.Charger,
            enemyTier: EnemyTier.Normal,
            enemyRole: EnemyRole.Melee,
            hp: CombatTaxonomy.SawBackedBabirusaHp,
            damage: CombatTaxonomy.SawBackedBabirusaDamage,
            xp: CombatTaxonomy.SawBackedBabirusaXp,
            dinar: CombatTaxonomy.SawBackedBabirusaDinar,
            poise: 0f,
            pattern: "Straight-line charge; pillar collision stuns 2.0s",
            telegraphText: $"Red directional line {CombatTaxonomy.SawBackedBabirusaChargeTelegraphSeconds:F2}s",
            roleSummary: "Straight-line charging threat.",
            resistHitstunWhilePoise: false,
            legacyArchetype: EnemyDefinitionSO.ToLegacyArchetype(EnemyRosterArchetype.Charger),
            patterns: new List<EnemyAttackPatternSO> { charge });
        enemy.MoveSpeed = 5.2f;
        enemy.AttackRange = 6.5f;
        enemy.IdealCombatDistance = 5.0f;
        enemy.PreferredZone = PreferredCombatZone.Front;
        EditorUtility.SetDirty(enemy);
        return enemy;
    }

    private static EnemyDefinitionSO WriteOrangutan(EnemyAttackPatternSO throwPattern)
    {
        EnemyDefinitionSO enemy = SasakEditorPaths.LoadOrCreate<EnemyDefinitionSO>(OrangutanPath);
        Undo.RecordObject(enemy, "Apply Remake Concrete Orangutan");
        enemy.EditorConfigureRemakeLevel1Roster(
            id: "enm.vs.concrete.orangutan",
            displayName: "Concrete Orangutan",
            english: "Concrete Orangutan",
            rosterArchetype: EnemyRosterArchetype.Ranged,
            enemyTier: EnemyTier.Normal,
            enemyRole: EnemyRole.Ranged,
            hp: CombatTaxonomy.ConcreteOrangutanHp,
            damage: CombatTaxonomy.ConcreteOrangutanDamage,
            xp: CombatTaxonomy.ConcreteOrangutanXp,
            dinar: CombatTaxonomy.ConcreteOrangutanDinar,
            poise: 0f,
            pattern: "Throws a concrete projectile (Parry-reflectable)",
            telegraphText: $"Telegraph {CombatTaxonomy.ConcreteOrangutanThrowTelegraphSeconds:F2}s",
            roleSummary: "Ranged pressure.",
            resistHitstunWhilePoise: false,
            legacyArchetype: EnemyDefinitionSO.ToLegacyArchetype(EnemyRosterArchetype.Ranged),
            patterns: new List<EnemyAttackPatternSO> { throwPattern });
        enemy.MoveSpeed = 3.2f;
        enemy.AttackRange = 9.0f;
        enemy.IdealCombatDistance = 7.5f;
        enemy.MinSafeDistance = 3.8f;
        enemy.RequireLineOfSight = true;
        enemy.PreferredZone = PreferredCombatZone.Ranged;
        EditorUtility.SetDirty(enemy);
        return enemy;
    }

    private static EnemyDefinitionSO WriteRustBear(EnemyAttackPatternSO claw)
    {
        EnemyDefinitionSO enemy = SasakEditorPaths.LoadOrCreate<EnemyDefinitionSO>(RustBearPath);
        Undo.RecordObject(enemy, "Apply Remake Rust Bear");
        enemy.EditorConfigureRemakeLevel1Roster(
            id: "enm.vs.rust.bear",
            displayName: "Rust Bear",
            english: "Rust Bear",
            rosterArchetype: EnemyRosterArchetype.EliteTank,
            enemyTier: EnemyTier.Elite,
            enemyRole: EnemyRole.Tank,
            hp: CombatTaxonomy.RustBearHp,
            damage: CombatTaxonomy.RustBearDamage,
            xp: CombatTaxonomy.RustBearXp,
            dinar: CombatTaxonomy.RustBearDinar,
            poise: CombatTaxonomy.RustBearPoise,
            pattern: "Short red claw cone; resists ordinary hitstun while Poise > 0",
            telegraphText: $"Short red claw cone {CombatTaxonomy.RustBearClawTelegraphSeconds:F2}s",
            roleSummary: "Elite Tank.",
            resistHitstunWhilePoise: true,
            legacyArchetype: EnemyDefinitionSO.ToLegacyArchetype(EnemyRosterArchetype.EliteTank),
            patterns: new List<EnemyAttackPatternSO> { claw });
        enemy.MoveSpeed = 2.6f;
        enemy.AttackRange = 2.5f;
        enemy.IdealCombatDistance = 2.2f;
        enemy.BaseStaggerResistance = 0.35f;
        enemy.HasFrontalGuard = true;
        enemy.PreferredZone = PreferredCombatZone.Front;
        EditorUtility.SetDirty(enemy);
        return enemy;
    }

    /// <summary>
    /// Aligns §20 table sheet stats on Patih Wanara. Attack patterns remain T-20 ownership.
    /// </summary>
    private static EnemyDefinitionSO AlignPatihWanaraSheetStats()
    {
        EnemyDefinitionSO boss = SasakEditorPaths.LoadOrCreate<EnemyDefinitionSO>(WanaraPath);
        Undo.RecordObject(boss, "Align Remake Patih Wanara Sheet Stats");

        float midDamage = (CombatTaxonomy.PatihWanaraDamageMin + CombatTaxonomy.PatihWanaraDamageMax) * 0.5f;
        boss.EditorConfigureRemakeLevel1Roster(
            id: "bos.vs.patih.wanara",
            displayName: "Patih Wanara",
            english: "Patih Wanara",
            rosterArchetype: EnemyRosterArchetype.Boss,
            enemyTier: EnemyTier.Boss,
            enemyRole: EnemyRole.Boss,
            hp: CombatTaxonomy.PatihWanaraHp,
            damage: midDamage,
            xp: CombatTaxonomy.PatihWanaraXp,
            dinar: CombatTaxonomy.PatihWanaraDinar,
            poise: 0f, // Poise/patterns authored in T-20
            pattern: "Boss patterns authored in T-20 (Ground Slam / Triple Claw / Pillar Sweep)",
            telegraphText: "See BossPatternSO (T-20)",
            roleSummary: "Level 1 Boss — sheet HP/XP/Dinar aligned; patterns T-20.",
            resistHitstunWhilePoise: false,
            legacyArchetype: EnemyArchetype.Boss,
            patterns: boss.AttackPatterns ?? new List<EnemyAttackPatternSO>());

        // Boss design-sheet extras (title / phases) without disturbing absolute remake HP/Dmg.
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
            bossTitle: "Patih Wanara",
            phases: 2,
            phase1: "Phase 1 — Ground Slam / Triple Claw (T-20)",
            phase2: "Phase 2 @ 50% HP — Pillar Sweep Unparryable (T-20)",
            phase3: string.Empty,
            enrage: 0f,
            targetSeconds: 180f,
            reward: "Zone clear / Benang Takdir progress",
            designMoveSpeed: 0f,
            expReward: CombatTaxonomy.PatihWanaraXp,
            currencyReward: CombatTaxonomy.PatihWanaraDinar,
            levelBaseEnemyHp: 0f,
            levelBaseEnemyDamage: 0f);

        // Re-assert absolute §20 sheet stats (ApplyDesignData only fills template defaults).
        boss.MaxHealth = CombatTaxonomy.PatihWanaraHp;
        boss.AttackDamage = midDamage;
        boss.ExpReward = CombatTaxonomy.PatihWanaraXp;
        boss.DinarReward = CombatTaxonomy.PatihWanaraDinar;

        EditorUtility.SetDirty(boss);
        return boss;
    }

    private static void MarkNonLevel1EnemiesDeferred()
    {
        string[] guids = AssetDatabase.FindAssets("t:EnemyDefinitionSO", new[] { EnemiesFolder });
        int marked = 0;

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(path))
                continue;
            if (path.StartsWith(Level1Folder))
                continue;

            EnemyDefinitionSO enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(path);
            if (enemy == null)
                continue;
            if (enemy.IsVerticalSliceLevel1Roster)
                continue;

            Undo.RecordObject(enemy, "Mark Legacy Enemy Deferred Beyond VS L1");
            enemy.EditorMarkDeferredBeyondVerticalSlice(true);
            EditorUtility.SetDirty(enemy);
            marked++;
        }

        if (marked > 0)
        {
            Debug.Log(
                $"[{nameof(GenerateLevel1EnemyRoster)}] Marked {marked} non-L1 enemy asset(s) " +
                "as deferredBeyondVerticalSlice (retired from VS spawn tables).");
        }
    }
}
