using System;
using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Enemy;
using UnityEngine;

public enum EnemyArchetype
{
    // Legacy archetypes (dipakai EnemySpawnPoint & RoomEncounterController)
    Melee,
    Ranged,
    Elite,

    // Phase 1-4 archetypes
    Vanguard,
    Skirmisher,
    Ranger,
    Bulwark,
    Controller,
    Boss
}

public enum PreferredCombatZone
{
    Front,
    Flank,
    Rear,
    Ranged
}

[Serializable]
public class BossStageConfig
{
    public string stageName = "Stage 2 — Enraged";
    [Tooltip("Masuk ke stage ini jika rasio HP <= nilai ini (0.6 = 60% HP)")]
    [Range(0.05f, 0.95f)] public float hpThresholdNormalized = 0.6f;
    [Tooltip("Atau masuk ke stage ini setelah terkena Stagger Break sebanyak N kali (0 = abaikan)")]
    public int staggerBreaksRequired = 0;

    [Header("Perubahan Tempo Stage")]
    [Min(0.6f)] public float moveSpeedMultiplier = 1.2f;
    [Min(0.4f)] public float cooldownMultiplier = 0.75f;
    [Min(0.4f)] public float decisionDelayMultiplier = 0.7f;
    [Min(0.8f)] public float damageMultiplier = 1.15f;

    [Header("Pola Serangan Baru di Stage Ini")]
    public EnemyAttackPatternSO stageTransitionPattern;
    public List<EnemyAttackPatternSO> unlockedPatterns = new List<EnemyAttackPatternSO>();
}

[CreateAssetMenu(fileName = "NewEnemyDefinition", menuName = "TLS/Enemy/Enemy Definition")]
public class EnemyDefinitionSO : ScriptableObject
{
    private const float DefaultTemplateMaxHealth = 40f;
    private const float DefaultTemplateAttackDamage = 12f;
    private const float DefaultTemplateMoveSpeed = 3.5f;

    [Header("Design Data (balance sheet)")]
    [SerializeField] private string designId;
    [SerializeField] private string englishName;
    [SerializeField] private int levelIndex = 1;
    [SerializeField] private string areaName;
    [SerializeField] private EnemyTier tier = EnemyTier.Normal;
    [SerializeField] private EnemyRole role = EnemyRole.Melee;
    [SerializeField] private float hpMultiplier = 1f;
    [SerializeField] private float damageMultiplier = 1f;
    [TextArea(2, 4)]
    [SerializeField] private string attackPattern;
    [TextArea(1, 3)]
    [SerializeField] private string telegraph;
    [SerializeField] private string weakness;
    [SerializeField] private string resistance;
    [SerializeField] private string immunities;
    [SerializeField] private string dropTableId;
    [SerializeField] private string loreId;
    [TextArea(2, 4)]
    [SerializeField] private string designNote;

    [Header("Boss Design (optional)")]
    [SerializeField] private string title;
    [SerializeField] private int phaseCount;
    [TextArea(2, 4)]
    [SerializeField] private string phase1Desc;
    [TextArea(2, 4)]
    [SerializeField] private string phase2Desc;
    [TextArea(2, 4)]
    [SerializeField] private string phase3Desc;
    [SerializeField] private float enrageTimer;
    [SerializeField] private float targetCombatSeconds;
    [SerializeField] private string mainReward;

    public string DesignId => designId;
    public string EnglishName => englishName;
    public int LevelIndex => levelIndex;
    public string AreaName => areaName;
    public EnemyTier Tier => tier;
    public EnemyRole Role => role;
    public float HpMultiplier => hpMultiplier;
    public float DamageMultiplier => damageMultiplier;
    public string AttackPattern => attackPattern;
    public string Telegraph => telegraph;
    public string Weakness => weakness;
    public string Resistance => resistance;
    public string Immunities => immunities;
    public string DropTableId => dropTableId;
    public string LoreId => loreId;
    public string DesignNote => designNote;
    public string Title => title;
    public int PhaseCount => phaseCount;
    public string Phase1Desc => phase1Desc;
    public string Phase2Desc => phase2Desc;
    public string Phase3Desc => phase3Desc;
    public float EnrageTimer => enrageTimer;
    public float TargetCombatSeconds => targetCombatSeconds;
    public string MainReward => mainReward;

