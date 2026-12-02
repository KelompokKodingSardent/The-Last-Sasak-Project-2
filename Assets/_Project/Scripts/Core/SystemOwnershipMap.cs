using System;
using System.Collections.Generic;

namespace TheLastSasak.Core
{
    /// <summary>
    /// How a legacy type migrates to a v4.4 authority without creating a second owner (Re-make §46.3).
    /// Recorded by T-02; consuming tasks must follow the strategy — do not invent parallel managers.
    /// </summary>
    public enum OwnershipMigrationKind
    {
        /// <summary>Legacy type remains the authority (possibly thin refactors only).</summary>
        Keep = 0,

        /// <summary>
        /// Rename class + file while preserving the MonoBehaviour .meta GUID so prefab/scene refs survive.
        /// Prefer over creating a new component of the same duty.
        /// </summary>
        RenameInPlace = 1,

        /// <summary>
        /// Keep the legacy MonoBehaviour temporarily; it forwards to the new owner until callers are migrated.
        /// Strip the legacy type only after zero gameplay callers remain.
        /// </summary>
        AdapterWrap = 2,

        /// <summary>
        /// One legacy type owns multiple duties; extract into distinct authorities, then thin/remove the shell.
        /// </summary>
        SplitExtract = 3,

        /// <summary>
        /// New authority replaces a different architectural model; legacy bridges during P1 then is retired.
        /// </summary>
        ReplaceBridge = 4,

        /// <summary>No legacy equivalent — create the new owner in its owning tracker task.</summary>
        NewAuthority = 5
    }

    /// <summary>
    /// Single row of the modular ownership scaffold (Re-make §41.1–41.6). Immutable compile-time data.
    /// </summary>
    public readonly struct OwnershipEntry : IEquatable<OwnershipEntry>
    {
        public string LegacyTypeName { get; }
        public string TargetTypeName { get; }
        public OwnershipMigrationKind Kind { get; }
        public string TargetNamespace { get; }
        public string TrackerTaskId { get; }
        public string Notes { get; }

        public OwnershipEntry(
            string legacyTypeName,
            string targetTypeName,
            OwnershipMigrationKind kind,
            string targetNamespace,
            string trackerTaskId,
            string notes)
        {
            LegacyTypeName = legacyTypeName ?? string.Empty;
            TargetTypeName = targetTypeName ?? string.Empty;
            Kind = kind;
            TargetNamespace = targetNamespace ?? string.Empty;
            TrackerTaskId = trackerTaskId ?? string.Empty;
            Notes = notes ?? string.Empty;
        }

        public bool Equals(OwnershipEntry other)
        {
            return string.Equals(LegacyTypeName, other.LegacyTypeName, StringComparison.Ordinal)
                && string.Equals(TargetTypeName, other.TargetTypeName, StringComparison.Ordinal)
                && Kind == other.Kind
                && string.Equals(TargetNamespace, other.TargetNamespace, StringComparison.Ordinal)
                && string.Equals(TrackerTaskId, other.TrackerTaskId, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => obj is OwnershipEntry other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (LegacyTypeName != null ? LegacyTypeName.GetHashCode() : 0);
                hash = (hash * 397) ^ (TargetTypeName != null ? TargetTypeName.GetHashCode() : 0);
                hash = (hash * 397) ^ (int)Kind;
                hash = (hash * 397) ^ (TargetNamespace != null ? TargetNamespace.GetHashCode() : 0);
                hash = (hash * 397) ^ (TrackerTaskId != null ? TrackerTaskId.GetHashCode() : 0);
                return hash;
            }
        }

        public override string ToString()
        {
            string left = string.IsNullOrEmpty(LegacyTypeName) ? "(none)" : LegacyTypeName;
            return left + " → " + TargetTypeName + " [" + Kind + "] @" + TrackerTaskId;
        }
    }

