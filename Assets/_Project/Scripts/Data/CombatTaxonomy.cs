using System;

namespace TheLastSasak.Data
{
    /// <summary>
    /// Player / authorized attack action category (Re-make §6.2 AttackComboSO.attackCategory).
    /// </summary>
    public enum AttackCategory
    {
        Light = 0,
        Heavy = 1,
        ParryCounter = 2,
        DodgeCounter = 3,
        CinematicCounter = 4
    }

    /// <summary>
    /// Incoming threat classification for Parry / Guard resolution (Re-make §8.3).
    /// </summary>
    public enum AttackThreatClass
    {
        StandardParryableMelee = 0,
        ReflectableProjectile = 1,
        CinematicBossAttack = 2,
        UnparryableAttack = 3,
        EnvironmentalHazard = 4
    }

    /// <summary>
    /// Counter Opportunity source granted by Perfect Parry / Perfect Dodge / Cinematic Boss Parry
    /// (Re-make §5.3 / §8.5 / §9.1). Manual Attack required to execute (T-56).
    /// </summary>
    public enum CounterOpportunityKind
    {
        None = 0,
        PerfectParry = 1,
        PerfectDodge = 2,
        CinematicBossParry = 3
    }

    /// <summary>
    /// Multi-channel telegraph readability class (Re-make §8.4). Color is never the sole cue.
    /// </summary>
    public enum TelegraphClass
    {
        /// <summary>Orange-gold, four-point star, high-pitched audio.</summary>
        Parryable = 0,

        /// <summary>Bright gold, resonance ring, distinct high-pitched audio.</summary>
        CinematicBossOpportunity = 1,

        /// <summary>Deep red/purple geometric ground warning; visible before impact.</summary>
        Unparryable = 2
    }

    /// <summary>
    /// Anomaly Mark elements (Re-make §16.2). Tick execution belongs to AnomalyTickScheduler.
    /// </summary>
    public enum AnomalyElement
    {
        None = 0,
        Bara = 1,
        Petir = 2,
        Belerang = 3,
        TirtaSuci = 4
    }

    /// <summary>
    /// Vertical-slice enemy roster archetypes (Re-make §17.1).
    /// Distinct from legacy global EnemyArchetype and TheLastSasak.Enemy.EnemyArchetype —
    /// use CombatTaxonomy mapping helpers during migration.
    /// </summary>
    public enum EnemyRosterArchetype
    {
        Chaser = 0,
        Charger = 1,
        Ranged = 2,
        EliteTank = 3,
        Boss = 4
    }

    /// <summary>
    /// Chunk encounter classification tags (Re-make §23.3).
    /// </summary>
    public enum EncounterTag
    {
        Combat = 0,
        Exploration = 1,
        Treasure = 2,
        Hazard = 3,
        Recovery = 4,
        Elite = 5,
        BossApproach = 6
    }

    /// <summary>
    /// Locked numeric definitions and legacy→bible taxonomy adapters for remake combat data.
    /// </summary>
    public static class CombatTaxonomy
    {
        // --- Anomaly Mark / Disorder shared rules (Re-make §16.1 / §16.3) ---

        /// <summary>§16.1 Each target may hold a maximum of one active Anomaly Mark.</summary>
        public const int AnomalyMaxMarksPerTarget = 1;

        /// <summary>§16.1 Baseline Mark duration (seconds).</summary>
        public const float AnomalyMarkDurationSeconds = 5f;

        /// <summary>§16.1 Disorder Lockout after a Disorder trigger (seconds).</summary>
        public const float DisorderLockoutSeconds = 3f;

        /// <summary>§16.3 Baseline Disorder explosion radius (meters).</summary>
        public const float DisorderExplosionRadiusMeters = 3f;

        /// <summary>§16.3 Disorder explosions must not automatically spread new Marks.</summary>
        public const bool DisorderSpreadsNewMarks = false;

        // --- Anomaly element constants (Re-make §16.2 / §11.3) ---

        public const float BaraDamagePerSecond = 6f;
        public const float BaraDurationSeconds = 4f;
        public const bool BaraDoesNotStack = true;

        public const int PetirMaxTargets = 4;
        public const float PetirSearchRadiusMeters = 4.5f;
        public const float PetirDamageReductionPerBounce = 0.20f;