    [Header("Identitas & Statistik Dasar (Legacy + Core)")]
    public string DisplayName = "Enemy";
    public EnemyArchetype Archetype = EnemyArchetype.Vanguard;
    public float MaxHealth = 40f;
    public float MoveSpeed = 3.5f;
    public float DetectRange = 12f;
    public float AttackRange = 1.8f;
    public float AttackDamage = 12f;
    public float AttackCooldown = 1.2f;
    public int ExpReward = 10;
    public int SoulsReward = 2;
    public AttackDefinitionSO Attack;

    [Header("Phase 1 — Positioning & Movement")]
    public float IdealCombatDistance = 2.0f;
    public float SpacingTolerance = 0.45f;
    public float StrafeSpeed = 2.2f;
    public float RepositionSpeed = 3.6f;
    public float RotationSpeed = 12f;

    [Header("Phase 1 — Stagger & Decision Rhythm")]
    public float StaggerPunishDuration = 2.0f;
    public Vector2 AttackDecisionDelay = new Vector2(0.25f, 0.55f);

    [Header("Phase 2 — Tactical Flanking & Spacing")]
    public PreferredCombatZone PreferredZone = PreferredCombatZone.Front;
    [Range(30f, 160f)] public float FlankAngle = 95f;
    public bool AllowRearFlank = false;
    [Range(15f, 90f)] public float PlayerFacingAvoidAngle = 45f;
    [Range(0f, 1f)] public float FlankRepositionChance = 0.65f;

    [Header("Phase 2 — Skirmisher Side Dash & Separation")]
    public bool CanSideDash = false;
    public float SideDashDistance = 2.2f;
    public float SideDashDuration = 0.18f;
    public float SideDashCooldown = 2.6f;
    public float SeparationRadius = 1.35f;
    public float SeparationStrength = 2.4f;

    [Header("Phase 3 — Ranger Spacing & Line of Sight")]
    [Tooltip("Jika player mendekat lebih dari jarak ini, Ranger akan mundur / Retreat Shot")]
    public float MinSafeDistance = 0f;
    public bool RequireLineOfSight = false;
    public LayerMask ObstacleLayerMask;

    [Header("Phase 3 — Bulwark Heavy Defense")]
    [Range(0f, 0.85f)] public float BaseStaggerResistance = 0f;
    public bool HasFrontalGuard = false;
    [Range(45f, 160f)] public float FrontalGuardAngle = 110f;

    [Header("Phase 4 — Elite & Boss Multi-Stage")]
    public bool IsEliteOrBoss = false;
    [Tooltip("Setiap kali pulih dari Staggered, MaxStagger bertambah sebesar persentase ini agar boss tidak mudah di-stunlock terus-menerus")]
    [Range(0f, 0.5f)] public float StaggerGrowthPerBreak = 0.20f;
    public List<BossStageConfig> BossStages = new List<BossStageConfig>();

    [Header("Phase 1-4 — Attack Patterns")]
    public List<EnemyAttackPatternSO> AttackPatterns = new List<EnemyAttackPatternSO>();

    // -------------------------------------------------------------------------
    // Remake §17.1 / §20 Level 1 roster (T-19)
    // -------------------------------------------------------------------------

    [Header("Remake Roster (§17.1 / §20)")]
    [Tooltip("Vertical Slice roster archetype (Chaser / Charger / Ranged / Elite Tank / Boss).")]
    [SerializeField] private EnemyRosterArchetype remakeRosterArchetype = EnemyRosterArchetype.Chaser;

    [Tooltip("Elite/Boss Poise pool (Rust Bear = 120). Ordinary enemies may leave at 0.")]
    [SerializeField] private float maxPoise;

    [Tooltip("True for Vertical Slice Level 1 roster entries (§20).")]
    [SerializeField] private bool isVerticalSliceLevel1Roster;

