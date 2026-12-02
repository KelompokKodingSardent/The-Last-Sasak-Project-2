namespace TheLastSasak.Data
{
    /// <summary>
    /// Shared gameplay enums used by legacy and remake ScriptableObjects.
    /// Combat remake taxonomy (AttackCategory, AttackThreatClass, TelegraphClass,
    /// AnomalyElement, EnemyRosterArchetype, EncounterTag) lives in CombatTaxonomy.cs
    /// in this same namespace — do not duplicate those enums here.
    /// </summary>
    /// <remarks>
    /// Serialization rule (OWNERSHIP_MAP §5): append new values only; never reorder
    /// existing integer assignments. Prefer CombatTaxonomy mapping helpers when bridging
    /// legacy roles/tiers onto the §17.1 roster.
    /// </remarks>
    public enum WeaponType
    {
        Sword = 0,
        Dagger = 1,
        Spear = 2,
        Axe = 3,
        Bow = 4,
        Other = 5,
        /// <summary>Vertical-slice precision weapon — Keris Pusaka Sukarara (Re-make §13).</summary>
        Keris = 6,
        /// <summary>Vertical-slice heavy cleave weapon — Kujang Crescent Blade (Re-make §13).</summary>
        Kujang = 7,
        /// <summary>Micro-lunge dagger — Badik (Re-make §4.7). Append-only; may be deferred beyond P0.</summary>
        Badik = 8
    }

    /// <summary>
    /// Remake finisher payload authored on <c>WeaponDefinitionSO</c> (Re-make §13.2–13.3).
    /// Serialized ints are append-only.
    /// </summary>
    public enum WeaponFinisherKind
    {
        None = 0,
        /// <summary>Keris fifth-hit straight wind wave projectile.</summary>
        WindProjectile = 1,
        /// <summary>Kujang third-hit ground impact AoE.</summary>
        GroundSlam = 2
    }

    public enum ItemRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4
    }

    /// <summary>
    /// Legacy weapon parry-profile labels on WeaponDefinitionSO.
    /// Remake Parry/Dodge timing is owned by ParryDodgeController + AttackComboSO (T-10 / T-54),
    /// not by expanding this enum as combat authority.
    /// </summary>
    public enum ParryType
    {
        Quick = 0,
        Balanced = 1,
        Heavy = 2,
        Extended = 3,
        Evade = 4
    }

    /// <summary>
    /// Legacy enemy tier labels on EnemyDefinitionSO. Map to
    /// <see cref="EnemyRosterArchetype"/> via <see cref="CombatTaxonomy.FromEnemyTier"/>.
    /// </summary>
    public enum EnemyTier
    {
        Normal = 0,
        Elite = 1,
        Miniboss = 2,
        Boss = 3
    }

    /// <summary>
    /// Legacy enemy role labels on EnemyDefinitionSO / EnemyArchetypeBehaviour.
    /// Map to <see cref="EnemyRosterArchetype"/> via <see cref="CombatTaxonomy.FromEnemyRole"/>.
    /// </summary>
    public enum EnemyRole
    {
        Melee = 0,
        Swarm = 1,
        Assassin = 2,
        Tank = 3,
        Ranged = 4,
        Support = 5,
        Mage = 6,
        Boss = 7
    }

    public enum DropSourceType
    {
        Enemy = 0,
        Boss = 1,
        Chest = 2,
        Breakable = 3,
        Quest = 4,
        /// <summary>§25.3 Elite reward path (T-94). Append-only.</summary>
        Elite = 5,
        /// <summary>§29.2 Vendor / Traveling Altar purchase path (T-94). Append-only.</summary>
        Vendor = 6,
        /// <summary>§25.3 Traveling Altar stamp acquisition (T-94). Append-only.</summary>
        TravelingAltar = 7
    }

    /// <summary>
    /// Drop table payout kind (T-94). Append-only; default Item preserves legacy entries.
    /// </summary>
    public enum DropRewardKind
    {
        Item = 0,
        Dinar = 1,
        Experience = 2,
        Stamp = 3
    }

    /// <summary>
    /// Geometric telegraph mesh / indicator shape (presentation / hit volume layout).
    /// Distinct from remake readability class <see cref="TelegraphClass"/> (Parryable /
    /// CinematicBossOpportunity / Unparryable) defined in CombatTaxonomy.cs.
    /// </summary>
    public enum TelegraphShapeType
    {
        Circle = 0,
        Cone = 1,
        Line = 2,
        ExpandingRing = 3,
        /// <summary>180° (or authored) arc sweep — Patih Wanara Pillar Sweep (§21.5).</summary>
        Arc = 4
    }

    /// <summary>
    /// Boss pattern delivery kind for <c>BossPatternSO</c> (Re-make §21 / T-20). Append-only.
    /// </summary>
    public enum BossPatternKind
    {
        None = 0,
        /// <summary>Expanding radial shockwave ring (Wanara Ground Slam §21.3).</summary>
        ExpandingRingShockwave = 1,
        /// <summary>Sequential melee combo strikes (Wanara Triple Claw §21.4).</summary>
        MeleeCombo = 2,
        /// <summary>Wide arc sweep (Wanara Pillar Sweep §21.5).</summary>
        ArcSweep = 3
    }

    /// <summary>
    /// Collision volume used by boss patterns. Damage resolves only inside the authored
    /// damage window / collision shape — never from visual FX overlap alone (§21.3).
    /// </summary>
    public enum BossCollisionShape
    {
        None = 0,
        ExpandingRing = 1,
        Cone = 2,
        Arc = 3
    }

    /// <summary>
    /// Visual armor equip slots (Re-make §14.1). Append-only ints.
    /// Each equipped piece occupies exactly one slot and carries one Main Affix.
    /// </summary>
    public enum ArmorSlot
    {
        None = 0,
        Head = 1,
        Chest = 2,
        Thigh = 3,
        Legs = 4
    }

    /// <summary>
    /// Main affix category on <c>ArmorDefinitionSO</c> (Re-make §14.2).
    /// Each armor slot must use a distinct category. Same-category stacking
    /// is capped at +40% combined fractional bonus.
    /// Serialized ints are append-only.
    /// </summary>
    public enum ArmorAffixCategory
    {
        None = 0,
        /// <summary>Head baseline: Critical Chance (+12%).</summary>
        CriticalChance = 1,
        /// <summary>Chest baseline: Maximum HP (+25 flat).</summary>
        MaximumHp = 2,
        /// <summary>Thigh baseline: Dash Lockout Reduction (−15%).</summary>
        DashLockoutReduction = 3,
        /// <summary>Legs baseline: Movement Speed (+12%).</summary>
        MovementSpeed = 4
    }

    /// <summary>
    /// Active Artifact effect kinds for Vertical Slice (Re-make §15.2–15.3).
    /// Serialized ints are append-only. Runtime activation lives in T-61.
    /// </summary>
    public enum ActiveArtifactKind
    {
        None = 0,
        /// <summary>Gendang Beleq — sound-wave AoE; never auto-grants free Boss Stun.</summary>
        GendangBeleq = 1,
        /// <summary>Perisai Sasak — temporary Shield HP following §11.7 rules.</summary>
        PerisaiSasak = 2
    }

    /// <summary>
    /// Player combat / presentation contexts used by Artifact interruption policy (§15.5).
    /// Distinct from runtime <c>PlayerActionState</c>; maps at the input-priority layer (T-61).
    /// Serialized ints are append-only.
    /// </summary>
    public enum ArtifactActivationContext
    {
        Locomotion = 0,
        LightAttack = 1,
        HeavyFinisher = 2,
        Dash = 3,
        Parry = 4,
        MandatoryHitReaction = 5,
        Knockdown = 6,
        Death = 7,
        CinematicBossParry = 8
    }

    /// <summary>
    /// Result of §15.5 Artifact activation gating against <see cref="ArtifactActivationContext"/>.
    /// </summary>
    public enum ArtifactActivationGate
    {
        Allowed = 0,
        /// <summary>Allowed only through an authorized cancel transition (Light Attack).</summary>
        AllowedViaCancelTransition = 1,
        Rejected = 2
    }

    /// <summary>
    /// Locked Disorder resolution order when a different element hits a marked target (Re-make §16.3).
    /// Serialized ints are append-only; step sequence is fixed for Vertical Slice.
    /// </summary>
    public enum DisorderResolutionStep
    {
        /// <summary>1. Resolve the incoming attack's direct HP damage.</summary>
        ResolveIncomingDirectHpDamage = 0,
        /// <summary>2. Inspect the existing Mark.</summary>
        InspectExistingMark = 1,
        /// <summary>3. If both elements match, refresh the current Mark.</summary>
        RefreshMarkIfSameElement = 2,
        /// <summary>4. If the elements differ, consume both Marks.</summary>
        ConsumeMarksIfDifferentElement = 3,
        /// <summary>5. Trigger Disorder.</summary>
        TriggerDisorder = 4,
        /// <summary>6. Apply Disorder area damage.</summary>
        ApplyDisorderAreaDamage = 5,
        /// <summary>7. Start the target's Disorder Lockout.</summary>
        StartDisorderLockout = 6,
        /// <summary>8. Continue independently scheduled DoT effects until their own expiration.</summary>
        ContinueIndependentDotEffects = 7
    }

    /// <summary>
    /// Jampi design categories (Re-make §25.2). Not every Jampi is a direct damage upgrade.
    /// Serialized ints are append-only.
    /// </summary>
    public enum JampiDesignCategory
    {
        None = 0,
        Damage = 1,
        Movement = 2,
        Survival = 3,
        AttackBehavior = 4,
        Utility = 5,
        Elemental = 6
    }

    /// <summary>
    /// Stamp weapon-behavior modifiers (Re-make §25.3). Serialized ints are append-only.
    /// </summary>
    public enum StampEffectKind
    {
        None = 0,
        /// <summary>Stamp Pembelah — adds a wind projectile to a configured weapon attack.</summary>
        WindProjectile = 1,
        /// <summary>Stamp Penghancur — adds +50% Poise Damage.</summary>
        PoiseDamageBonus = 2
    }

    /// <summary>
    /// Weapon Evolution effect kinds (Re-make §26.2). Serialized ints are append-only.
    /// </summary>
    public enum WeaponEvolutionEffectKind
    {
        None = 0,
        /// <summary>Keris Nagasasra Badai — thrusts summon chained lightning.</summary>
        ChainedLightningThrusts = 1,
        /// <summary>Kujang Kawah Merah — attacks leave explosive lava fractures.</summary>
        ExplosiveLavaFractures = 2
    }

    /// <summary>
    /// Authorized Evolution Altar sites for §26.3 anti-bad-RNG guarantee.
    /// Serialized ints are append-only.
    /// </summary>
    public enum EvolutionAltarSite
    {
        None = 0,
        /// <summary>Relic Altar, end of Zone II.</summary>
        RelicAltarZoneII = 1,
        /// <summary>Relic Forge, end of Zone III.</summary>
        RelicForgeZoneIII = 2
    }

    /// <summary>
    /// Story Level zone band for chunk assignment (Re-make §23.2). Append-only.
    /// </summary>
    public enum StoryZone
    {
        None = 0,
        /// <summary>Zone I — Arrival (2–3 chunks).</summary>
        ZoneI_Arrival = 1,
        /// <summary>Zone II — Escalation (3–4 chunks).</summary>
        ZoneII_Escalation = 2,
        /// <summary>Zone III — Climax (2 regular + Boss Approach / Arena).</summary>
        ZoneIII_Climax = 3
    }

    /// <summary>
    /// Initial eight-prefab chunk library categories (Re-make §23.6). Append-only.
    /// </summary>
    public enum ChunkCategory
    {
        None = 0,
        OpenCourtyard = 1,
        NarrowRuins = 2,
        BrokenBridge = 3,
        PillarForest = 4,
        RiverCrossing = 5,
        TreasureClearing = 6,
        HazardArena = 7,
        BossApproach = 8
    }

    /// <summary>
    /// Chunk entry/exit socket connection type (Re-make §23.3 / §23.4).
    /// Compatible sockets must share geometrically compatible floor surfaces.
    /// </summary>
    public enum ChunkSocketType
    {
        None = 0,
        Straight = 1,
        Wide = 2,
        Narrow = 3,
        Bridge = 4,
        BossGate = 5
    }

    /// <summary>
    /// XP Gem visual classification by exact xpValue (Re-make §28.3). Append-only.
    /// </summary>
    public enum XpGemVisualTier
    {
        None = 0,
        /// <summary>xpValue 1–9 — Green.</summary>
        Green = 1,
        /// <summary>xpValue 10–49 — Blue.</summary>
        Blue = 2,
        /// <summary>xpValue 50+ — Gold.</summary>
        Gold = 3
    }

    /// <summary>
    /// Level-Up Draft action kinds supported by the draft UI (Re-make §27). Append-only.
    /// </summary>
    public enum LevelUpDraftActionKind
    {
        None = 0,
        SelectUpgrade = 1,
        Reroll = 2,
        Eliminate = 3,
        WeaponProgression = 4,
        JampiProgression = 5
    }
}