    /// <summary>
    /// Duties that must never have two live owners (Re-make §46.3).
    /// </summary>
    public enum ExclusiveAuthorityDuty
    {
        PlayerMovement = 0,
        Damage = 1,
        GlobalTimeScale = 2,
        EnemySpawning = 3,
        ProjectileSpawning = 4,
        LootSpawning = 5,
        ActionTiming = 6
    }

    /// <summary>
    /// T-02 modular ownership scaffold: rename-vs-wrap decisions for remake cutovers.
    /// Does not instantiate managers — data + lookup only so P0 prefab references stay intact.
    /// </summary>
    public static class SystemOwnershipMap
    {
        public const string BibleVersion = "v4.4";
        public const string ScaffoldTaskId = "T-02";

        // --- Target type name constants (§41) ---
        public const string GameStateController = "GameStateController";
        public const string RunDirector = "RunDirector";
        public const string TimeScaleCoordinator = "TimeScaleCoordinator";
        public const string SaveService = "SaveService";
        public const string PlayerMotor = "PlayerMotor";
        public const string PlayerCombatController = "PlayerCombatController";
        public const string ParryDodgeController = "ParryDodgeController";
        public const string PlayerHealthComponent = "PlayerHealthComponent";
        public const string DamageResolver = "DamageResolver";
        public const string EnemyBrain = "EnemyBrain";
        public const string EnemyHealthPoise = "EnemyHealthPoise";
        public const string WaveDirector = "WaveDirector";
        public const string EncounterDirector = "EncounterDirector";
        public const string AttackTokenDirector = "AttackTokenDirector";
        public const string EnemySpawnBudget = "EnemySpawnBudget";
        public const string ChunkMapGenerator = "ChunkMapGenerator";
        public const string ChunkStreamingController = "ChunkStreamingController";
        public const string PoolManager = "PoolManager";
        public const string SpatialGrid2D = "SpatialGrid2D";
        public const string BuildDraftManager = "BuildDraftManager";
        public const string WeaponEvolutionResolver = "WeaponEvolutionResolver";
        public const string LootEconomyManager = "LootEconomyManager";
        public const string LoomMetaManager = "LoomMetaManager";
        public const string CameraFeedbackController = "CameraFeedbackController";
        public const string HitstopScheduler = "HitstopScheduler";
        public const string CinematicActionController = "CinematicActionController";
        public const string VFXController = "VFXController";
        public const string AudioDirector = "AudioDirector";
        public const string DialogueDirector = "DialogueDirector";

        // --- Legacy type name constants (T-02 explicit map) ---
        public const string LegacyGameManager = "GameManager";
        public const string LegacyTimeEffectController = "TimeEffectController";
        public const string LegacyCombatResolver = "CombatResolver";
        public const string LegacySaveSystem = "SaveSystem";
        public const string LegacyObjectPoolManager = "ObjectPoolManager";
        public const string LegacyCombatDirector = "CombatDirector";
        public const string LegacyEndlessWaveDirector = "EndlessWaveDirector";
        public const string LegacyRoomEncounterController = "RoomEncounterController";