        public const float BelerangPoiseDamageBonus = 0.35f;
        public const bool BelerangCreatesSeparateArmorBreak = false;

        public const float TirtaSuciHpDamageBonusVsWishaKarat = 0.15f;
        /// <summary>§11.3 R_target while Tirta Suci Mark is active on a Wisha Karat target.</summary>
        public const float TirtaSuciTargetModifierVsWishaKarat = 1.15f;
        public const float TirtaSuciTargetModifierDefault = 1.00f;
        public const float TirtaSuciDisorderHealAmount = 3f;
        public const float TirtaSuciDisorderHealCooldownSeconds = 2f;

        // --- Level 1 roster sheet (Re-make §20.0–20.4) ---

        public const float AcidKomodoHatchlingHp = 45f;
        public const float AcidKomodoHatchlingDamage = 8f;
        public const int AcidKomodoHatchlingXp = 10;
        public const int AcidKomodoHatchlingDinar = 1;
        public const float AcidKomodoBiteTelegraphSeconds = 0.45f;

        public const float SawBackedBabirusaHp = 75f;
        public const float SawBackedBabirusaDamage = 14f;
        public const int SawBackedBabirusaXp = 18;
        public const int SawBackedBabirusaDinar = 2;
        public const float SawBackedBabirusaChargeTelegraphSeconds = 0.70f;
        public const float SawBackedBabirusaPillarStunSeconds = 2.0f;

        public const float ConcreteOrangutanHp = 60f;
        public const float ConcreteOrangutanDamage = 10f;
        public const int ConcreteOrangutanXp = 15;
        public const int ConcreteOrangutanDinar = 2;
        public const float ConcreteOrangutanThrowTelegraphSeconds = 0.60f;

        public const float RustBearHp = 260f;
        public const float RustBearDamage = 18f;
        public const float RustBearPoise = 120f;
        public const int RustBearXp = 65;
        public const int RustBearDinar = 8;
        public const float RustBearClawTelegraphSeconds = 0.65f;
        public const float RustBearClawRangeMeters = 2.4f;
        public const float RustBearClawAngleDegrees = 80f;
        public const float RustBearClawActiveSeconds = 0.14f;
        public const float RustBearClawRecoverySeconds = 0.55f;
        public const float RustBearClawPatternCooldownSeconds = 1.5f;
        /// <summary>§17.3 Elite/Boss stun vulnerability (mirrors CombatCalculator.TargetStateStunnedMultiplier).</summary>
        public const float EliteBossStunDamageVulnerability = 1.50f;

        public const float PatihWanaraHp = 1400f;
        public const float PatihWanaraDamageMin = 16f;
        public const float PatihWanaraDamageMax = 24f;
        public const int PatihWanaraXp = 250;
        public const int PatihWanaraDinar = 35;

        // --- Patih Wanara boss patterns (Re-make §21.1–21.6 / §11.4) ---

        /// <summary>§11.4 / §21.2 Phase 2 begins at 50% Max HP.</summary>
        public const float PatihWanaraPhase2HpThresholdNormalized = 0.50f;

        /// <summary>§21.1 Baseline target encounter duration (seconds) — tuning floor.</summary>
        public const float PatihWanaraTargetDurationMinSeconds = 90f;

        /// <summary>§21.1 Baseline target encounter duration (seconds) — tuning ceiling.</summary>
        public const float PatihWanaraTargetDurationMaxSeconds = 150f;

        // Ground Slam (§21.3) — Unparryable expanding ring, both phases.
        public const float WanaraGroundSlamTelegraphSeconds = 0.75f;
        public const float WanaraGroundSlamMaxRadiusMeters = 12.0f;
        public const float WanaraGroundSlamRingThicknessMeters = 1.2f;
        public const float WanaraGroundSlamDamage = 18f;
        /// <summary>§21.3 Expansion speed — [TUNING] baseline for Vertical Slice.</summary>
        public const float WanaraGroundSlamWaveExpansionSpeedMetersPerSecond = 8.0f;
        /// <summary>§21.3 Active duration — [TUNING] = maxRadius / expansionSpeed.</summary>
        public const float WanaraGroundSlamActiveDurationSeconds =
            WanaraGroundSlamMaxRadiusMeters / WanaraGroundSlamWaveExpansionSpeedMetersPerSecond;
        /// <summary>§21.3 Damage window ≈ ringThickness / expansionSpeed (collision ≠ visual overlap).</summary>
        public const float WanaraGroundSlamDamageWindowSeconds =
            WanaraGroundSlamRingThicknessMeters / WanaraGroundSlamWaveExpansionSpeedMetersPerSecond;