    [Tooltip("True when this catalog enemy is deferred beyond Vertical Slice spawn tables.")]
    [SerializeField] private bool deferredBeyondVerticalSlice;

    [Tooltip("Remake role blurb (e.g. Fast close-range pressure).")]
    [SerializeField] private string remakeRoleSummary = string.Empty;

    [Tooltip("True when ordinary hitstun is resisted while Poise remains above zero (Rust Bear §20.4).")]
    [SerializeField] private bool resistsOrdinaryHitstunWhilePoiseAboveZero;

    public EnemyRosterArchetype RemakeRosterArchetype => remakeRosterArchetype;
    public float MaxPoise => maxPoise;
    public bool IsVerticalSliceLevel1Roster => isVerticalSliceLevel1Roster;
    public bool DeferredBeyondVerticalSlice => deferredBeyondVerticalSlice;
    public string RemakeRoleSummary => remakeRoleSummary;
    public bool ResistsOrdinaryHitstunWhilePoiseAboveZero => resistsOrdinaryHitstunWhilePoiseAboveZero;

    // -------------------------------------------------------------------------
    // Remake §21 / §11.4 Boss pattern + health threshold gate (T-20)
    // -------------------------------------------------------------------------

    [Header("Remake Boss Patterns (§21 / §11.4)")]
    [Tooltip("Authored remake BossPatternSO list (Patih Wanara Ground Slam / Triple Claw / Pillar Sweep).")]
    [SerializeField] private List<BossPatternSO> remakeBossPatterns = new List<BossPatternSO>();

    [Tooltip("§11.4 / §21.2 Phase 2 HP threshold as a fraction of Max HP (Wanara = 0.50).")]
    [Range(0.05f, 0.95f)]
    [SerializeField] private float remakePhase2HpThresholdNormalized =
        CombatTaxonomy.PatihWanaraPhase2HpThresholdNormalized;

    [Tooltip("§21.1 Baseline target encounter duration floor (seconds).")]
    [SerializeField] private float remakeTargetDurationMinSeconds =
        CombatTaxonomy.PatihWanaraTargetDurationMinSeconds;

    [Tooltip("§21.1 Baseline target encounter duration ceiling (seconds).")]
    [SerializeField] private float remakeTargetDurationMaxSeconds =
        CombatTaxonomy.PatihWanaraTargetDurationMaxSeconds;

    public IReadOnlyList<BossPatternSO> RemakeBossPatterns => remakeBossPatterns;
    public float RemakePhase2HpThresholdNormalized => remakePhase2HpThresholdNormalized;
    public float RemakeTargetDurationMinSeconds => remakeTargetDurationMinSeconds;
    public float RemakeTargetDurationMaxSeconds => remakeTargetDurationMaxSeconds;

    /// <summary>§11.4 Absolute HP value of the Phase 2 threshold gate.</summary>
    public float GetPhase2ThresholdHp() =>
        Mathf.Max(0f, MaxHealth) * Mathf.Clamp01(remakePhase2HpThresholdNormalized);

    /// <summary>
    /// True when applying <paramref name="incomingDamage"/> to <paramref name="currentHp"/>
    /// would cross (or land at/below) the Phase 2 threshold while still above it (§11.4).
    /// </summary>
    public bool WouldCrossPhase2Threshold(float currentHp, float incomingDamage)
    {
        float threshold = GetPhase2ThresholdHp();
        if (currentHp <= threshold)
            return false;
        return currentHp - Mathf.Max(0f, incomingDamage) <= threshold;
    }

    /// <summary>
    /// §11.4 Clamp damage so HP lands exactly on the Phase 2 threshold instead of skipping it.
    /// Returns the clamped damage amount to apply. A Boss must never die from damage crossing
    /// a mandatory phase threshold — callers must then enter Phase Transition with damage disabled.
    /// </summary>
    public float ClampDamageToPhase2Threshold(float currentHp, float incomingDamage)
    {
        float threshold = GetPhase2ThresholdHp();
        float damage = Mathf.Max(0f, incomingDamage);
        if (currentHp <= threshold)
            return damage;

        float hpAfter = currentHp - damage;
        if (hpAfter > threshold)
            return damage;

        // Clamp so applied damage leaves HP exactly at the threshold.
        return Mathf.Max(0f, currentHp - threshold);
    }