        private static readonly OwnershipEntry[] Entries =
        {
            // §41.1 Core and Time — T-02 primary mappings
            new OwnershipEntry(
                LegacyGameManager,
                GameStateController,
                OwnershipMigrationKind.SplitExtract,
                "TheLastSasak.Core",
                "T-32",
                "Rename GameManager → GameStateController in-place (preserve .meta GUID). Extract run/seed/lifecycle into new RunDirector. Temporary facade OK only until callers move."),
            new OwnershipEntry(
                LegacyGameManager,
                RunDirector,
                OwnershipMigrationKind.SplitExtract,
                "TheLastSasak.Core",
                "T-32",
                "NEW RunDirector owns RunSeed, GeneratorVersion, begin/end run. GameStateController keeps pause/menu/scene state machine."),
            new OwnershipEntry(
                LegacyTimeEffectController,
                TimeScaleCoordinator,
                OwnershipMigrationKind.SplitExtract,
                "TheLastSasak.Core",
                "T-30",
                "NEW TimeScaleCoordinator is the sole Time.timeScale owner (Pause + Level-Up Draft). TimeEffectController becomes AdapterWrap then strips global hitstop."),
            new OwnershipEntry(
                LegacyTimeEffectController,
                HitstopScheduler,
                OwnershipMigrationKind.SplitExtract,
                "TheLastSasak.Combat",
                "T-31",
                "NEW HitstopScheduler is per-actor Animator/local slow only — must never drive combat via global Time.timeScale."),
            new OwnershipEntry(
                LegacySaveSystem,
                SaveService,
                OwnershipMigrationKind.RenameInPlace,
                "TheLastSasak.Systems.Save",
                "T-39",
                "Rename SaveSystem → SaveService keeping script GUID; harden versioned JSON / atomic write in same task."),

            // §41.2 Player / damage
            new OwnershipEntry(
                LegacyCombatResolver,
                DamageResolver,
                OwnershipMigrationKind.RenameInPlace,
                "TheLastSasak.Combat",
                "T-33",
                "Rename CombatResolver → DamageResolver preserving .meta GUID. CombatSystem becomes thin AdapterWrap if still referenced."),
            new OwnershipEntry(
                "PlayerMotor",
                PlayerMotor,
                OwnershipMigrationKind.Keep,
                "TheLastSasak.Player",
                "T-50",
                "Sole positional authority (CharacterController). Deprecate any parallel PlayerMovement authority."),
            new OwnershipEntry(
                "PlayerActionController",
                PlayerCombatController,
                OwnershipMigrationKind.SplitExtract,
                "TheLastSasak.Player",
                "T-52",
                "Merge PlayerActionController / AttackController / PlayerAttack into PlayerCombatController; prefer rename of primary MB + adapters for the rest."),
            new OwnershipEntry(
                "ParryController",
                ParryDodgeController,
                OwnershipMigrationKind.SplitExtract,
                "TheLastSasak.Player",
                "T-54",
                "Merge ParryController + DodgeController into ParryDodgeController; keep one Root component."),
            new OwnershipEntry(
                "Health",
                PlayerHealthComponent,
                OwnershipMigrationKind.AdapterWrap,
                "TheLastSasak.Player",
                "T-34",
                "Player path evolves to PlayerHealthComponent; shared Health may AdapterWrap until enemy split completes."),
            new OwnershipEntry(
                "Health",
                EnemyHealthPoise,
                OwnershipMigrationKind.ReplaceBridge,
                "TheLastSasak.Enemy",
                "T-35",
                "Enemy HP/Poise moves to EnemyHealthPoise; StaggerComponent AdapterWrap then merges."),

            // §41.3 World and AI
            new OwnershipEntry(
                "EnemyBrain",
                EnemyBrain,
                OwnershipMigrationKind.Keep,
                "TheLastSasak.Enemy",
                "T-70",
                "Keep EnemyBrain; refactor interrupt / token consumer contract."),
            new OwnershipEntry(
                LegacyCombatDirector,
                AttackTokenDirector,
                OwnershipMigrationKind.SplitExtract,
                "TheLastSasak.Enemy",
                "T-38",
                "Extract attack-token budget into NEW AttackTokenDirector. CombatDirector keeps spatial slots temporarily as AdapterWrap, then deprecate dual ownership."),
            new OwnershipEntry(
                LegacyEndlessWaveDirector,
                WaveDirector,
                OwnershipMigrationKind.RenameInPlace,
                "TheLastSasak.World",
                "T-73",
                "Rename EndlessWaveDirector → WaveDirector preserving GUID for EndlessArena. Wire EnemySpawnBudget (T-37) — WaveDirector must not be a second spawn cap owner."),
            new OwnershipEntry(
                LegacyRoomEncounterController,
                EncounterDirector,
                OwnershipMigrationKind.ReplaceBridge,
                "TheLastSasak.World",
                "T-73",
                "NEW EncounterDirector for chunk encounters. RoomEncounterController AdapterWrap/bridge during room→chunk migration, then retire."),
            new OwnershipEntry(
                string.Empty,
                EnemySpawnBudget,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.World",
                "T-37",
                "NEW central enemy spawn budget; WaveDirector/EncounterDirector consume it — never a parallel hard-cap owner."),

            // §41.4 Map and Spatial
            new OwnershipEntry(
                LegacyObjectPoolManager,
                PoolManager,
                OwnershipMigrationKind.RenameInPlace,
                "TheLastSasak.Systems.Pooling",
                "T-36",
                "Rename ObjectPoolManager → PoolManager (role clarify) preserving GUID; add SpawnGeneration + full IPoolable reset."),
            new OwnershipEntry(
                "RunMapGenerator",
                ChunkMapGenerator,
                OwnershipMigrationKind.ReplaceBridge,
                "TheLastSasak.World",
                "T-82",
                "Room graph → chunk pipeline; bridge RoomDefinitionSO during P1."),
            new OwnershipEntry(
                string.Empty,
                ChunkStreamingController,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.World",
                "T-83",
                "NEW streaming owner; must not delete scene Player/Camera/HUD/managers."),
            new OwnershipEntry(
                string.Empty,
                SpatialGrid2D,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.World",
                "T-40",
                "NEW runtime utility for anomaly chains, XP merge, spawn candidates."),

            // §41.5 Progression
            new OwnershipEntry(
                string.Empty,
                BuildDraftManager,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.Systems.Progression",
                "T-92",
                "NEW Level-Up Draft owner."),
            new OwnershipEntry(
                string.Empty,
                WeaponEvolutionResolver,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.Systems.Progression",
                "T-93",
                "NEW evolution resolution owner."),
            new OwnershipEntry(
                string.Empty,
                LootEconomyManager,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.Systems.Progression",
                "T-94",
                "NEW loot/stamp acquisition owner (max 3 slots). CurrencyWallet remains Dinar balance authority."),
            new OwnershipEntry(
                "PermanentUpgradeSystem",
                LoomMetaManager,
                OwnershipMigrationKind.AdapterWrap,
                "TheLastSasak.Systems.Progression",
                "T-96",
                "NEW LoomMetaManager owns Benang/Loom/unlocks/death reset; PermanentUpgradeSystem AdapterWrap (GUID kept) spends Benang."),

            // §41.6 Presentation
            new OwnershipEntry(
                "IsometricCameraShake",
                CameraFeedbackController,
                OwnershipMigrationKind.AdapterWrap,
                "TheLastSasak.Presentation",
                "T-81",
                "CameraFeedbackController becomes feedback owner; IsometricCameraShake remains consumer/adapter."),
            new OwnershipEntry(
                string.Empty,
                CinematicActionController,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.Presentation",
                "T-100",
                "NEW cinematic timeline owner (boss parry, etc.). Presentation must not become gameplay authority."),
            new OwnershipEntry(
                string.Empty,
                VFXController,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.Presentation",
                "T-101",
                "NEW VFX routing owner."),
            new OwnershipEntry(
                string.Empty,
                AudioDirector,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.Presentation",
                "T-102",
                "NEW audio concurrency owner (§2.5)."),
            new OwnershipEntry(
                string.Empty,
                DialogueDirector,
                OwnershipMigrationKind.NewAuthority,
                "TheLastSasak.Presentation",
                "T-103",
                "NEW dialogue owner."),
        };