        // Triple Claw (§21.4) — Parryable combo; Claw 3 = Cinematic Boss Parry Opportunity.
        public const float WanaraClaw1TelegraphSeconds = 0.55f;
        public const float WanaraClaw1ActiveSeconds = 0.12f;
        public const float WanaraClaw1RecoverySeconds = 0.25f;
        public const float WanaraClaw1Damage = 16f;

        public const float WanaraClaw2TelegraphSeconds = 0.45f;
        public const float WanaraClaw2ActiveSeconds = 0.12f;
        public const float WanaraClaw2RecoverySeconds = 0.25f;
        public const float WanaraClaw2Damage = 16f;

        public const float WanaraClaw3TelegraphSeconds = 0.65f;
        public const float WanaraClaw3ActiveSeconds = 0.15f;
        public const float WanaraClaw3RecoverySeconds = 0.50f;
        public const float WanaraClaw3Damage = 22f;

        // Pillar Sweep (§21.5) — Unparryable, Phase 2 only (HP &lt; 50%).
        public const float WanaraPillarSweepTelegraphSeconds = 0.85f;
        public const float WanaraPillarSweepActiveSeconds = 0.25f;
        public const float WanaraPillarSweepRecoverySeconds = 1.60f;
        public const float WanaraPillarSweepDamage = 24f;
        public const float WanaraPillarSweepArcDegrees = 180f;
        /// <summary>§21.5 Recovery is a guaranteed punish window and does not consume another Attack Token.</summary>
        public const bool WanaraPillarSweepPunishDoesNotConsumeAttackToken = true;

        // --- Attack Token Budget (Re-make §18.3 / §45.4) ---

        /// <summary>§18.3 Ordinary combat — maximum simultaneous ordinary attackers.</summary>
        public const int AttackTokenMaxOrdinaryAttackers = 2;

        /// <summary>§18.3 Minimum interval between successful token grants (seconds).</summary>
        public const float AttackTokenMinGrantIntervalSeconds = 0.35f;

        /// <summary>§18.3 Elite/Boss combat — maximum Elite/Boss attackers.</summary>
        public const int AttackTokenMaxEliteBossAttackers = 1;

        /// <summary>§18.3 Elite/Boss combat — maximum ordinary minion attackers while an elite token is held.</summary>
        public const int AttackTokenMaxMinionDuringEliteCombat = 1;

        // --- AttackComboSO cancel + multipliers (Re-make §6.3 / §6.4) ---

        /// <summary>
        /// Light Attack: Dash/Parry cancel begins after the first 20% of the post-active interval (§6.3).
        /// </summary>
        public const float LightCancelPostActiveFraction = 0.20f;

        public const float LightAttackDamageMultiplier = 1.00f;
        public const float HeavyFinisherDamageMultiplier = 1.45f;
        public const float DodgeCounterDamageMultiplier = 1.50f;
        public const float ParryCounterDamageMultiplier = 1.60f;
        public const float CinematicBossParryDamageMultiplier = 2.20f;

        public const float LightAttackPoiseMultiplier = 1.00f;
        public const float HeavyFinisherPoiseMultiplier = 1.50f;

        /// <summary>
        /// Attack-specific baseline for Dodge Counter when no override is authored (§6.4 "other counters").
        /// </summary>
        public const float DodgeCounterPoiseMultiplier = 1.35f;

        /// <summary>
        /// Attack-specific baseline for Parry Counter when no override is authored (§6.4 "other counters").
        /// </summary>
        public const float ParryCounterPoiseMultiplier = 1.60f;

        /// <summary>
        /// Attack-specific baseline for Cinematic Boss Parry when no override is authored (§6.4 "other counters").
        /// </summary>
        public const float CinematicBossParryPoiseMultiplier = 2.00f;