    /// <summary>
    /// Enumerate remake boss patterns eligible for the given phase and current HP ratio.
    /// </summary>
    public void CollectEligibleBossPatterns(int bossPhase, float currentHpNormalized, List<BossPatternSO> results)
    {
        if (results == null)
            return;
        results.Clear();
        if (remakeBossPatterns == null)
            return;

        for (int i = 0; i < remakeBossPatterns.Count; i++)
        {
            BossPatternSO pattern = remakeBossPatterns[i];
            if (pattern != null && pattern.IsEligible(bossPhase, currentHpNormalized))
                results.Add(pattern);
        }
    }

    /// <summary>Remake currency reward naming (§20 table). Backed by serialized <see cref="SoulsReward"/>.</summary>
    public int DinarReward
    {
        get => SoulsReward;
        set => SoulsReward = Mathf.Max(0, value);
    }

    /// <summary>Resolved roster archetype: authored remake field, else taxonomy map from legacy tier/role/archetype.</summary>
    public EnemyRosterArchetype ResolveRosterArchetype()
    {
        if (isVerticalSliceLevel1Roster)
            return remakeRosterArchetype;
        return CombatTaxonomy.FromEnemyTier(tier, role);
    }

    public void ApplyDesignData(
        string id,
        string displayName,
        string english,
        int level,
        string area,
        EnemyTier enemyTier,
        EnemyRole enemyRole,
        float hpMult,
        float dmgMult,
        string pattern,
        string telegraphText,
        string weak,
        string resist,
        string immune,
        string dropTable,
        string lore,
        string note,
        string bossTitle,
        int phases,
        string phase1,
        string phase2,
        string phase3,
        float enrage,
        float targetSeconds,
        string reward,
        float designMoveSpeed = 0f,
        int expReward = 0,
        int currencyReward = 0,
        float levelBaseEnemyHp = 0f,
        float levelBaseEnemyDamage = 0f)
    {
        designId = id;
        englishName = english;
        levelIndex = level;
        areaName = area;
        tier = enemyTier;
        role = enemyRole;
        hpMultiplier = hpMult;
        damageMultiplier = dmgMult;
        attackPattern = pattern;
        telegraph = telegraphText;
        weakness = weak;
        resistance = resist;
        immunities = immune;
        dropTableId = dropTable;
        loreId = lore;
        designNote = note;
        title = bossTitle;
        phaseCount = phases;
        phase1Desc = phase1;
        phase2Desc = phase2;
        phase3Desc = phase3;
        enrageTimer = enrage;
        targetCombatSeconds = targetSeconds;
        mainReward = reward;

        if (!string.IsNullOrWhiteSpace(displayName))
            DisplayName = displayName;

        if (expReward > 0)
            ExpReward = expReward;

        if (currencyReward > 0)
            SoulsReward = currencyReward;

        if (designMoveSpeed > 0.01f && Mathf.Approximately(MoveSpeed, DefaultTemplateMoveSpeed))
            MoveSpeed = designMoveSpeed;

        float resolvedHpBase = levelBaseEnemyHp > 0f ? levelBaseEnemyHp : CombatCalculator.BaseHP;
        float resolvedDmgBase = levelBaseEnemyDamage > 0f ? levelBaseEnemyDamage : CombatCalculator.BaseATK;

        if (Mathf.Approximately(MaxHealth, DefaultTemplateMaxHealth))
            MaxHealth = Mathf.Max(1f, resolvedHpBase * hpMult);

        if (Mathf.Approximately(AttackDamage, DefaultTemplateAttackDamage))
            AttackDamage = Mathf.Max(0.1f, resolvedDmgBase * dmgMult);
    }

    public float ResolveDesignHp(float levelBaseEnemyHp) =>
        Mathf.Max(0f, levelBaseEnemyHp) * hpMultiplier;

    public float ResolveDesignDamage(float levelBaseEnemyDamage) =>
        Mathf.Max(0f, levelBaseEnemyDamage) * damageMultiplier;