        private static readonly string[] ExclusiveDutyOwners =
        {
            PlayerMotor,                 // PlayerMovement
            DamageResolver,              // Damage
            TimeScaleCoordinator,        // GlobalTimeScale
            EnemySpawnBudget,            // EnemySpawning (budget authority; directors consume)
            "ProjectileSpawnBudget",     // ProjectileSpawning (T-37)
            "LootSpawnBudget",           // LootSpawning (T-37)
            PlayerCombatController       // ActionTiming (combo/parry/dodge timelines; HitstopScheduler is presentation-only)
        };

        /// <summary>All scaffold rows (§41 + T-02 explicit legacy map).</summary>
        public static IReadOnlyList<OwnershipEntry> AllEntries => Entries;

        /// <summary>Entries whose legacy type name matches (ordinal). Empty legacy rows are skipped.</summary>
        public static int FindByLegacy(string legacyTypeName, OwnershipEntry[] buffer)
        {
            if (buffer == null)
                throw new ArgumentNullException(nameof(buffer));
            if (string.IsNullOrEmpty(legacyTypeName))
                return 0;

            int written = 0;
            for (int i = 0; i < Entries.Length; i++)
            {
                OwnershipEntry entry = Entries[i];
                if (!string.Equals(entry.LegacyTypeName, legacyTypeName, StringComparison.Ordinal))
                    continue;
                if (written >= buffer.Length)
                    break;
                buffer[written++] = entry;
            }

            return written;
        }