        /// <summary>
        /// Default damage multiplier for an <see cref="AttackCategory"/> (§6.4).
        /// </summary>
        public static float GetDefaultDamageMultiplier(AttackCategory category)
        {
            switch (category)
            {
                case AttackCategory.Light:
                    return LightAttackDamageMultiplier;
                case AttackCategory.Heavy:
                    return HeavyFinisherDamageMultiplier;
                case AttackCategory.DodgeCounter:
                    return DodgeCounterDamageMultiplier;
                case AttackCategory.ParryCounter:
                    return ParryCounterDamageMultiplier;
                case AttackCategory.CinematicCounter:
                    return CinematicBossParryDamageMultiplier;
                default:
                    return LightAttackDamageMultiplier;
            }
        }

        /// <summary>
        /// Default poise multiplier for an <see cref="AttackCategory"/> (§6.4).
        /// Counters use attack-specific baselines until an SO overrides them.
        /// </summary>
        public static float GetDefaultPoiseMultiplier(AttackCategory category)
        {
            switch (category)
            {
                case AttackCategory.Light:
                    return LightAttackPoiseMultiplier;
                case AttackCategory.Heavy:
                    return HeavyFinisherPoiseMultiplier;
                case AttackCategory.DodgeCounter:
                    return DodgeCounterPoiseMultiplier;
                case AttackCategory.ParryCounter:
                    return ParryCounterPoiseMultiplier;
                case AttackCategory.CinematicCounter:
                    return CinematicBossParryPoiseMultiplier;
                default:
                    return LightAttackPoiseMultiplier;
            }
        }

        // --- Parry timeline (Re-make §8.2) [TUNING] ---

        public const float ParryStartupSeconds = 0.03f;
        public const float PerfectParryWindowSeconds = 0.12f;
        public const float NormalGuardWindowSeconds = 0.13f;
        public const float ParryWhiffRecoverySeconds = 0.28f;
        public const float ParryCounterOpportunitySeconds = 0.40f;

        // --- Perfect Dodge (Re-make §5.2–5.3) ---

        /// <summary>Validation window around expected impact for Perfect Dodge (§5.3).</summary>
        public const float PerfectDodgeValidationWindowSeconds = 0.10f;

        /// <summary>Counter Opportunity duration after successful Perfect Dodge (§5.3).</summary>
        public const float PerfectDodgeCounterOpportunitySeconds = 0.40f;

        // --- Localized Cinematic Boss Parry presentation (Re-make §9.1) ---

        public const float CinematicBossParryLocalTimeScale = 0.25f;
        public const float CinematicBossParryRealtimeDurationSeconds = 0.18f;
        public const float CinematicBossParryCameraZoomPercent = 0.12f;
        public const float CinematicBossParryCounterInvulnerabilitySeconds = 0.25f;

        // --- Perfect Parry / Guard outcomes (Re-make §8.3) ---

        public const float PerfectParryPoiseDamageMultiplier = 2.5f;
        public const float NormalGuardDamageReduction = 0.70f;
        /// <summary>Damage fraction remaining after Normal Guard (1 − 70% reduction).</summary>
        public const float NormalGuardDamageTakenMultiplier = 1f - NormalGuardDamageReduction;
        public const float ReflectedProjectileDamageMultiplier = 1.50f;

        /// <summary>
        /// Infers §8.3 threat class from a damage packet when authors have not set
        /// <see cref="DamageInfo.ThreatClass"/> explicitly.
        /// </summary>
        public static AttackThreatClass InferThreatClass(in DamageInfo info)
        {
            if (info.HasThreatClass)
                return info.ThreatClass;

            if (info.IsEnvironmentalHazard)
                return AttackThreatClass.EnvironmentalHazard;

            if (info.IsCinematicBossAttack)
                return AttackThreatClass.CinematicBossAttack;

            if (!info.CanBeParried)
                return AttackThreatClass.UnparryableAttack;

            if (info.Instigator != null && info.Instigator.GetComponent<Projectile>() != null)
                return AttackThreatClass.ReflectableProjectile;

            return AttackThreatClass.StandardParryableMelee;
        }