    public static EnemyDefinitionSO CreateRuntime(string name, EnemyArchetype type)
    {
        EnemyDefinitionSO so = CreateInstance<EnemyDefinitionSO>();
        so.name = name;
        so.DisplayName = name;
        so.Archetype = type;

        if (type == EnemyArchetype.Skirmisher)
        {
            so.MaxHealth = 32f;
            so.MoveSpeed = 4.3f;
            so.StrafeSpeed = 3.1f;
            so.RepositionSpeed = 4.6f;
            so.AttackRange = 1.7f;
            so.IdealCombatDistance = 2.1f;
            so.AttackDamage = 10f;
            so.PreferredZone = PreferredCombatZone.Flank;
            so.FlankAngle = 100f;
            so.AllowRearFlank = true;
            so.CanSideDash = true;
            so.AttackDecisionDelay = new Vector2(0.20f, 0.42f);
        }
        else if (type == EnemyArchetype.Ranged || type == EnemyArchetype.Ranger)
        {
            so.AttackRange = 8.5f;
            so.IdealCombatDistance = 7.5f;
            so.MinSafeDistance = 3.8f;
            so.RequireLineOfSight = true;
            so.DetectRange = 14f;
            so.AttackDamage = 9f;
            so.MaxHealth = 30f;
            so.MoveSpeed = 3.4f;
            so.StrafeSpeed = 2.8f;
            so.RepositionSpeed = 4.0f;
            so.PreferredZone = PreferredCombatZone.Ranged;
        }
        else if (type == EnemyArchetype.Bulwark)
        {
            so.MaxHealth = 140f;
            so.AttackDamage = 20f;
            so.MoveSpeed = 2.4f;
            so.StrafeSpeed = 1.1f;
            so.RepositionSpeed = 2.2f;
            so.RotationSpeed = 6.5f;
            so.AttackRange = 2.4f;
            so.IdealCombatDistance = 2.2f;
            so.BaseStaggerResistance = 0.35f;
            so.HasFrontalGuard = true;
            so.PreferredZone = PreferredCombatZone.Front;
        }
        else if (type == EnemyArchetype.Elite || type == EnemyArchetype.Boss)
        {
            bool isBoss = type == EnemyArchetype.Boss;
            so.IsEliteOrBoss = true;
            so.MaxHealth = isBoss ? 320f : 180f;
            so.AttackDamage = isBoss ? 22f : 18f;
            so.MoveSpeed = 3.4f;
            so.StrafeSpeed = 2.4f;
            so.RepositionSpeed = 3.8f;
            so.AttackRange = 2.5f;
            so.IdealCombatDistance = 2.3f;
            so.BaseStaggerResistance = 0.25f;
            so.StaggerPunishDuration = isBoss ? 2.4f : 2.1f;
            so.StaggerGrowthPerBreak = 0.20f;
            so.PreferredZone = PreferredCombatZone.Front;
        }
        else if (type == EnemyArchetype.Controller)
        {
            so.MaxHealth = 36f;
            so.AttackDamage = 10f;
            so.MoveSpeed = 3.1f;
            so.AttackRange = 9.5f;
            so.IdealCombatDistance = 8.5f;
            so.MinSafeDistance = 4.2f;
            so.DetectRange = 15f;
            so.PreferredZone = PreferredCombatZone.Ranged;
        }

        return so;
    }