        /// <summary>First entry for a target type name, or false if unknown.</summary>
        public static bool TryGetByTarget(string targetTypeName, out OwnershipEntry entry)
        {
            entry = default;
            if (string.IsNullOrEmpty(targetTypeName))
                return false;

            for (int i = 0; i < Entries.Length; i++)
            {
                if (!string.Equals(Entries[i].TargetTypeName, targetTypeName, StringComparison.Ordinal))
                    continue;
                entry = Entries[i];
                return true;
            }

            return false;
        }

        /// <summary>Canonical owner type name for an exclusive duty (§46.3).</summary>
        public static string GetExclusiveOwner(ExclusiveAuthorityDuty duty)
        {
            int index = (int)duty;
            if (index < 0 || index >= ExclusiveDutyOwners.Length)
                return string.Empty;
            return ExclusiveDutyOwners[index];
        }

        /// <summary>
        /// True when <paramref name="candidateTypeName"/> would create a forbidden second owner
        /// for the given duty (same duty, different type than the canonical owner).
        /// </summary>
        public static bool WouldCreateDuplicateAuthority(ExclusiveAuthorityDuty duty, string candidateTypeName)
        {
            if (string.IsNullOrEmpty(candidateTypeName))
                return false;

            string owner = GetExclusiveOwner(duty);
            if (string.IsNullOrEmpty(owner))
                return false;

            return !string.Equals(owner, candidateTypeName, StringComparison.Ordinal);
        }

        /// <summary>
        /// Preferred cutover for a T-02-listed legacy MonoBehaviour during P0.
        /// Returns false for unknown / non-mapped names.
        /// </summary>
        public static bool TryGetPrimaryMigration(string legacyTypeName, out OwnershipMigrationKind kind, out string primaryTarget)
        {
            kind = OwnershipMigrationKind.Keep;
            primaryTarget = string.Empty;
            if (string.IsNullOrEmpty(legacyTypeName))
                return false;

            // Primary (first) target is the cutover named in the tracker bullet list.
            for (int i = 0; i < Entries.Length; i++)
            {
                if (!string.Equals(Entries[i].LegacyTypeName, legacyTypeName, StringComparison.Ordinal))
                    continue;
                kind = Entries[i].Kind;
                primaryTarget = Entries[i].TargetTypeName;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Whether a later task may safely rename the legacy MonoBehaviour file in place
        /// (preserve GUID) as the first step of its cutover.
        /// </summary>
        public static bool PreferRenameInPlace(string legacyTypeName)
        {
            if (!TryGetPrimaryMigration(legacyTypeName, out OwnershipMigrationKind kind, out _))
                return false;

            return kind == OwnershipMigrationKind.RenameInPlace
                || kind == OwnershipMigrationKind.SplitExtract;
        }
    }
}