        /// <summary>
        /// Default telegraph readability class for a given attack threat (Re-make §8.3 → §8.4).
        /// </summary>
        public static TelegraphClass GetDefaultTelegraphClass(AttackThreatClass threat)
        {
            switch (threat)
            {
                case AttackThreatClass.StandardParryableMelee:
                case AttackThreatClass.ReflectableProjectile:
                    return TelegraphClass.Parryable;

                case AttackThreatClass.CinematicBossAttack:
                    return TelegraphClass.CinematicBossOpportunity;

                case AttackThreatClass.UnparryableAttack:
                case AttackThreatClass.EnvironmentalHazard:
                    return TelegraphClass.Unparryable;

                default:
                    return TelegraphClass.Unparryable;
            }
        }

        /// <summary>
        /// Whether Perfect Parry can resolve against this threat class.
        /// Unparryable and environmental hazards bypass Parry and Guard.
        /// </summary>
        public static bool CanPerfectParry(AttackThreatClass threat)
        {
            return threat == AttackThreatClass.StandardParryableMelee
                || threat == AttackThreatClass.ReflectableProjectile
                || threat == AttackThreatClass.CinematicBossAttack;
        }

        /// <summary>
        /// Whether Normal Guard can reduce damage from this threat class.
        /// </summary>
        public static bool CanNormalGuard(AttackThreatClass threat)
        {
            return threat == AttackThreatClass.StandardParryableMelee
                || threat == AttackThreatClass.ReflectableProjectile
                || threat == AttackThreatClass.CinematicBossAttack;
        }

        /// <summary>
        /// Maps legacy balance-sheet <see cref="EnemyRole"/> onto the §17.1 roster archetype.
        /// </summary>
        public static EnemyRosterArchetype FromEnemyRole(EnemyRole role)
        {
            switch (role)
            {
                case EnemyRole.Ranged:
                case EnemyRole.Mage:
                case EnemyRole.Support:
                    return EnemyRosterArchetype.Ranged;

                case EnemyRole.Tank:
                    return EnemyRosterArchetype.EliteTank;

                case EnemyRole.Boss:
                    return EnemyRosterArchetype.Boss;

                case EnemyRole.Melee:
                case EnemyRole.Swarm:
                case EnemyRole.Assassin:
                default:
                    return EnemyRosterArchetype.Chaser;
            }
        }

        /// <summary>
        /// Maps legacy <see cref="EnemyTier"/> hints onto the §17.1 roster when role alone is ambiguous.
        /// Elite/Miniboss without an explicit Boss role become Elite Tank; Boss tier maps to Boss.
        /// </summary>
        public static EnemyRosterArchetype FromEnemyTier(EnemyTier tier, EnemyRole role)
        {
            if (tier == EnemyTier.Boss || role == EnemyRole.Boss)
                return EnemyRosterArchetype.Boss;

            if (tier == EnemyTier.Elite || tier == EnemyTier.Miniboss)
                return EnemyRosterArchetype.EliteTank;

            return FromEnemyRole(role);
        }

        /// <summary>
        /// Maps the global legacy EnemyArchetype (EnemyDefinitionSO / spawn points) onto the §17.1 roster.
        /// </summary>
        public static EnemyRosterArchetype FromLegacyEnemyArchetype(global::EnemyArchetype archetype)
        {
            return FromLegacyEnemyArchetypeValue((int)archetype);
        }

        /// <summary>
        /// Int overload for systems that only hold the serialized legacy archetype ordinal.
        /// Legacy order (EnemyDefinitionSO): Melee=0, Ranged=1, Elite=2, Vanguard=3, Skirmisher=4,
        /// Ranger=5, Bulwark=6, Controller=7, Boss=8.
        /// </summary>
        public static EnemyRosterArchetype FromLegacyEnemyArchetypeValue(int legacyArchetypeValue)
        {
            switch (legacyArchetypeValue)
            {
                case 1: // Ranged
                case 5: // Ranger
                case 7: // Controller (support / zone control → ranged family)
                    return EnemyRosterArchetype.Ranged;

                case 2: // Elite
                case 6: // Bulwark
                    return EnemyRosterArchetype.EliteTank;

                case 8: // Boss
                    return EnemyRosterArchetype.Boss;

                case 0: // Melee
                case 3: // Vanguard
                case 4: // Skirmisher
                default:
                    // Charger has no legacy ordinal — new content assigns EnemyRosterArchetype.Charger directly.
                    return EnemyRosterArchetype.Chaser;
            }
        }