    /// <summary>
    /// Editor / generator write path for remake Vertical Slice Level 1 roster (§20 / T-19).
    /// Forces absolute sheet HP / Damage / XP / Dinar (not multiplier-derived).
    /// </summary>
    public void EditorConfigureRemakeLevel1Roster(
        string id,
        string displayName,
        string english,
        EnemyRosterArchetype rosterArchetype,
        EnemyTier enemyTier,
        EnemyRole enemyRole,
        float hp,
        float damage,
        int xp,
        int dinar,
        float poise,
        string pattern,
        string telegraphText,
        string roleSummary,
        bool resistHitstunWhilePoise,
        EnemyArchetype legacyArchetype,
        List<EnemyAttackPatternSO> patterns)
    {
        designId = id;
        DisplayName = displayName;
        englishName = english;
        levelIndex = 1;
        areaName = "Vertical Slice — Level 1";
        tier = enemyTier;
        role = enemyRole;
        remakeRosterArchetype = rosterArchetype;
        MaxHealth = hp;
        AttackDamage = damage;
        ExpReward = xp;
        SoulsReward = dinar;
        maxPoise = Mathf.Max(0f, poise);
        attackPattern = pattern;
        telegraph = telegraphText;
        remakeRoleSummary = roleSummary ?? string.Empty;
        resistsOrdinaryHitstunWhilePoiseAboveZero = resistHitstunWhilePoise;
        Archetype = legacyArchetype;
        IsEliteOrBoss = rosterArchetype == EnemyRosterArchetype.EliteTank
                        || rosterArchetype == EnemyRosterArchetype.Boss;
        isVerticalSliceLevel1Roster = true;
        deferredBeyondVerticalSlice = false;
        hpMultiplier = 1f;
        damageMultiplier = 1f;
        designNote = roleSummary ?? designNote;

        if (patterns != null)
            AttackPatterns = new List<EnemyAttackPatternSO>(patterns);
    }

    /// <summary>Marks a catalog enemy as out of Vertical Slice Level 1 spawn tables.</summary>
    public void EditorMarkDeferredBeyondVerticalSlice(bool deferred = true)
    {
        deferredBeyondVerticalSlice = deferred;
        if (deferred)
            isVerticalSliceLevel1Roster = false;
    }

    /// <summary>
    /// Editor / generator write path for remake boss pattern wiring + §11.4 threshold (T-20).
    /// Preserves absolute sheet HP / XP / Dinar from T-19.
    /// </summary>
    public void EditorConfigureRemakeBossPatterns(
        List<BossPatternSO> patterns,
        float phase2HpThresholdNormalized,
        float targetDurationMinSeconds,
        float targetDurationMaxSeconds,
        string patternBlurb,
        string telegraphBlurb,
        string phase1Description,
        string phase2Description)
    {
        remakeBossPatterns = patterns != null
            ? new List<BossPatternSO>(patterns)
            : new List<BossPatternSO>();
        remakePhase2HpThresholdNormalized = Mathf.Clamp(phase2HpThresholdNormalized, 0.05f, 0.95f);
        remakeTargetDurationMinSeconds = Mathf.Max(0f, targetDurationMinSeconds);
        remakeTargetDurationMaxSeconds = Mathf.Max(
            remakeTargetDurationMinSeconds,
            targetDurationMaxSeconds);

        if (!string.IsNullOrWhiteSpace(patternBlurb))
            attackPattern = patternBlurb;
        if (!string.IsNullOrWhiteSpace(telegraphBlurb))
            telegraph = telegraphBlurb;

        phaseCount = 2;
        if (!string.IsNullOrWhiteSpace(phase1Description))
            phase1Desc = phase1Description;
        if (!string.IsNullOrWhiteSpace(phase2Description))
            phase2Desc = phase2Description;

        // Midpoint of §21.1 duration band stored on the legacy design field for tooling.
        targetCombatSeconds = (remakeTargetDurationMinSeconds + remakeTargetDurationMaxSeconds) * 0.5f;
        IsEliteOrBoss = true;
    }

    /// <summary>Maps remake roster archetype onto the closest legacy <see cref="EnemyArchetype"/> for prefab bridges.</summary>
    public static EnemyArchetype ToLegacyArchetype(EnemyRosterArchetype roster)
    {
        return roster switch
        {
            EnemyRosterArchetype.Chaser => EnemyArchetype.Skirmisher,
            EnemyRosterArchetype.Charger => EnemyArchetype.Vanguard,
            EnemyRosterArchetype.Ranged => EnemyArchetype.Ranger,
            EnemyRosterArchetype.EliteTank => EnemyArchetype.Bulwark,
            EnemyRosterArchetype.Boss => EnemyArchetype.Boss,
            _ => EnemyArchetype.Melee
        };
    }
}