        /// <summary>
        /// Maps TheLastSasak.Enemy.EnemyArchetype spatial-director values onto §17.1 roster.
        /// </summary>
        public static EnemyRosterArchetype FromSpatialEnemyArchetype(Enemy.EnemyArchetype archetype)
        {
            return FromSpatialEnemyArchetypeValue((int)archetype);
        }

        /// <summary>
        /// Int overload for spatial archetype ordinals:
        /// Vanguard=0, Skirmisher=1, Ranger=2, Bulwark=3, Controller=4.
        /// </summary>
        public static EnemyRosterArchetype FromSpatialEnemyArchetypeValue(int spatialArchetypeValue)
        {
            switch (spatialArchetypeValue)
            {
                case 2: // Ranger
                case 4: // Controller
                    return EnemyRosterArchetype.Ranged;

                case 3: // Bulwark
                    return EnemyRosterArchetype.EliteTank;

                case 0: // Vanguard
                case 1: // Skirmisher
                default:
                    return EnemyRosterArchetype.Chaser;
            }
        }

        /// <summary>
        /// Petir bounce damage multiplier after <paramref name="bounceIndex"/> hops (0 = first target).
        /// Each subsequent bounce reduces damage by <see cref="PetirDamageReductionPerBounce"/>.
        /// </summary>
        public static float GetPetirBounceDamageMultiplier(int bounceIndex)
        {
            if (bounceIndex <= 0)
                return 1f;

            int capped = Math.Min(bounceIndex, PetirMaxTargets - 1);
            float multiplier = 1f;
            for (int i = 0; i < capped; i++)
                multiplier *= (1f - PetirDamageReductionPerBounce);

            return multiplier;
        }

        /// <summary>
        /// True when the encounter tag implies a combat population budget / combat director ownership.
        /// </summary>
        public static bool IsCombatEncounter(EncounterTag tag)
        {
            return tag == EncounterTag.Combat
                || tag == EncounterTag.Elite
                || tag == EncounterTag.BossApproach
                || tag == EncounterTag.Hazard;
        }

        // --- Chunk generation structure (Re-make §23.1–23.2 / §22.2) ---

        /// <summary>§23.1 One Story Level contains 8–10 Chunk Instances (includes Boss Arena).</summary>
        public const int StoryLevelChunkInstanceMin = 8;
        public const int StoryLevelChunkInstanceMax = 10;

        /// <summary>§23.1 Initial library size (eight Chunk Prefab categories).</summary>
        public const int InitialChunkPrefabLibraryCount = 8;

        public const int ZoneIChunkMin = 2;
        public const int ZoneIChunkMax = 3;
        public const int ZoneIIChunkMin = 3;
        public const int ZoneIIChunkMax = 4;
        /// <summary>§23.2 Zone III: 2 regular chunks (+ Relic Altar / Boss Approach / Boss Arena).</summary>
        public const int ZoneIIIRegularChunkCount = 2;

        /// <summary>
        /// §22.2 Generator version for run diagnostics / save metadata.
        /// Bump when chunk composition hashing inputs change; loot-only changes must not bump this.
        /// </summary>
        public const int ChunkGeneratorVersion = 1;

        /// <summary>Maps a §23.6 category onto its default encounter tag.</summary>
        public static EncounterTag DefaultEncounterTagForChunkCategory(ChunkCategory category)
        {
            switch (category)
            {
                case ChunkCategory.TreasureClearing:
                    return EncounterTag.Treasure;
                case ChunkCategory.HazardArena:
                    return EncounterTag.Hazard;
                case ChunkCategory.BossApproach:
                    return EncounterTag.BossApproach;
                case ChunkCategory.RiverCrossing:
                case ChunkCategory.BrokenBridge:
                    return EncounterTag.Exploration;
                case ChunkCategory.OpenCourtyard:
                case ChunkCategory.NarrowRuins:
                case ChunkCategory.PillarForest:
                default:
                    return EncounterTag.Combat;
            }
        }
    }
}
