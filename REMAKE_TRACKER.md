# REMAKE TRACKER — The Last Sasak: Unknown Land
**Source of Truth:** `Re-make.md` (Master Design Bible v4.4)  
**Codebase Baseline:** `AUDIT_FOR_AI.txt` (2026-12-02) + live `Assets/_Project` inventory  
**Unity:** 6000.3.23f1 · Platform: Windows PC Single Player  
**Status:** ✅ **100% COMPLETE** (Phases 0–9 / T-00–T-128)  
**Document Purpose:** Ordered, dependency-based implementation checklist for the systematic remake. **No C# implementation in this document.**

---

## How To Use

- Check boxes only when the task’s Quality Gate criteria (Section 45) relevant to that feature pass.
- Prefer **refactor / rename / extend** existing scripts over parallel duplicate authorities (Section 46.3).
- `[NEW]` = create file. `[MODIFY]` = change existing. `[EDITOR]` = MenuItem / batch SO generation (never hand-create SO databases via MCP).
- Scene ownership: do **not** delete/recreate Player, Camera, HUD, Floor, or core managers at runtime (Section 2.4 / 46.2).
- Milestone mapping: **P0** = Combat Prototype (44.1), **P1** = Vertical Slice (44.2), **P2** = Demo Polish (44.3).

### Existing Architecture Snapshot (Pre-Remake)

| Area | Current Reality | Bible Target (Sec 41) |
|---|---|---|
| Core | `GameManager`, `GameState`, `SceneBootstrap`, `TimeEffectController` (global hitstop) | `GameStateController`, `RunDirector`, `TimeScaleCoordinator`, `SaveService` |
| Player | `PlayerMotor`, `PlayerActionController`, `AttackController`, `ParryController`, `DodgeController`, `Health` | `PlayerMotor`, `PlayerCombatController`, `ParryDodgeController`, `PlayerHealthComponent`, `DamageResolver` |
| Combat data | `AttackDefinitionSO` (absolute timing) | `AttackComboSO` (normalized ranges + categories) |
| Damage | `CombatResolver` + `CombatCalculator` + direct `Health` writes | Centralized `DamageResolver` + player damage queue + separate Poise |
| Enemies | `EnemyBrain`, `StaggerComponent`, `CombatDirector`, `EndlessWaveDirector` | `EnemyBrain`, `EnemyHealthPoise`, `AttackTokenDirector`, `WaveDirector`, `EncounterDirector`, spawn budgets |
| World | Room graph (`RoomDefinitionSO`, `RunMapGenerator`, `RoomEncounterController`) | Chunk pipeline (`ChunkMetadata`, `ChunkMapGenerator`, `ChunkStreamingController`, hierarchical seeds) |
| Progression | `ExperienceSystem`, `CurrencyWallet`, `PermanentUpgradeSystem`, inventory/equipment UI | Level-Up Draft, Jampi/Stamps, Evolution, Dinar budgets, Greed Bell, Loom meta |
| Presentation | Global `TimeEffectController` hitstop, `IsometricCameraShake` | Per-actor `HitstopScheduler`, `CameraFeedbackController`, `CinematicActionController` |
| Scenes | `EndlessArena.unity`, `MainMenu.unity` | Combat arena (P0) → 3-zone Level 1 slice (P1) + Hub |

---

## Phase 0 — Remake Foundations & Non-Negotiable Laws
> Establish shared enums, ownership rules, and scene/prefab contracts before feature work.

### [x] T-00: Design-Law Compliance Audit (No Feature Code)
- **Spec Reference:** Section 2.1–2.5, Lines 157–268; Section 46.1–46.3, Lines 3041–3080; Section 47, Lines 3128–3151
- **Target Scripts:** Review only — `Assets/_Project/Scripts/Core/GameManager.cs`, `SceneBootstrap.cs`, `PlayerMotor.cs`, `CombatResolver.cs`, `Health.cs`, `EnemyBrain.cs`, `EnemyArchetypeBehaviour.cs`, `ObjectPoolManager.cs`
- **Dependencies:** None
- **Unity Editor Steps:** Document current Player/Camera/HUD/Manager ownership in `EndlessArena` and `Player` / `Player_Canonical` prefabs; list illegal body-contact damage paths if any. No code changes yet.
- **Done Notes:** Produced root `OWNERSHIP_MAP.md` (laws, migration dispositions, conventions, compile-safe rules). Scene ownership from `EndlessArenaBuilder` buckets; Player Root/Visual OK. No body-collider contact damage; 5 non-central TakeDamage bypasses flagged. `.cursorrules` now requires reading `OWNERSHIP_MAP.md` before C#.

### [x] T-01: Shared Enums & Combat Taxonomy Alignment
- **Spec Reference:** Section 6.2, Lines 490–508; Section 8.3–8.4, Lines 619–648; Section 16.2, Lines 1170–1205; Section 17.1, Lines 1234–1250; Section 23.3, Lines 1741–1770
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Data/GameDataEnums.cs`; `[NEW] Assets/_Project/Scripts/Data/CombatTaxonomy.cs` (AttackCategory, TelegraphClass, AnomalyElement, EnemyArchetype bible mapping, EncounterTag)
- **Dependencies:** T-00
- **Unity Editor Steps:** None (code-only enums). Ensure existing SO inspectors still deserialize after enum renames (use migration aliases if needed).
- **Done Notes:** Added `TheLastSasak.Data` taxonomy: `AttackCategory`, `AttackThreatClass`, `TelegraphClass`, `AnomalyElement`, `EnemyRosterArchetype` (bible Chaser/Charger/Ranged/EliteTank/Boss — name avoids clash with legacy `EnemyArchetype`), `EncounterTag`. Static `CombatTaxonomy` holds §16.2/§8.3 constants + mappers (`FromEnemyRole`, `FromEnemyTier`, `FromLegacyEnemyArchetype`/`Value`, `FromSpatialEnemyArchetype`/`Value`, `GetDefaultTelegraphClass`, `CanPerfectParry`/`CanNormalGuard`, `GetPetirBounceDamageMultiplier`, `IsCombatEncounter`). `GameDataEnums` kept append-safe explicit ints; docs clarify `TelegraphShapeType` ≠ `TelegraphClass`. Legacy global/`TheLastSasak.Enemy` archetypes untouched for SO/prefab serialization.

### [x] T-02: Modular Ownership Map Scaffold (Facades / Renames Plan)
- **Spec Reference:** Section 41.1–41.6, Lines 2612–2665; Section 46.3, Lines 3068–3080
- **Target Scripts:** Planning + thin wrappers only as needed later; map:
  - `GameManager` → `GameStateController` / `RunDirector` responsibilities
  - `TimeEffectController` → split into `TimeScaleCoordinator` + `HitstopScheduler`
  - `CombatResolver` → `DamageResolver`
  - `SaveSystem` → `SaveService`
  - `ObjectPoolManager` → `PoolManager` (name/role clarify)
  - `CombatDirector` → `AttackTokenDirector` (+ spatial duties)
  - `EndlessWaveDirector` / `RoomEncounterController` → `WaveDirector` / `EncounterDirector`
- **Dependencies:** T-00, T-01
- **Unity Editor Steps:** None yet. Record intended rename vs wrap decisions to avoid breaking prefab references mid-P0.
- **Done Notes:** Locked rename-vs-wrap matrix in `OWNERSHIP_MAP.md` §7 + compile-safe `TheLastSasak.Core.SystemOwnershipMap` (`Assets/_Project/Scripts/Core/SystemOwnershipMap.cs`). Types: `OwnershipMigrationKind` (Keep/RenameInPlace/AdapterWrap/SplitExtract/ReplaceBridge/NewAuthority), `OwnershipEntry`, `ExclusiveAuthorityDuty`, static `SystemOwnershipMap` with target/legacy name constants, `AllEntries`, `FindByLegacy`, `TryGetByTarget`, `GetExclusiveOwner`, `WouldCreateDuplicateAuthority`, `TryGetPrimaryMigration`, `PreferRenameInPlace`. Decisions: GameManager→SplitExtract (rename→GameStateController + NEW RunDirector @ T-32); TimeEffectController→SplitExtract/Adapter (NEW TimeScaleCoordinator @ T-30 + HitstopScheduler @ T-31); CombatResolver/SaveSystem/ObjectPoolManager/EndlessWaveDirector→RenameInPlace; CombatDirector→SplitExtract (NEW AttackTokenDirector @ T-38); RoomEncounterController→ReplaceBridge (EncounterDirector @ T-73). No parallel MonoBehaviours added this task. Thin wrappers deferred to owning tasks.

---

## Phase 1 — Core Data & ScriptableObjects ✅ COMPLETE
> All data contracts first. Generate `.asset` databases via Editor MenuItems only (workspace rule + Sec 46.4). **Status:** T-10–T-24 done.

### [x] T-10: AttackComboSO (Replace Absolute Timing Model)
- **Spec Reference:** Section 6.1–6.4, Lines 478–542; Section 46.4, Lines 3082–3098
- **Target Scripts:** `[NEW] Assets/_Project/ScriptableObjects/Combat/AttackComboSO.cs`; `[MODIFY] Assets/_Project/ScriptableObjects/Combat/AttackDefinitionSO.cs` (legacy bridge or deprecate); `[NEW] Assets/Editor/GenerateAttackComboDatabase.cs`
- **Dependencies:** T-01
- **Unity Editor Steps:** Run MenuItem to generate Keris Light×4, Heavy Finisher, Dodge Counter, Parry Counter, Cinematic Boss Parry AttackCombo assets under `Assets/_Project/Data/player/` (or `Data/Combat/Combos/`). Wire into weapon defs in T-12.
- **Done Notes:** Remake authority `TheLastSasak.Data.AttackComboSO` at `Assets/_Project/Scripts/Data/AttackComboSO.cs` (CreateAssetMenu `The Last Sasak/Combat/Attack Combo`). Fields: `attackID`, `attackCategory`, `totalActionDuration`, `startupRange`, `activeRange`, `comboTransitionRange`, `cancelToDashRange`, `cancelToParryRange`, `damageMultiplier`, `poiseMultiplier`, `lungeDistance`, `hitstopDuration`, `traumaAmount`. APIs: `EvaluateActionProgress`, `IsInStartup`/`IsHitboxActive`/`CanAcceptComboInput`/`CanCancelToDash`/`CanCancelToParry`, `BuildNormalizedPhases`, `ComputeLightCancelWindows` (§6.3 20% post-active), `ComputeHeavyCancelWindows` (dash after active; parry locked via empty range), `ApplyControlledCancelRules`, `ApplyDefaultMultipliersForCategory`, `EditorConfigure`, `OnValidate` invariants. `CombatTaxonomy` §6.3/§6.4 constants + `GetDefaultDamageMultiplier`/`GetDefaultPoiseMultiplier`. Legacy `AttackDefinitionSO` kept field-compatible (GUID intact) with bridge `RemakeCombo`, `GetNormalizedTimeline`, `CreateTransientComboSnapshot`, resolved feel accessors. Generator `GenerateAttackComboDatabase` MenuItem `The Last Sasak/Data/Generate Attack Combo Database` → `Assets/_Project/Data/Combat/Combos/` (`ATK-Keris_Light_01..04`, `ATK-Keris_Heavy_Finisher`, `ATK-Keris_Dodge_Counter`, `ATK-Keris_Parry_Counter`, `ATK-Keris_Cinematic_Boss_Parry`). Asset generation deferred to Editor MenuItem run.

### [x] T-11: EntityRuntimeToken + Attack Instance Identity Types
- **Spec Reference:** Section 7.1–7.2, Lines 558–592; Section 42.3, Lines 2695–2724
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Combat/EntityRuntimeToken.cs`; `[NEW] Assets/_Project/Scripts/Combat/AttackInstanceId.cs`; `[NEW] Assets/_Project/Scripts/Combat/AttackHitRegistry.cs`
- **Dependencies:** T-01
- **Unity Editor Steps:** None.
- **Done Notes:** Added `TheLastSasak.Combat` identity contracts: `EntityRuntimeToken` (`ActorId`, `SpawnGeneration`, `IsValid`, `CreateInitial`, `AdvanceSpawnGeneration`, dual-field `IEquatable` + operators; hash is lookup-only), `AttackInstanceId` (`Value`, `IsValid`, `Next` via `Interlocked`, `FromRaw`, `ResetAllocatorForTests`), `AttackHitRegistry` (`TryRegisterHit`, `HasAlreadyHit`, `GetHitCount`, `ClearAttack`, `ClearHitsForActor`, `ClearAll`, `ActiveAttackCount` — `HashSet<EntityRuntimeToken>` type-safe equality so recycled pool lifetimes cannot inherit hit history). No SO assets; legacy `HitboxController`/`EnemyAttackController` InstanceID hit sets untouched until T-58/T-36.

### [x] T-12: WeaponDefinitionSO — Vertical Slice Keris / Kujang
- **Spec Reference:** Section 13.1–13.4, Lines 935–1038; Section 25.1, Lines 1859–1871
- **Target Scripts:** `[MODIFY] Assets/_Project/ScriptableObjects/Items/Definitions/WeaponDefinitionSO.cs`; `[MODIFY] Assets/_Project/Scripts/Data/GameDataEnums.cs` (WeaponType); `[NEW] Assets/Editor/GenerateVerticalSliceWeapons.cs`
- **Dependencies:** T-10
- **Unity Editor Steps:** Regenerate/overwrite `WPN-001_Keris.asset` to Keris — Pusaka Sukarara stats; create `WPN-xxx_Kujang.asset`. Assign combo chains (Keris 5-hit + wind projectile; Kujang 3-hit + ground slam). Mark non-VS weapons deferred for P2+.
- **Done Notes:** Appended `WeaponType.Keris=6` / `Kujang=7` + new `WeaponFinisherKind` (`None`/`WindProjectile`/`GroundSlam`) in `GameDataEnums.cs` (append-only). Extended `TheLastSasak.Items.Definitions.WeaponDefinitionSO` (GUID intact): remake fields `basePoiseDamage`, `attackAngleDegrees`, `comboHitCount`, `totalComboDuration`, `remakeComboChain` (`AttackComboSO[]`), `finisherKind`, `finisherProjectileRange`, `finisherAoERadius`, `isVerticalSliceWeapon`, `deferredBeyondVerticalSlice`; legacy `comboChain`/`baseDamage`/`crit*`/`range`/`maxUpgradeLevel` preserved. §13 constants (`KerisBaseHpDamage=18`, poise12, crit15%/1.50×, range2.4, angle85°, hits5, duration1.65, wind4.5; `Kujang*` 34/32/10%/1.60×/3.1/180°/3/1.75/slam2.8) + `RemakeMaxWeaponLevel=7` (§25.1). Balance APIs: `ComputeTheoreticalComboDamage`, `ComputeTheoreticalDpsUninterrupted`, `ComputeExpectedCriticalFactor`, `ComputeExpectedTheoreticalDps`, `SumRemakeComboDurations`; editor writers `EditorConfigureRemakeVerticalSlice`, `EditorMarkDeferredBeyondVerticalSlice`, `SetRemakeComboChain`. `OnValidate` enforces VS chain/finisher/angle/DPS sheet invariants. New MenuItem `The Last Sasak/Data/Generate Vertical Slice Weapons` (`GenerateVerticalSliceWeapons`) writes/rescales Keris Light×4+Heavy to 1.65s, authors `ATK-Kujang_Light_01/02` + `ATK-Kujang_Heavy_GroundSlam` (1.75s), updates `WPN-001_Keris.asset`, creates `WPN-015_Kujang.asset`, marks other `Data/Weapons` entries `deferredBeyondVerticalSlice`.

### [x] T-13: Player Movement Config Baseline
- **Spec Reference:** Section 4.2–4.4, Lines 308–362; Section 5.1, Lines 412–430
- **Target Scripts:** `[MODIFY] Assets/_Project/ScriptableObjects/Player/PlayerMovementConfig.cs`; `[MODIFY] Assets/_Project/Data/player/Player Movement Config.asset`
- **Dependencies:** T-01
- **Unity Editor Steps:** Set Top Speed 7.5, Accel 0.05s, Decel 0.06s, Dash Distance 4.5 / Duration 0.28 / I-Frames 0.18 / Lockout 0.25 / Buffer 0.12. Gravity -9.81, Max Slope 45°, Jump disabled.
- **Done Notes:** Extended global `PlayerMovementConfig` (script GUID intact, CreateAssetMenu `The Last Sasak/Player/Movement Config`). Remake constants: `RemakeTopSpeedMetersPerSecond=7.5`, `RemakeAccelerationTimeSeconds=0.05`, `RemakeDecelerationTimeSeconds=0.06`, `RemakeGravityMetersPerSecondSquared=-9.81`, `RemakeMaxSlopeDegrees=45`, `RemakeJumpEnabled=false`, `RemakeDashDistanceMeters=4.5`, `RemakeDashDurationSeconds=0.28`, `RemakeDashIFramesSeconds=0.18`, `RemakeDashReuseLockoutSeconds=0.25`, `RemakeDashInputBufferSeconds=0.12` + TUNING defaults `DefaultGroundStickVelocity`/`DefaultStepOffsetMeters`/`DefaultSkinWidthMeters`/`DefaultMinMoveDistanceMeters`. New fields: `AccelerationTime`, `DecelerationTime`, `GroundStickVelocity`, `SkinWidth`, `MinMoveDistance`, `JumpEnabled`, `DashInputBuffer`. Legacy public fields kept for consumers (`MoveSpeed`, `Gravity`, `SlopeLimit`, `StepOffset`, `AutoJumpHeight`, `DodgeDistance`/`DodgeDuration`/`DodgeIFrame`/`DodgeCooldown`, combat multipliers). Remake aliases: `TopSpeed`, `DashDistance`, `DashDuration`, `DashIFrames`, `DashReuseLockout`. APIs: `ComputeAccelerationRate`/`ComputeDecelerationRate`/`ComputeDashSpeed`, `NormalizeMovementInput`/`NormalizePlanarMovementInput` (§4.3 mag≤1), `ApplyToCharacterController`, `ResolveGroundedVerticalVelocity`, `EditorApplyRemakeBaseline`, `CreateRuntime`, `OnValidate` (gravity&lt;0, Jump forced off, I-Frames≤Duration). MenuItem `The Last Sasak/Data/Generate Player Movement Config` (`GeneratePlayerMovementConfig`) + `SasakEditorPaths.PlayerData`. Asset `Player Movement Config.asset` written to remake baselines.

### [x] T-14: PlayerBaseStatsSO — HP / Grace Baseline
- **Spec Reference:** Section 11.5, Lines 822–828; Section 14.2, Lines 1054–1068
- **Target Scripts:** `[MODIFY] Assets/_Project/ScriptableObjects/Player/Stats/PlayerBaseStatsSO.cs`; `[MODIFY] Assets/_Project/Data/player/PlayerBaseStats_Default.asset`
- **Dependencies:** T-01
- **Unity Editor Steps:** Base Max HP = 100; post-hit grace 0.45s; env tick 0.75s. Align stamina fields with remake (Dash uses lockout, not stamina-as-primary — flag obsolete stamina combat gates for later cleanup).
- **Done Notes:** Extended `TheLastSasak.Player.Stats.PlayerBaseStatsSO` (script GUID intact, CreateAssetMenu `The Last Sasak/Player/Base Stats`). Remake constants: `RemakeBaseMaxHp=100`, `RemakePostHitDirectDamageGraceSeconds=0.45`, `RemakeEnvironmentalHazardTickIntervalSeconds=0.75`, `RemakeStaminaGatesCombatActions=false`, §14.2 cross-refs `RemakeChestMaximumHpAffixBonus=25` / `RemakeSameCategoryAffixStackCap=0.40`. New serialized fields: `postHitDirectDamageGrace`, `environmentalHazardTickInterval`, `staminaGatesCombatActions` (forced false in `OnValidate`). Legacy fields/accessors preserved (`maxHealth`/`MaxHealth`, `staminaRegen`/`StaminaRegen`, attack/defense/move). Remake aliases: `BaseMaxHp`, `PostHitDirectDamageGrace`, `EnvironmentalHazardTickInterval`, `IsStaminaCombatGateDisabled`. APIs: `IsPostHitDirectDamageGraceActive`, `CanAcceptDirectDamage`, `CanApplyEnvironmentalHazardTick`, `ComputeBaselineMaxHealthWithChestAffix`, `ClampSameCategoryAffixBonus`, `PopulateDictionary`, `EditorApplyRemakeBaseline`, `CreateRuntime`. MenuItem `The Last Sasak/Data/Generate Player Base Stats` (`GeneratePlayerBaseStats`) → `Assets/_Project/Data/player/PlayerBaseStats_Default.asset`. Asset written to remake baselines.

### [x] T-15: ArmorDefinitionSO — Four Slots + Affix Caps
- **Spec Reference:** Section 14.1–14.3, Lines 1043–1076
- **Target Scripts:** `[MODIFY] Assets/_Project/ScriptableObjects/Items/Definitions/ArmorDefinitionSO.cs`; `[MODIFY] Assets/_Project/ScriptableObjects/Items/Equipment/PlayerEquipmentState.cs`; `[NEW] Assets/Editor/GenerateArmorAffixDatabase.cs`
- **Dependencies:** T-01
- **Unity Editor Steps:** Ensure Head/Chest/Thigh/Legs slots; regenerate baseline affixes (+12% Crit / +25 HP / -15% Dash Lockout / +12% Move). Cap same-category stack +40%. Hub-only equip ownership note in SO docs.
- **Done Notes:** Appended `ArmorSlot` (None/Head/Chest/Thigh/Legs) + `ArmorAffixCategory` (None/CriticalChance/MaximumHp/DashLockoutReduction/MovementSpeed) in `GameDataEnums.cs`; appended `StatType.CriticalChance=8` / `DashLockoutReduction=9`. Extended `ArmorDefinitionSO` (GUID intact, CreateAssetMenu `The Last Sasak/Items/Armor Definition`): remake fields `armorSlot`, `mainAffixCategory`, `mainAffixValue`, `isVerticalSliceBaseline`, `hubOnlyEquipOwnership` (forced true §14.3), `deferredBeyondVerticalSlice`; constants `RemakeHeadCriticalChanceBonus=0.12`, `RemakeChestMaximumHpBonus=25`, `RemakeThighDashLockoutReduction=-0.15`, `RemakeLegsMovementSpeedBonus=0.12`, `RemakeSameCategoryAffixStackCap=0.40`, `RemakeHubOnlyEquipOwnership`; APIs `GetCanonicalAffixCategory`/`GetCanonicalBaselineAffixValue`/`IsCanonicalSlotAffixPair`, `ClampSameCategoryAffixBonus`, `TryBuildMainAffixModifier`, `ApplyDashLockoutReduction`, `ComputeMaxHealthWithThisAffix`, `EditorConfigureRemakeBaselineSlot`/`EditorConfigureMainAffix`/`EditorMarkDeferredBeyondVerticalSlice`, `RebuildStatModifiers`, `OnValidate` invariants. Extended `PlayerEquipmentState`: remake slots `headArmor`/`chestArmor`/`thighArmor`/`legsArmor` + legacy `equippedArmor` preserved; APIs `TrySetArmorSlot`/`SetArmorSlot`/`GetArmor`/`EnumerateEquippedArmorPieces`/`CollectArmorStatModifiers`, `ComputeCappedSameCategoryFractionalBonus`, `SumFlatMaximumHpAffix`, `ComputeEffectiveDashLockoutSeconds`, `ComputeMovementSpeedAffixFactor`, `ComputeCriticalChanceAffixBonus`, `ComputeMaxHealthWithArmorAffixes`, `WouldDuplicateAffixCategory`, `ClampSignedFractionalBonus`. New `Assets/Editor/GenerateArmorAffixDatabase.cs` MenuItem `The Last Sasak/Data/Generate Armor Affix Database` → `Data/Armors/Baseline/ARM-VS_*` (Head/Chest/Thigh/Legs); marks unslotted legacy ARM catalog `deferredBeyondVerticalSlice`.

### [x] T-16: ArtifactDefinitionSO — Gendang Beleq & Perisai Sasak
- **Spec Reference:** Section 15.1–15.5, Lines 1081–1151; Section 11.7, Lines 850–869
- **Target Scripts:** `[MODIFY] Assets/_Project/ScriptableObjects/Items/Definitions/ArtifactDefinitionSO.cs`; `[MODIFY] Assets/_Project/ScriptableObjects/Items/GameplayArtifactSO.cs` (merge/deprecate); `[NEW] Assets/Editor/GenerateVerticalSliceArtifacts.cs`
- **Dependencies:** T-01, T-14
- **Unity Editor Steps:** Generate ART assets: Gendang Beleq (14s CD, 5.5m, 45 dmg, 2.5s stop / 90 elite poise) and Perisai Sasak (18s CD, 35 Shield HP, 4.0s). Deprecate unrelated ART-001… catalog for VS scope.
- **Done Notes:** Appended `ActiveArtifactKind` (None/GendangBeleq/PerisaiSasak), `ArtifactActivationContext`, `ArtifactActivationGate` in `GameDataEnums.cs`. Extended `ArtifactDefinitionSO` (GUID intact): remake constants for §15.2 Gendang (CD14/R5.5/Dmg45/Stop2.5/Poise90/no free Boss Stun) + §15.3/§11.7 Perisai (CD18/Shield35/Dur4; no invuln/no status clear/unused expires); fields `activeKind`, AoE/Poise/Shield payload, `isVerticalSliceBaseline`, `deferredBeyondVerticalSlice`, `usesExplicitActivationState`; APIs input-slot helpers, `EvaluateActivationGate` (§15.5), Shield absorption, EditorConfigure VS. Deprecated `GameplayArtifactSO`/`ArtifactPlaystyleType` (`[Obsolete]` → ArtifactDefinitionSO). New `GenerateVerticalSliceArtifacts` MenuItem → `Data/Artifacts/Baseline/ART-VS_*`; marks legacy ART catalog deferred.

### [x] T-17: Anomaly / Disorder Data Definitions
- **Spec Reference:** Section 16.1–16.3, Lines 1157–1226; Section 11.3, Lines 789–799
- **Target Scripts:** `[NEW] Assets/_Project/ScriptableObjects/Combat/AnomalyDefinitionSO.cs`; `[NEW] Assets/_Project/ScriptableObjects/Combat/DisorderDefinitionSO.cs`; `[NEW] Assets/Editor/GenerateAnomalyDatabase.cs`
- **Dependencies:** T-01
- **Unity Editor Steps:** Generate Bara / Petir / Belerang / Tirta Suci definitions + Disorder radius 3.0m baseline + lockout 3.0s.
- **Done Notes:** Extended `CombatTaxonomy` with Mark/Disorder shared constants (max1 Mark, dur5s, lockout3s, radius3m, no mark-spread) + Tirta R_target 1.15/1.00. Appended `DisorderResolutionStep` (§16.3 8-step lock) in `GameDataEnums`. New `AnomalyDefinitionSO` (Bara DoT / Petir chain+TickScheduler / Belerang +35% poise no ArmorBreak / Tirta +15% vs Wisha Karat + Disorder heal 3/2s) + helpers. New `DisorderDefinitionSO` + `DisorderElementPairScaling` (radius/lockout/pair damage, consume-both, no recursive Marks, canonical order). New `GenerateAnomalyDatabase` MenuItem → `Data/Combat/Anomalies/ANM-VS_*` + `Disorder_VS_Baseline`.

### [x] T-18: JampiDefinitionSO + StampDefinitionSO Catalogs
- **Spec Reference:** Section 25.2–25.3, Lines 1873–1915; Section 26.1–26.3, Lines 1921–1965; Section 46.4, Lines 3082–3098
- **Target Scripts:** `[NEW] Assets/_Project/ScriptableObjects/Progression/JampiDefinitionSO.cs`; `[NEW] Assets/_Project/ScriptableObjects/Progression/StampDefinitionSO.cs`; `[NEW] Assets/_Project/ScriptableObjects/Progression/WeaponEvolutionDefinitionSO.cs`; `[NEW] Assets/Editor/GenerateJampiStampEvolutionDatabase.cs`
- **Dependencies:** T-12
- **Unity Editor Steps:** Batch-generate Level 1–5 Jampi (incl. Angin Rinjani, Bara Tambora), Stamps (Pembelah, Penghancur), Evolutions (Keris Nagasasra Badai, Kujang Kawah Merah).
- **Done Notes:** Appended `JampiDesignCategory`, `StampEffectKind`, `WeaponEvolutionEffectKind`, `EvolutionAltarSite` enums. New `JampiDefinitionSO` (§25.2 catalog: id/name/rarity/maxLv5/effects/stats/compatible weapons/evolution/draft weight + Lv1–5 rows). New `StampDefinitionSO` (max 3 slots; Pembelah wind projectile; Penghancur +50% Poise; Elite/Traveling Altar flags). New `WeaponEvolutionDefinitionSO` (req weapon Lv7 + Jampi; Nagasasra Badai / Kawah Merah effects; §26.3 Guaranteed Jampi Draft at Relic Altar ZII / Relic Forge ZIII). New `GenerateJampiStampEvolutionDatabase` MenuItem → `Data/Progression/{Jampi,Stamps,Evolutions}` VS assets (5 Jampi incl. Angin/Bara, 2 Stamps, 2 Evolutions).

### [x] T-19: EnemyDefinitionSO — Level 1 Roster Retarget
- **Spec Reference:** Section 20.0–20.4, Lines 1422–1478; Section 17.1, Lines 1234–1250
- **Target Scripts:** `[MODIFY] Assets/_Project/ScriptableObjects/Enemy/EnemyDefinitionSO.cs`; `[MODIFY] Assets/_Project/ScriptableObjects/Enemy/EnemyAttackPatternSO.cs`; `[NEW] Assets/Editor/GenerateLevel1EnemyRoster.cs`
- **Dependencies:** T-01, T-10
- **Unity Editor Steps:** Regenerate/align:
  - Acid Komodo Hatchling (Chaser, HP45, Dmg8, XP10, Dinar1)
  - Saw-Backed Babirusa (Charger, HP75, Dmg14, XP18, Dinar2)
  - Concrete Orangutan (Ranged, HP60, Dmg10, XP15, Dinar2)
  - Rust Bear Elite (HP260, Poise120, Dmg18, XP65, Dinar8)
  - Retire non-L1 enemies from VS spawn tables.
- **Done Notes:** Extended `CombatTaxonomy` with §20 sheet constants (Komodo/Babirusa/Orangutan/RustBear/Wanara). Extended `EnemyDefinitionSO` (GUID intact): `remakeRosterArchetype`, `maxPoise`, VS/deferred flags, hitstun-while-poise, `DinarReward`↔`SoulsReward`, `EditorConfigureRemakeLevel1Roster`. Extended `EnemyAttackPatternSO`: remake threat/telegraph class/shape, knockback, pillar stun 2.0s, reflectable projectile, `EditorConfigureRemakeLevel1Pattern`. New `GenerateLevel1EnemyRoster` MenuItem → `Data/Enemies/Level1/ENM-VS_*` + patterns; aligns `BOS-100_Patih_Wanara` sheet stats; marks non-L1 enemies deferredBeyondVerticalSlice.

### [x] T-20: BossPatternSO — Patih Wanara Patterns
- **Spec Reference:** Section 21.1–21.6, Lines 1481–1647; Section 11.4, Lines 801–820
- **Target Scripts:** `[NEW] Assets/_Project/ScriptableObjects/Enemy/BossPatternSO.cs`; `[MODIFY] Assets/_Project/Data/Bosses/BOS-100_Patih_Wanara.asset`; `[NEW] Assets/Editor/GeneratePatihWanaraPatterns.cs`
- **Dependencies:** T-19, T-10
- **Unity Editor Steps:** Generate Ground Slam (Unparryable expanding ring), Triple Claw (parryable; Claw3 cinematic), Pillar Sweep (P2 Unparryable). Boss HP 1400; Phase2 threshold 50%.
- **Done Notes:** New `TheLastSasak.Enemy.BossPatternSO` + `BossPatternStrikeStep` (`The Last Sasak/Enemy/Boss Pattern`): kind/threat/telegraph/collision, phase+HP gates, expanding-ring collision math (§21.3), arc-sweep collision (§21.5), combo steps (§21.4 Claw3 cinematic). Enums `BossPatternKind`/`BossCollisionShape` + `TelegraphShapeType.Arc`. `CombatTaxonomy` Wanara §21/§11.4 constants. `EnemyDefinitionSO` remake boss pattern list + Phase2 threshold gate APIs (`WouldCrossPhase2Threshold`/`ClampDamageToPhase2Threshold`/`CollectEligibleBossPatterns`/`EditorConfigureRemakeBossPatterns`). MenuItem `The Last Sasak/Data/Generate Patih Wanara Patterns` → `Data/Bosses/Patterns/ATK-VS_Wanara_*` + wires `BOS-100` HP1400 / Phase2@50% / 90–150s; safe-warns if T-10 cinematic combo missing.

### [x] T-21: ChunkMetadata + Encounter Tags (Room → Chunk Migration Contract)
- **Spec Reference:** Section 23.1–23.6, Lines 1701–1804; Section 22.1–22.2, Lines 1654–1695
- **Target Scripts:** `[NEW] Assets/_Project/ScriptableObjects/World/ChunkMetadataSO.cs` (or extend `RoomDefinitionSO`); `[MODIFY] Assets/_Project/ScriptableObjects/Rooms/RoomDefinitionSO.cs`; `[MODIFY] Assets/_Project/ScriptableObjects/Rooms/EncounterCompositionSO.cs`; `[NEW] Assets/Editor/GenerateChunkMetadataLibrary.cs`
- **Dependencies:** T-01
- **Unity Editor Steps:** Create 8 chunk category metadata stubs (Open Courtyard, Narrow Ruins, Broken Bridge, Pillar Forest, River Crossing, Treasure Clearing, Hazard Arena, Boss Approach). Encounter tags: Combat/Exploration/Treasure/Hazard/Recovery/Elite/BossApproach.
- **Done Notes:** New `TheLastSasak.World.ChunkMetadataSO` (+ `ChunkZoneBounds`/`ChunkSpawnPointRef`) with full §23.3 field set, socket compatibility, §23.5 anti-repetition helpers. Enums `StoryZone`/`ChunkCategory`/`ChunkSocketType`. `CombatTaxonomy` chunk structure + `ChunkGeneratorVersion=1` + default tag map. `RoomDefinitionSO` remake chunk bridge (`RemakeChunkMetadata`/`ResolveRemakeEncounterTag`). `EncounterCompositionSO` remake `EncounterTag` + chunk filters. MenuItem `The Last Sasak/Data/Generate Chunk Metadata Library` → `Data/World/Chunks/CHK-VS_*` (8 categories + Recovery/Elite tag stubs); best-effort RoomDefinitionSO linking.

### [x] T-22: Economy / XP / Draft Config SOs
- **Spec Reference:** Section 28.1–28.4, Lines 1993–2080; Section 29.1–29.3, Lines 2086–2123; Section 30, Lines 2127–2151; Section 27, Lines 1969–1987
- **Target Scripts:** `[NEW] Assets/_Project/ScriptableObjects/Progression/XpProgressionConfigSO.cs`; `[NEW] Assets/_Project/ScriptableObjects/Progression/DinarEconomyConfigSO.cs`; `[NEW] Assets/_Project/ScriptableObjects/Progression/LevelUpDraftConfigSO.cs`; `[NEW] Assets/_Project/ScriptableObjects/World/GreedBellConfigSO.cs`; `[MODIFY] Assets/_Project/ScriptableObjects/Items/Definitions/CurrencyDefinitionSO.cs` (SoulsCoin → Dinar naming); `[NEW] Assets/Editor/GenerateProgressionEconomyConfigs.cs`
- **Dependencies:** T-01, T-18
- **Unity Editor Steps:** Generate configs: XP_next=50+(Lv×25); zone XP/Dinar budgets; vendor Stamp 60 / Heal 30; Greed Bell 30s / 2× pressure / XP120 / Dinar25; XP gem cap 150 / merge at 120.
- **Done Notes:** New `XpProgressionConfigSO` (§28.1 formula + cumulative table helpers, zone targets, gem visual tiers, hard cap 150 / merge@120). New `DinarEconomyConfigSO` (§29 zone budgets + Stamp60/Heal30 + guaranteed-vs-optional). New `LevelUpDraftConfigSO` (§27 capabilities + TimeScaleCoordinator pause). New `GreedBellConfigSO` (§30 30s/2×/cap50/XP120/Dinar25). `CurrencyDefinitionSO` remake Dinar naming (GUID intact). Enums `XpGemVisualTier`/`LevelUpDraftActionKind`. MenuItem `The Last Sasak/Data/Generate Progression Economy Configs` → `Data/Progression/Configs/CFG-VS_*` + renames `CUR-001`; safe-warns if T-18 Jampi/Stamp assets missing.

### [x] T-23: Pool Catalog Caps Alignment
- **Spec Reference:** Section 18.2–18.5, Lines 1303–1361; Section 42.1–42.2, Lines 2671–2693; Section 28.4, Lines 2068–2080
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Systems/Pooling/PoolCatalogSO.cs`; related pool assets under `Assets/_Project/Data/`
- **Dependencies:** T-01
- **Unity Editor Steps:** Configure catalog entries for Enemies 50 / Projectiles 100 (enemy 60 + player 40) / XP Gems 150. Prewarm sizes for peak stress test.
- **Done Notes:** Extended `PoolCatalogSO` (GUID intact): remake active hard-cap fields (Enemy50 / EnemyProj60 / PlayerProj40 / Total100 / XpGem150 / Hazard1), `PoolCategory` on entries, `GameplayActiveHardCap`, `poolManagerIsNotSpawnAuthority`, prewarm helpers, `EditorApplyRemakeCaps`/`EditorUpsertCategoryEntry`. New MenuItem `The Last Sasak/Data/Generate Pool Catalog Caps` → `Data/Systems/PoolCatalog_VS_Baseline.asset` (prefab refs deferred to T-121); safe-warns/cross-checks T-22 XP gem cap when present.

### [x] T-24: Hitstop / Camera Trauma / Telegraph Presentation Configs
- **Spec Reference:** Section 31.5, Lines 2218–2252; Section 32.1, Lines 2258–2284; Section 33.1–33.2, Lines 2302–2336; Section 8.4, Lines 629–648
- **Target Scripts:** `[MODIFY] Assets/_Project/ScriptableObjects/Combat/HitstopConfigSO.cs`; `[NEW] Assets/_Project/ScriptableObjects/Presentation/CameraTraumaConfigSO.cs`; `[NEW] Assets/_Project/ScriptableObjects/Presentation/TelegraphStyleConfigSO.cs`; `[NEW] Assets/Editor/GeneratePresentationConfigs.cs`
- **Dependencies:** T-01
- **Unity Editor Steps:** Generate trauma table, telegraph color/shape styles (Parryable #FF9900 star, Cinematic #FFD700 ring, Unparryable #FF2222 geometry), hit flash durations.
- **Done Notes:** Extended `HitstopConfigSO` (GUID intact): Light 0.035s / Finisher 0.060s, max-remaining overlap policy, Animator.speed=1 pool reset, never drives global timeScale; legacy `Duration` kept. New `CameraTraumaConfigSO` (§31.5 event table, decay 0.15s, multi-target log bonus cap +0.08, cinematic zoom 12%). New `TelegraphStyleConfigSO` (§8.4/§33.1 Parryable #FF9900 star / Cinematic #FFD700 ring / Unparryable #FF2222 geometry + §33.2 HP flash 0.07s). MenuItem `The Last Sasak/Data/Generate Presentation Configs` → `Data/Combat/CFG-VS_Hitstop.asset` + `Data/Presentation/CFG-VS_*`.

---

## Phase 1 — COMPLETE
> All Phase 1 data contracts (T-10–T-24) authored. Next: Phase 2 Core Managers.

## Phase 2 — Core Managers & State Machines
> Central authorities before gameplay feature wiring. **COMPLETE** (T-30–T-40). **Next Task IDs:** T-50+ (Phase 3).

### [x] T-30: TimeScaleCoordinator (Sole Global TimeScale Owner)
- **Spec Reference:** Section 9.3, Lines 703–715; Section 32.2, Lines 2286–2296; Section 41.1, Lines 2616–2621
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Core/TimeScaleCoordinator.cs`; `[MODIFY] Assets/_Project/Scripts/Camera/TimeEffectController.cs` (remove global time ownership / redirect pause); `[MODIFY] Assets/_Project/Scripts/Core/GameManager.cs`
- **Dependencies:** T-02
- **Unity Editor Steps:** Add `TimeScaleCoordinator` to core managers in `EndlessArena` (and future Hub/Run scenes). Wire Pause + Level-Up Draft pause sources only.
- **Done Notes:** NEW `TheLastSasak.Core.TimeScaleCoordinator` + `TimeScalePauseSource` (PauseMenu / LevelUpDraft / ExplicitAuthorized). Public API: `RequestPause`, `ReleasePause`, `ReleaseAllPauses`, `EnsureGameplayRunning`, `SetAuthorizedGameplayScale`, `IsGloballyPaused`, static `Try*` helpers. Sole `Time.timeScale` writer. `TimeEffectController` → AdapterWrap (pause → coordinator; global hitstop stripped; `HitstopBridge` hook for T-31). `GameManager` run/hub/menu transitions call `TryEnsureGameplayRunning()` (no direct scale writes).

### [x] T-31: Per-Actor HitstopScheduler
- **Spec Reference:** Section 32.1, Lines 2258–2284; Section 42.3 step 5/11, Lines 2699–2721; Section 6.5, Lines 544–552
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Combat/HitstopScheduler.cs`; `[MODIFY] Assets/_Project/Scripts/Camera/TimeEffectController.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/CombatFeedbackRouter.cs`
- **Dependencies:** T-30, T-11, T-24
- **Unity Editor Steps:** Ensure pooled enemies reset Animator.speed=1 on despawn (pair with T-36). Remove default global 0.04 timeScale freeze as primary combat feel path.
- **Done Notes:** NEW `TheLastSasak.Combat.HitstopScheduler` — per-actor `Animator.speed` only (never `Time.timeScale`). API: `Play` / `PlayLight` / `PlayFinisher` / `PlayOnActors`, `ClearActor` / `NotifyReturnedToPool` / `ClearAll`, `IsActorInHitstop`. Constants: Light=0.035s, Finisher=0.060s. Overlap = max remaining duration. Keys by `EntityRuntimeToken.ActorId` or GameObject instance. Registers `TimeEffectController.HitstopBridge` for legacy Play*. `CombatFeedbackRouter` routes hit/parry hitstop to scheduler with target+instigator.

### [x] T-32: GameStateController + RunDirector Split
- **Spec Reference:** Section 41.1, Lines 2616–2621; Section 1.2, Lines 109–123; Section 40.1–40.2, Lines 2547–2572; Section 44.1–44.2, Lines 2802–2849
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Core/GameManager.cs` (or rename to GameStateController); `[NEW] Assets/_Project/Scripts/Core/RunDirector.cs`; `[MODIFY] Assets/_Project/Scripts/Core/GameState.cs`; `[MODIFY] Assets/_Project/Scripts/Core/SceneBootstrap.cs`
- **Dependencies:** T-30
- **Unity Editor Steps:** Scene manager references update; RunSeed / GeneratorVersion fields on RunDirector; keep scene-owned hierarchy.
- **Done Notes:** RenameInPlace `GameManager`→`GameStateController` (meta GUID `b34aa45c…` preserved). NEW `TheLastSasak.Core.RunDirector`: `RunSeed`, `GeneratorVersion` (default `CombatTaxonomy.ChunkGeneratorVersion`), `BeginRun`/`EndRun`/`NotifyRunSceneReady`, `Derive*Seed`/`MixSeed`, forced seed. `GameStateController` owns state machine + scene transitions; facade run APIs forward to RunDirector; `EnterLevelUpDraft`/`ExitLevelUpDraft`. `GameState` append `LevelUpDraft=7`. `SceneBootstrap` find/validate helpers (no spawn). Static `GameManager.Instance` → `GameStateController` bridge for legacy callers.

### [x] T-33: DamageResolver Centralization
- **Spec Reference:** Section 11.1–11.4, Lines 755–820; Section 12.1–12.2, Lines 875–903; Section 47 #6–#13, Lines 3135–3144
- **Target Scripts:** `[NEW or RENAME] Assets/_Project/Scripts/Combat/DamageResolver.cs` (from `CombatResolver.cs`); `[MODIFY] Assets/_Project/Scripts/Combat/CombatCalculator.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/DamageInfo.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/DamageResult.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/Health.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/HitboxController.cs`; `[MODIFY] Assets/_Project/Scripts/Weapon/Projectile.cs`; `[MODIFY] Assets/_Project/Scripts/Core/ArenaHazardZone.cs`
- **Dependencies:** T-11, T-01
- **Unity Editor Steps:** Verify no component still subtracts HP outside DamageResolver (grep + validator window).
- **Done Notes:** RenameInPlace `CombatResolver`→`DamageResolver` (GUID `66ea8698…`). Pipeline §11.1 via `CombatCalculator.ComputeFinalDamage` / `ComputeFinalPoiseDamage`; Tirta Suci R_target; target-state S (non-stacking); boss threshold clamp via `BossPhaseController.ClampDamageForPhaseThreshold`. `DamageInfo` gains A/Add/Crit/Poise/Tirta/Hazard/BossPhase fields; `DamageOutcome.PhaseGated`. `Health.TakeDamage` redirects unless `ResolvingDepth>0` or `AllowDirectTakeDamage`. `CombatSystem` AdapterWrap only (no direct HP). Funneled: Projectile, ArenaHazardZone, EnemyAttackController, TransientDamagePool AoE, TLSDebugMenu.

### [x] T-34: PlayerHealthComponent + Damage Queue + Shield
- **Spec Reference:** Section 11.5–11.7, Lines 822–869; Section 45.6, Lines 2954–2967
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Player/Health/PlayerHealthComponent.cs` (or evolve `Health.cs` + `InvulnerabilityHandler.cs`); `[MODIFY] Assets/_Project/Scripts/Player/Health/InvulnerabilityHandler.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Health/PlayerDeathHandler.cs`; `[NEW] Assets/_Project/Scripts/Player/Health/PlayerShieldRuntime.cs`
- **Dependencies:** T-33, T-14, T-16
- **Unity Editor Steps:** Attach PlayerHealthComponent + Shield runtime on Player Root (not Visual). Configure grace 0.45s; env tick policy.
- **Done Notes:** NEW `TheLastSasak.Player.Health.PlayerHealthComponent` (IDamageable + IHealthStatReceiver) — serialized damage queue §11.6 (dead/source/Dash I-Frames/direct grace/Shield/env tick/AttackId window); grace 0.45s + env tick 0.75s from `PlayerBaseStatsSO`. NEW `PlayerShieldRuntime` — Activate/Absorb/Clear; Perisai Sasak 35HP/4s via `ArtifactDefinitionSO.ApplyShieldAbsorption`. `InvulnerabilityHandler` gains `InvulnerabilitySource` + `IsDashIFramesActive` (§5.4 env exception). `Health` AdapterWrap → forwards TakeDamage/stat APIs to player authority + `MirrorFromPlayerHealth`. `DamageResolver.ResolveDamageable` prefers PlayerHealthComponent. `DamageInfo.IgnoresShield`, `DamageResult.AbsorbedByShield`. `PlayerDeathHandler` binds player authority OnDied.

### [x] T-35: EnemyHealthPoise (Separate HP / Poise)
- **Spec Reference:** Section 12.1–12.3, Lines 875–928; Section 17.2–17.3, Lines 1252–1281
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Enemy/Combat/EnemyHealthPoise.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/Combat/StaggerComponent.cs` (migrate or wrap); `[MODIFY] Assets/_Project/Scripts/Combat/Health.cs`; `[MODIFY] Assets/_Project/ScriptableObjects/Combat/StaggerConfigSO.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/BossStaggerBar.cs`
- **Dependencies:** T-33, T-19
- **Unity Editor Steps:** Elite/Boss prefabs get visible Poise; ordinary enemies use internal HitReactionRecovery 0.45s (no Poise bar). Stun 3.0s; recovery delay 4.0s; 15 Poise/s.
- **Done Notes:** NEW `TheLastSasak.Enemy.Combat.EnemyHealthPoise` (IDamageable) — OrdinaryHitReaction (0.45s, no bar) vs EliteBossPoise; `ApplyPoiseDamage` independent of HP; Stun 3s (no poise reduction, 1.50x via `DamageTargetState.Stunned`); restore max Poise on stun end; partial recovery delay 4s @ 15/s. `ConfigureFromDefinition(EnemyDefinitionSO)`. `StaggerComponent` AdapterWrap → `ApplyPoiseDamage` + `MirrorFromEnemyPoise` / `IsStaggerBroken`. `Health` ReplaceBridge forward + `MirrorFromEnemyHealth`. `StaggerConfigSO` remake constants. `BossStaggerBar.Bind(EnemyHealthPoise)` shows remaining Poise. `DamageResolver` prefers EnemyHealthPoise; poise writes + stunned detect + boss phase clamp overload.

### [x] T-36: PoolManager Reset Protocol + SpawnGeneration
- **Spec Reference:** Section 42.1–42.3, Lines 2671–2724; Section 7.2, Lines 566–592; Section 45.7, Lines 2969–2985
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Systems/Pooling/ObjectPoolManager.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Pooling/IPoolable.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Pooling/PooledObject.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Pooling/EnemyPool.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Pooling/ProjectilePool.cs`; `[MODIFY] Assets/_Project/Scripts/Core/EntityFactory.cs`; enemy/projectile `IPoolable` implementers
- **Dependencies:** T-11, T-23, T-35
- **Unity Editor Steps:** Prewarm pools on loading; validate EnemyPool / ProjectilePool / XP gem pool hard caps via budget systems (T-37), not pool maxSize alone.
- **Done Notes:** RenameInPlace `ObjectPoolManager`→`PoolManager` (meta GUID `6dfebf05…` preserved). Static `ObjectPoolManager` facade for legacy Instance/Get/Release. `PooledObject` owns `EntityRuntimeToken` (stable ActorId + AdvanceSpawnGeneration on rent); `IPoolSpawnIdentity`. §42.3 `ExecuteOnSpawnReset` / `ExecuteOnReturnReset`: HP/Poise, Animator.speed=1, AttackToken release via CombatDirector, Trail clear, Hitbox BeginAttack(-1), collider toggle, `HitstopScheduler.NotifyReturnedToPool`, `AttackHitRegistry.ClearHitsForActor`. `EntityFactory.SpawnPooled`/`DespawnPooled`/`GetRuntimeToken`. EnemyPool/ProjectilePool route through PoolManager. Hard caps deferred to T-37 budgets.

### [x] T-37: Spawn Budget Directors (Enemy / Projectile / Loot)
- **Spec Reference:** Section 18.1–18.5, Lines 1287–1361; Section 42.1, Lines 2671–2685
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/World/Budgets/EnemySpawnBudget.cs`; `[NEW] Assets/_Project/Scripts/World/Budgets/ProjectileSpawnBudget.cs`; `[NEW] Assets/_Project/Scripts/World/Budgets/LootSpawnBudget.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/EnemySpawner.cs`; `[MODIFY] Assets/_Project/Scripts/World/EndlessWaveDirector.cs`; `[MODIFY] Assets/_Project/Scripts/World/Rooms/RoomEncounterController.cs`
- **Dependencies:** T-23, T-32
- **Unity Editor Steps:** Place budget components on scene managers. Enemy hard cap 50; hazards max 1 per combat area.
- **Done Notes:** NEW `TheLastSasak.World.Budgets.EnemySpawnBudget` (hard cap 50; `TryAuthorize`/`TryRegister`/`Release`; §18.5 hazard cap 1 via `TryAuthorizeHazard`). NEW `ProjectileSpawnBudget` (enemy 60 / player 40 / total 100; ownership `TransferOwnership` for Parry reflect; baseline life 4s). NEW `LootSpawnBudget` (XP gem 150 + Souls/Other). Wired: `EnemySpawner`, `EndlessWaveDirector`/`EndlessEnemyDeathRelay`, `RoomEncounterController`, `Projectile`/`ProjectilePool`, `ArenaHazardZone`, `EndlessPickup`. Fail-open when Instance null so scenes compile before wiring. PoolManager remains acquisition-only.

### [x] T-38: AttackTokenDirector
- **Spec Reference:** Section 18.3, Lines 1318–1330; Section 19.0–19.1, Lines 1364–1398; Section 45.4, Lines 2926–2939
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Enemy/AttackTokenDirector.cs` (evolve from `CombatDirector.cs` token portion); `[MODIFY] Assets/_Project/Scripts/Enemy/CombatDirector.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/AI/EnemyBrain.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/Combat/EnemyAttackController.cs`
- **Dependencies:** T-37
- **Unity Editor Steps:** Configure ordinary max 2 attackers / 0.35s grant interval; Elite/Boss: 1 elite + 1 minion. Wire into EndlessArena.
- **Done Notes:** NEW `TheLastSasak.Enemy.AttackTokenDirector` — sole §18.3 token owner. API: `TryRequestToken`/`ReleaseToken`/`HasToken`/`CanGrantNewToken`/`ReleaseAll` + static `TryRequest`/`TryRelease`/`TryHasToken` (fail-open). Caps: ordinary 2 / grant interval 0.35s / elite 1 / minion-during-elite 1 (`CombatTaxonomy.AttackToken*`). `CombatDirector` SplitExtract AdapterWrap — spatial slots only; `TryRequestAttackSlot`/`ReleaseAttackSlot` forward to token director (no dual token owner). `EnemyBrain` requests/releases via AttackTokenDirector; denied → Surround/Reposition. `PoolManager` OnSpawn/OnReturn releases via AttackTokenDirector. `EnemyAttackController` unchanged (uses CombatDirector.ActiveEnemies for empower only).

### [x] T-39: SaveService Versioned JSON Hardening
- **Spec Reference:** Section 40.2–40.4, Lines 2563–2606; Section 41.1, Lines 2616–2621
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Systems/Save/SaveSystem.cs` → SaveService; `[MODIFY] Assets/_Project/Scripts/Systems/Save/TLS_SaveData.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Save/SaveValidator.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Save/SaveVersionMigrator.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Save/EquipmentSaveData.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Save/InventorySaveData.cs`
- **Dependencies:** T-32
- **Unity Editor Steps:** Verify `.tmp` / `.bak` / main atomic write paths on disk. Extend save schema for Benang Takdir, Loom, unlocked weapons/armor, Memory Fragments, GeneratorVersion.
- **Done Notes:** RenameInPlace `SaveSystem`→`SaveService` (meta GUID `a5233613…` preserved; namespace `TheLastSasak.Systems.Save`). Static `SaveSystem` facade for legacy Instance/SaveNow. Atomic write: `.tmp` stage → `File.Replace` (+ `.bak`) / copy fallback; load tries main→bak→safe defaults (never wipe last valid). Schema v2: `PermanentUnlockSaveData` (BenangTakdir, unlocked weapons/armor/Memory Fragments, BossDialogueHistory), `LoomProgressionSaveData`, `RunMetadataSaveData.GeneratorVersion`/`LastCompletedRunSeed`, `CurrencySaveData.Dinar`↔Souls, armor slot ids on `EquipmentSaveData`. API: `SaveGame`/`LoadGame`/`ApplyDeathPersistenceReset`/`SetBenangTakdir`/`TryUnlock*`/`TryRecordBossDialogue`. Migrator V1→V2; validator CurrentVersion=2.

### [x] T-40: SpatialGrid2D Utility
- **Spec Reference:** Section 41.4, Lines 2640–2645; Section 16.2 Petir, Lines 1180–1188; Section 28.4, Lines 2068–2080
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/World/Spatial/SpatialGrid2D.cs`
- **Dependencies:** T-02
- **Unity Editor Steps:** None (runtime utility). Used by anomaly chain queries, XP gem merge, spawn candidate queries.
- **Done Notes:** NEW `TheLastSasak.World.Spatial.SpatialGrid2D` (+ `SpatialQueryHit`) — XZ uniform hash grid. API: `Insert`/`Update`/`Remove`/`Clear`/`Contains`/`TryGetPosition`, `QueryRadius`, `QueryRadiusSorted`, `QueryPetirChainTargets` (defaults `CombatTaxonomy.PetirSearchRadiusMeters`/`PetirMaxTargets`), `TryFindXpGemMergeTarget`, `TryFindNearest`, `QueryAnnulus` (spawn candidates), `ForEach`/`RebuildFrom`. Factories: `CreateForPetirChain` / `CreateForXpGemMerge`. Pure runtime utility (no MB / no Inspector wiring).

---

## Phase 2 — COMPLETE
> All Phase 2 core managers (T-30–T-40) authored. **Next Task IDs (Phase 3):** T-50, T-51, T-52, T-53, T-54, T-55, T-56, T-57, T-58, T-59, T-60, T-61, T-62, T-63, T-64.

## Phase 3 — COMPLETE
> All Phase 3 gameplay mechanics (T-50–T-64) authored.

## Phase 4 — COMPLETE
> All Phase 4 AI/NPC/Encounter/Boss tasks (T-70–T-78) authored. **Phase 5 COMPLETE (T-80–T-85).** **Next Task IDs (Phase 6):** T-90–T-96.

### [x] T-50: PlayerMotor — CharacterController Authority + Gravity Model
- **Spec Reference:** Section 4.1–4.4, Lines 292–362; Section 47 #7, Lines 3136–3137
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Player/Movement/PlayerMotor.cs`; `[MODIFY] Assets/_Project/Scripts/Player/PlayerMovement.cs` (deprecate parallel authority if present); `[MODIFY] Assets/_Project/ScriptableObjects/Player/PlayerMovementConfig.cs`
- **Dependencies:** T-13
- **Unity Editor Steps:** Player Root must own CharacterController; Visual child has no gameplay motor. Validate slope/step/skin width.
- **Done Notes:** `PlayerMotor` = sole `CharacterController.Move` owner (§4.1). Accel/decel via `Config.ComputeAccelerationRate/DecelerationRate` (0.05/0.06s); §4.3 input normalize; gravity as accel + `GroundStickVelocity`; `ApplyControllerSettings` → slope/step/skin/minMove; Jump/auto-jump removed. APIs: `PlanarVelocity`, `VerticalVelocity`, `IsDashing`, `LastCollisionFlags`, `AddDash`, `ApplyImpulse`, `CancelDash/Impulse`, `SetMovementEnabled`. `PlayerMovement` → Obsolete AdapterWrap (forwards `SetMovementState` only; no Move). Config docs note T-50 consumption. Wire: Root CC + Motor + MovementConfig asset; disable/remove Visual motors; SequenceManager may keep legacy `PlayerMovement` ref.

### [x] T-51: Facing / Aim Separation (Mouse Plane + Gamepad Assist)
- **Spec Reference:** Section 4.5–4.6, Lines 364–395; Section 36.1–36.2, Lines 2414–2446
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Player/Movement/PlayerFacingController.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Input/PlayerInputReader.cs`
- **Dependencies:** T-50
- **Unity Editor Steps:** Validate Input System actions map (Attack/Parry/Dash/Artifacts/Interact/Pause). Gamepad aim deadzone 0.15, soft assist cone 15°.
- **Done Notes:** Facing follows Aim (not Move) for strafe/backpedal (§4.5). Mouse aim = camera ray vs waist-height plane (0.8m). Gamepad: deadzone 0.15, soft assist 15° cone / Slerp blend; never pulls behind raw-aim hemisphere. APIs: `AimDirection`, `FacingDirection`, `MovementDirection`, `GetCameraRelativeMove`, `SnapToAimDirection`. `PlayerInputReader` remapped to §36 (Parry=East, Dash=South, Interact=North, Artifacts=LB/RB, Pause=Esc/Start); `PausePressed`, `HasGamepadAimInput`, `SetBufferDuration`. Wire: Root FacingController + InputReader; Enemy layer for assist overlap; Animator blend tree already uses local Motor velocity.

### [x] T-52: PlayerCombatController — Unified Action Timeline
- **Spec Reference:** Section 6.1–6.5, Lines 478–552; Section 10.1–10.2, Lines 721–749; Section 34.4, Lines 2362–2374; Section 41.2, Lines 2623–2629
- **Target Scripts:** `[NEW or RENAME] Assets/_Project/Scripts/Player/Combat/PlayerCombatController.cs` (consolidate `PlayerActionController.cs`, `AttackController.cs`, `PlayerAttack.cs`); `[MODIFY] Assets/_Project/Scripts/Combat/ProceduralWeaponAnimator.cs`; `[MODIFY] Assets/_Project/Scripts/Player/PlayerAnimationController.cs`
- **Dependencies:** T-10, T-50, T-51, T-31
- **Unity Editor Steps:** Rebind Player prefab component refs after consolidation. Animator becomes visual-only; no Animation Events as sole damage authority.
- **Done Notes:** NEW `PlayerCombatController` = sole action timeline (§6.1). Normalized `AttackComboSO` progress (legacy `AttackDefinitionSO.GetNormalizedTimeline` bridge); cancels via combo dash/parry ranges (§6.3); damage via `DamageResolver` + weapon BaseDamage×mul; hitstop via `HitstopScheduler`; `AttackInstanceId.Next`; local time scale §6.5. APIs: `TryAttack`, `CancelAttack`, `CanEnter`, `SetState`, `ActionProgress`, `CurrentCombo`, `SetLocalActionTimeScale`, `BindLegacyAttackWiring`. `PlayerActionController`/`AttackController`/`PlayerAttack` → Obsolete AdapterWrap (GUID intact; auto-Add combat). `ProceduralWeaponAnimator.PlayAttack(category,duration)` + `ResetToRest`. `PlayerAnimationController` reads combat step/`AttackProgress` (visual-only). Wire: add `PlayerCombatController` on Player Root; assign AttackPoint/TargetMask/fallback combos; keep legacy AttackController fields for now.

### [x] T-53: Input Buffer + Action Priority Gate
- **Spec Reference:** Section 10.1–10.2, Lines 721–749; Section 15.5, Lines 1129–1151; Section 45.1, Lines 2885–2897
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Player/Input/PlayerInputBuffer.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Combat/PlayerCombatController.cs` (or `PlayerActionController.cs`); `[MODIFY] Assets/_Project/Scripts/Player/Input/PlayerInputReader.cs`
- **Dependencies:** T-52
- **Unity Editor Steps:** None beyond prefab wiring of buffer component on Player Root.
- **Done Notes:** NEW `PlayerInputBuffer` + `PlayerBufferedAction` — single-slot, 0.15s expiry, clear on death/knockdown/hit-reaction/cinematic/scene unload; higher priority invalidates lower (`GetPriorityRank` / `TryBuffer` / `ResolveFrameAction`). `PlayerInputReader` auto-adds buffer, pushes Attack/Parry/Dash/Artifact, keeps legacy `BufferedActionType` API. `PlayerCombatController` executes ≤1 action/frame via priority gate; §15.5 `CanActivateArtifact`; lock setters for hit-reaction/cinematic/counter; `ArtifactController.TryRequestActivation` + `OnActivationRequested` (T-61 resolves effects). Wire: add `PlayerInputBuffer` on Player Root (auto-added at runtime if missing).

### [x] T-54: ParryDodgeController — Parry Timeline
- **Spec Reference:** Section 8.1–8.5, Lines 597–659; Section 45.2, Lines 2899–2911
- **Target Scripts:** `[NEW or MERGE] Assets/_Project/Scripts/Player/Combat/ParryDodgeController.cs` (from `ParryController.cs` + `DodgeController.cs`); `[MODIFY] Assets/_Project/Scripts/Combat/ParryResolver.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/ParryWindow.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/Interfaces/IParryable.cs`
- **Dependencies:** T-52, T-53, T-24
- **Unity Editor Steps:** Configure Startup 0.03 / Perfect 0.12 / Guard 0.13 / Whiff 0.28 / CounterOpp 0.40. One activation = one attack.
- **Done Notes:** NEW `ParryDodgeController` = Parry timeline + dash host (§8.1–8.5). Phases via `ParryWindow` (Startup/Perfect/Guard/Whiff); one activation = one hit; Unparryable/Env = Bypass (no consume). APIs: `TryParry`, `TryDodge`, `EvaluateIncoming`, `NotifyIncomingResolved`, `OpenCounterOpportunity`/`ClearCounterOpportunity`, `OnCinematicBossParrySuccess`. `ParryResolver.Resolve` → `ParryResolveResult` (Perfect/Guard/Bypass); `DamageResolver` Perfect = zero dmg + reflect/poise, Guard = 70% reduction (projectile destroy). `IParryable.OnParried(kind)`. `ParryController`/`DodgeController` → Obsolete AdapterWrap (GUID intact). Taxonomy: §8.2 timings + `CounterOpportunityKind` + `InferThreatClass`. `DamageInfo.ThreatClass`/`IsCinematicBossAttack`. Wire: add `ParryDodgeController` + `ParryWindow` on Player Root; keep legacy Parry/Dodge components.

### [x] T-55: Dash via PlayerMotor + Perfect Dodge Validation
- **Spec Reference:** Section 5.1–5.4, Lines 412–473; Section 45.3, Lines 2913–2924
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Player/Combat/DodgeController.cs` / `ParryDodgeController.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Movement/PlayerMotor.cs`; `[NEW] Assets/_Project/Scripts/Player/Combat/PerfectDodgeValidator.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Health/InvulnerabilityHandler.cs`
- **Dependencies:** T-50, T-54, T-34
- **Unity Editor Steps:** Capsule collision dash stop against walls; empty-space dash must NOT grant Perfect Dodge. Env hazards ignore I-frame after exit policy.
- **Done Notes:** `ParryDodgeController.TryDodge` uses §5.1 DashDistance/Duration/I-Frames/Lockout via Motor `AddDash` only. NEW `PerfectDodgeValidator` snapshots pre-Dash hurtbox; awards `CounterOpportunityKind.PerfectDodge` only when active attack/projectile would intersect that capsule (empty-space never awards). `PlayerMotor` cancels dash on `CollisionFlags.Sides`. `InvulnerabilityHandler.BlocksDirectDamage` — env ignores Dash I-Frames (§5.4). `PlayerHealthComponent` notifies validator on I-frame negate. `EnemyAttackController.WouldIntersectHurtbox` + `CurrentAttackId`. Wire: add `PerfectDodgeValidator` on Player Root (auto-added on dash if missing).

### [x] T-56: Counter Opportunity Execution (Parry / Dodge / Cinematic)
- **Spec Reference:** Section 5.3, Lines 450–464; Section 8.5, Lines 650–658; Section 6.4, Lines 526–542; Section 9.1, Lines 664–678
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Player/Combat/CounterOpportunityController.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Combat/PlayerCombatController.cs`; AttackComboSO assets for counters
- **Dependencies:** T-54, T-55, T-10
- **Unity Editor Steps:** HUD indicator hook (Phase 5). Manual Attack required; multipliers 1.50 / 1.60 / 2.20.
- **Done Notes:** NEW `CounterOpportunityController` — listens to `ParryDodgeController` opportunity events; `TryExecuteCounter` requires manual Attack; resolves Dodge/Parry/Cinematic combos (1.50/1.60/2.20 via taxonomy). Runtime fallback `AttackComboSO`s if Inspector SOs unset. Cinematic counter grants 0.25s `AuthorizedOther` i-frames (§9.1). `PlayerCombatController.TryPlayCounterAttack` + priority gate prefers CounterOpportunity; `CanEnter(Attacking)` while opportunity live. APIs: `TryExecuteCounter`, `ResolveCombo`, `CreateRuntimeCounter`. Wire: add component on Player Root; optionally assign three counter AttackComboSO assets.

### [x] T-57: CinematicActionController (Localized Boss Parry)
- **Spec Reference:** Section 9.1–9.3, Lines 664–715; Section 41.6, Lines 2654–2661
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Presentation/CinematicActionController.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/CameraManager.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/IsometricCameraShake.cs`
- **Dependencies:** T-30, T-31, T-56, T-20
- **Unity Editor Steps:** Must NOT use global Time.timeScale. Local 0.25× for 0.18s real-time; camera zoom 12% unscaled; horde AI continues.
- **Done Notes:** NEW `TheLastSasak.Presentation.CinematicActionController` — local 0.25× on player+boss Animators + `PlayerCombatController.SetLocalActionTimeScale`; 0.18s via `unscaledDeltaTime`; never writes `Time.timeScale`. Locks cinematic input during presentation; freezes Counter Opportunity timer while `IsPlaying`. `CameraManager.PlayCinematicZoom` (12% ortho/follow distance, unscaled). `IsometricCameraShake.PlayCinematicParry`. Wired from `ParryDodgeController` cinematic Perfect Parry. Taxonomy §9.1 constants. Wire: add `CinematicActionController` under Managers (or auto-adds on first cinematic); assign CameraManager ref optional.

### [x] T-58: Attack Hit Registry Integration on Hitboxes / Projectiles
- **Spec Reference:** Section 7.1–7.2, Lines 558–592; Section 45.7, Lines 2969–2985
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Combat/HitboxController.cs`; `[MODIFY] Assets/_Project/Scripts/Weapon/Projectile.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Combat/MeleeSlashVfx.cs`; `[MODIFY] AttackHitRegistry.cs`
- **Dependencies:** T-11, T-33, T-36, T-52
- **Unity Editor Steps:** None beyond verifying hitbox colliders on weapon Visual children; logic on Root.
- **Done Notes:** `AttackHitRegistry.Shared` + `ResolveTargetToken`/`TryRegisterHit(Collider)`. `HitboxController` uses `AttackInstanceId` + token registry (non-pooled InstanceID fallback); APIs `BeginAttack`/`EndAttack`/`TryHit`/`TryApplyDamage` (id + int bridges). `Projectile` allocates/clears `AttackInstanceId`, pierce via `MaxDistinctTargets`/`DestroyOnHitCap`, trail clear on pool. `MeleeSlashVfx` `BeginSlash(step,AttackInstanceId)`, `EndSlash`/`ResetVisualState`, `IPoolable`. `PoolManager` defaults to Shared registry; return uses `EndAttack`. `PlayerCombatController`/`ProjectilePool` wired. Wire: Root `HitboxController`; TrailRenderer on Visual; PoolManager present.

### [x] T-59: Keris Combat Complete (5-Hit + Wind Projectile)
- **Spec Reference:** Section 13.1–13.2, Lines 935–963; Section 44.1, Lines 2802–2827; Section 45.1, Lines 2885–2897
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Player/Combat/PlayerCombatController.cs`; `[MODIFY] Assets/_Project/Scripts/Weapon/Projectile.cs`; `[MODIFY] Assets/_Project/Scripts/Weapon/EquipmentController.cs`; Keris AttackCombo assets; `[MODIFY] Assets/_Project/Prefabs/Combat/SpiritArrow.prefab` or new wind-wave prefab
- **Dependencies:** T-12, T-52, T-58, T-33
- **Unity Editor Steps:** Prefab wind projectile; assign to Keris 5th hit; TrailRenderer on weapon Visual.
- **Done Notes:** Keris 5-hit via `WeaponDefinitionSO.RemakeComboChain` (or runtime 1.65s fallback). Melee uses §13.1 range 2.4m / 85° cone + crit. Finisher `WeaponFinisherKind.WindProjectile` → `Projectile.LaunchWindWave` (4.5m pierce, dedicated `AttackInstanceId`). APIs: `NotifyEquipmentChanged`, `LaunchWindWave`, `ActiveWeaponIsKeris`. `EquipmentController` gates via `IWeaponSwitchGate`/`PlayerCombatController`. Wire: assign Keris SO + wind prefab/`ProjectilePool`; run MenuItem `Generate Vertical Slice Weapons`; TrailRenderer on weapon Visual.

### [x] T-60: Badik Micro-Lunge Rules (If Badik In Scope) / Lunge Authority
- **Spec Reference:** Section 4.7, Lines 397–406; Section 6.2 `lungeDistance`, Lines 490–508
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Player/Movement/PlayerMotor.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Combat/PlayerCombatController.cs`
- **Dependencies:** T-52, T-50
- **Unity Editor Steps:** Only enable on weapons that authorize lungeDistance; 45° / 2.2m front-only targeting.
- **Done Notes:** `PlayerMotor` sole lunge owner: `ApplyAuthorizedLunge`, `IsValidMicroLungeAimDirection`, constants 45°/2.2m (§4.7). `PlayerCombatController.ApplyAttackLunge` only when `AttackComboSO.lungeDistance>0` (or legacy bridge); `ResolveMicroLungeDirection` picks nearest front target, never behind. Appended `WeaponType.Badik=8`. Wire: set `lungeDistance` on Badik/authorized AttackComboSO; Enemy layer on TargetMask.

### [x] T-61: Active Artifact Runtime (Slots, Cooldown, Interrupts)
- **Spec Reference:** Section 15.1–15.5, Lines 1081–1151; Section 36.1–36.2, Lines 2414–2442
- **Target Scripts:** `[MODIFY] Assets/_Project/ScriptableObjects/Items/Artifact/ArtifactController.cs`; `[MODIFY] Assets/_Project/Scripts/Weapon/EquipmentController.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Input/PlayerInputReader.cs`
- **Dependencies:** T-16, T-53, T-34, T-33
- **Unity Editor Steps:** Keys 1/2 and LB/RB; two slots on Player; Gendang Beleq AoE + Perisai Sasak shield activation.
- **Done Notes:** `ArtifactController.TryRequestActivation` — §15.5 gate + per-slot cooldown (§15.1), `IsActivationInProgress`. Gendang: AoE via `DamageResolver` + ordinary `ApplyExternalStun` (no free Boss Stun) + Elite/Boss poise. Perisai: `PlayerShieldRuntime`/`PlayerHealthComponent.ActivateShield`. Events `OnActivationRequested`/`Completed`/`OnCooldownChanged`. Input already 1/2 + LB/RB (T-51). Combat cancels Light Attack on approved artifact transition. Wire: 2 starting ART-VS_* SOs; `PlayerShieldRuntime` on Root; Enemy mask.

### [x] T-62: Anomaly Mark Runtime + AnomalyTickScheduler + Disorder Order
- **Spec Reference:** Section 16.1–16.3, Lines 1157–1226; Section 11.3, Lines 789–799
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Combat/Anomaly/AnomalyMarkController.cs`; `[NEW] Assets/_Project/Scripts/Combat/Anomaly/AnomalyTickScheduler.cs`; `[NEW] Assets/_Project/Scripts/Combat/Anomaly/DisorderResolver.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/DamageResolver.cs`
- **Dependencies:** T-17, T-33, T-40, T-36
- **Unity Editor Steps:** None; ensure marks clear on pool reset (T-36).
- **Done Notes:** NEW `AnomalyMarkController` (max-1 Mark, refresh/consume, 3s Disorder Lockout, Belerang poise mod, Tirta query, IPoolable + `ClearOnPooledActor`). NEW `AnomalyTickScheduler` — Bara 6HP/s×4s non-stacking DoT; Petir chain via `SpatialGrid2D.QueryPetirChainTargets` + `AttackHitRegistry.Shared` (20%/bounce). NEW `DisorderResolver` — locked §16.3 order, Disorder AoE (3m, data pairs), Tirta heal 3HP/2s CD, no Mark spread. `DamageInfo.AnomalyElementToApply`/`SkipAnomalyMarkProcessing`. `DamageResolver` applies Tirta R_target + Belerang MarkPoise before HP, then `ProcessMarkApplication` after. `PoolManager` clears Marks/ticks on spawn+return. Wire: add `DisorderResolver`+`AnomalyTickScheduler` on managers; assign T-17 ANM-VS_* + Disorder_VS_Baseline; set `DamageInfo.AnomalyElementToApply` from Jampi/weapon callers.

### [x] T-63: Zero Body-Contact Damage Enforcement
- **Spec Reference:** Section 2.3, Lines 216–230; Section 45.4, Lines 2926–2939
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Enemy/AI/EnemyMovement.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/EnemyArchetypeBehaviour.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/Health.cs`; soft-separation steering components as needed
- **Dependencies:** T-33, T-34, T-50
- **Unity Editor Steps:** Remove/disable any OnCollision damage on enemy body colliders in Greybox enemy prefabs.
- **Done Notes:** `DamageInfo.IsBodyContactDamage` rejected by `DamageResolver`/`Health`/`PlayerHealthComponent`. `EnemyMovement.ApplyPlayerSoftSeparation` + `ApplySoftCrowdSeparation` (1.1m / 2.8 str); `EnemyBrain.ApplySpacing` uses soft crowd+player push. NEW `EnemyBodyContactGuard` (collision callbacks never write HP). `TransientDamagePool` = explicit env hazard via DamageResolver only (`AttackThreatClass.EnvironmentalHazard`). Wire: optional `EnemyBodyContactGuard` on enemy Roots; verify Greybox body colliders have no damage scripts.

### [x] T-64: Kujang Combat (P2 Priority — Track Early Data, Implement After P0)
- **Spec Reference:** Section 13.1–13.3, Lines 935–978; Section 44.3, Lines 2851–2865
- **Target Scripts:** Same combat stack as T-59; Kujang AttackComboSO + ground slam AoE prefab/VFX
- **Dependencies:** T-12, T-52, T-58, T-59 (stabilize Keris first)
- **Unity Editor Steps:** Ground slam radius 2.8m telegraph; assign Kujang weapon visual.
- **Done Notes:** `PlayerCombatController` — runtime Kujang 3-hit chain (1.75s); 180°/3.1m melee; finisher `ExecuteKujangGroundSlam` (2.8m full-circle AoE via OverlapSphere + `AttackHitRegistry`/`DamageResolver`, expanding-ring telegraph). `EquipmentController.ActiveWeaponIsKujang()`. Uses T-12 `WeaponFinisherKind.GroundSlam` + RemakeComboChain when assigned. Wire: equip `WPN-015_Kujang` (MenuItem Generate Vertical Slice Weapons); assign Kujang Visual under WeaponSocket; optional TrailRenderer on Visual.

---

## Phase 4 — AI, NPCs, Encounters & Boss — COMPLETE
> Threat budgets + readable patterns. All T-70–T-78 done.

### [x] T-70: EnemyBrain State Machine Alignment
- **Spec Reference:** Section 19.0–19.2, Lines 1364–1408; Section 17.1–17.2, Lines 1234–1270; Section 41.3, Lines 2631–2638
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Enemy/AI/EnemyBrain.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/States/EnemyState.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/AI/EnemyMovement.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/Combat/EnemyAttackController.cs`
- **Dependencies:** T-38, T-35, T-19
- **Unity Editor Steps:** Prefab Root holds NavMeshAgent + brain; Visual holds Animator only. Outer-ring decision tick 0.10s.
- **Done Notes:** Aligned §19.0 flow `Spawn → Approach → CombatPositioning → RequestToken → Telegraph → Windup → ActiveHitbox → Recovery` (serialized `EnemyBrainState` ordinals 0–9 frozen; appended `Spawn`/`HitReactionRecovery`). NEW `EnemyState` Remake labels + `EnemyStateMapping`. Token deny → Surround via `GetSurroundPoint`. Outer-ring decision tick `0.10s` (`OuterRingDecisionIntervalSeconds`) with per-frame move. Wired `EnemyHealthPoise` (HP ratio, ordinary 0.45s HitReactionRecovery, poise Staggered/OnStunEnded). `EnemyAttackController`: `BeginWindup`/`BeginActiveHitbox`/`ClearPendingAttackState`, `AttackInstanceId.Next`, damage via `DamageResolver`. APIs: `RemakeState`, `IsInAttackPipeline`, `IsOuterRing()`, `GetSurroundPoint`, `ContinueCurrentPath`. Wire: Root = NavMeshAgent+Brain+Movement+AttackController+EnemyHealthPoise; Visual = Animator only; AttackTokenDirector in scene.

### [x] T-71: Interrupt Cleanup Contract
- **Spec Reference:** Section 19.1, Lines 1382–1398; Section 45.7, Lines 2969–2985
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Enemy/Combat/EnemyAttackController.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/AI/EnemyBrain.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/HitboxController.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/TelegraphIndicator.cs`
- **Dependencies:** T-70, T-38, T-36
- **Unity Editor Steps:** None.
- **Done Notes:** §19.1 contract via `EnemyBrain.PerformInterruptCleanup(InterruptReason)` — disables hitbox, `AttackTokenDirector.TryRelease`, clears pending attack, wipes `AttackHitRegistry`/`HitboxController`, transitions Death/Stagger/HitReaction/Parried/Recovery. `EnemyAttackController.ExecuteInterruptCleanup` + OnDisable pool safety; melee hits claim via HitboxController/`AttackHitRegistry` (no duplicate damage); released projectiles continue. `HitboxController.ForceInterruptCleanup`/`NotifyReturnedToPool`. `TelegraphIndicator.CancelImmediate`/`ForceHideForInterrupt` + OnDisable. Wire optional: Root `HitboxController`, child `TelegraphIndicator` on enemy prefabs.

### [x] T-72: Telegraph Classification Runtime
- **Spec Reference:** Section 8.4, Lines 629–648; Section 33.1, Lines 2302–2321; Section 2.5, Lines 255–267
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Combat/TelegraphIndicator.cs`; `[MODIFY] Assets/_Project/Scripts/Camera/GroundTelegraphView.cs`; `[MODIFY] Assets/_Project/Art/Mat_Telegraph.mat` / border mats; materials under Greybox
- **Dependencies:** T-24, T-70
- **Unity Editor Steps:** Assign Parryable / Cinematic / Unparryable materials + shapes; audio cue slots (even placeholders).
- **Done Notes:** `GroundTelegraphView` + `TelegraphIndicator` classify via `TelegraphClass` (Parryable #FF9900 star / Cinematic #FFD700 resonance ring / Unparryable #FF2222 geometric, fully visible). Multi-channel cues: color + shape overlay + audio slots (§2.5). Consumes `TelegraphStyleConfigSO` when assigned; material slots for Parryable/Cinematic/Unparryable (+ `M_Red_Hazard` fallback). APIs: `Show(step, pattern)`, `Show(..., TelegraphClass)`, `ShowClassified`, `ResolveTelegraphClass`, `ActiveTelegraphClass`. `EnemyAttackController` passes pattern remake class. Wire: assign mats (`Mat_Telegraph` / border / `M_Red_Hazard`), style config, AudioClips on enemy GroundTelegraphView + scene TelegraphIndicator.

### [x] T-73: WaveDirector + EncounterDirector Refactor
- **Spec Reference:** Section 18.1, Lines 1287–1301; Section 19.3, Lines 1410–1418; Section 24.1–24.3, Lines 1809–1851; Section 41.3, Lines 2631–2638
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/World/EndlessWaveDirector.cs` → WaveDirector responsibilities; `[MODIFY] Assets/_Project/Scripts/World/Rooms/RoomEncounterController.cs` → EncounterDirector; `[MODIFY] Assets/_Project/Scripts/Enemy/EnemySpawner.cs`; `[MODIFY] Assets/_Project/Scripts/World/Rooms/EnemySpawnPoint.cs`
- **Dependencies:** T-37, T-38, T-32
- **Unity Editor Steps:** Population profiles Normal 15–25 / Horde 25–35 / Cap 50. Wire budget authorization before pool acquire.
- **Done Notes:** RenameInPlace `EndlessWaveDirector`→`WaveDirector` (GUID `ac52ee7c…` preserved; `[FormerlySerializedAs]` on definition/material fields; obsolete static `EndlessWaveDirector.Instance` facade). NEW `EncounterDirector` + `EncounterPopulationProfiles` (`Normal 15–25` / `LargeHorde 25–35` / absolute cap 50 via `EnemySpawnBudget`). `RoomEncounterController` ReplaceBridge forwards StartEncounter/SetSeed/ClearTracking/CanRoomSupportEncounter. `EnemySpawner` clamps to profile + budget before `PoolManager.Get`. `EnemySpawnPoint` adds remake roster + fairness hints for T-74. APIs: `WaveDirector.BeginWave/NotifyEnemyDied/Collect`, `EncounterDirector.StartEncounter/CompleteEncounter/ImportPrefabBindings/PrefabForRoster`. Wire: add `EncounterDirector` (+ optional `EnemyPool`) beside room encounter bridge; assign L1 prefabs; place `EnemySpawnBudget`; optional WaveDirector prefab slots for PoolManager path.

### [x] T-74: Off-Screen Spawn Fairness (Distance + Viewport)
- **Spec Reference:** Section 24.1–24.3, Lines 1809–1851; Section 45.4, Lines 2926–2939
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/World/Spawning/SpawnFairnessValidator.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/EnemySpawner.cs`; `[MODIFY] Assets/_Project/Scripts/World/Rooms/EnemySpawnPoint.cs`
- **Dependencies:** T-73, T-80 (camera baseline) preferred; can stub with Camera.main
- **Unity Editor Steps:** Min distance 11m + viewport margin; spawn VFX 0.50s; grace 0.60s (no tokens/projectiles/damage).
- **Done Notes:** NEW `SpawnFairnessValidator` + `EnemySpawnLifecycle` (§24.1 distance 11m + viewport margin/bounds; §24.2 VFX 0.50s + grace 0.60s). Grace gates: `AttackTokenDirector.TryRequestToken`, `EnemyAttackController` projectiles/damage, `EnemyBrain.SpawnSettleSeconds` = 0.60. `EnemySpawner`/`EnemySpawnPoint.PassesFairness`/`EncounterDirector`/`WaveDirector` consume validator + `BeginSpawnLifecycle`. APIs: `ValidateCandidate`, `TryFindFairPosition`, `BeginSpawnLifecycle`, `IsEnemyInSpawnGrace`. Wire: scene `SpawnFairnessValidator` (optional Camera ref; else Camera.main); enable Require Off-Screen on spawn points.

### [x] T-75: Level 1 Ordinary Archetypes Implementation
- **Spec Reference:** Section 20.1–20.3, Lines 1432–1461; Section 44.1, Lines 2816–2818
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Enemy/EnemyArchetypeBehaviour.cs`; `[MODIFY] Assets/_Project/Prefabs/Greybox/Enemy_Melee.prefab` / `Enemy_Charger.prefab` / `Enemy_Ranged.prefab` (or new L1 prefabs); attack pattern SOs
- **Dependencies:** T-19, T-70, T-72, T-71, T-63
- **Unity Editor Steps:** Build/assign L1 prefabs via `Assets/Editor/SasakPrefabBuilder.cs` patterns; Root/Visual separation; M_Red_Hazard visuals.
- **Done Notes:** `EnemyArchetypeBehaviour` implements §20.1–20.3 via `EnemyRosterArchetype`: Chaser pressure + bite knockback (`NotifySuccessfulHit`→`PlayerMotor.ApplyImpulse`); Charger red Unparryable line telegraph 0.70s + straight charge + pillar stun (`ChargePillarMarker`/tag/`Pillar` name, stun from pattern); Ranged hold + spawn-grace gated. `EnemyAttackController.DeliverDamage` applies remake ThreatClass + Chaser knockback. `SasakPrefabBuilder` Root gameplay stack + L1 SO assign (Komodo/Babirusa/Orangutan). Babirusa pattern telegraph → Unparryable. APIs: `ActiveRoster`, `NotifySuccessfulHit`, `ApplyKnockbackFromSelf`, `ChargePillarMarker`. Wire: run Generate Level 1 Enemy Roster + Build Placeholder Prefabs; tag teak pillars.

### [x] T-76: Rust Bear Elite Tank
- **Spec Reference:** Section 20.4, Lines 1463–1478; Section 17.3, Lines 1272–1281
- **Target Scripts:** Elite prefab + `[MODIFY] EnemyHealthPoise` / brain; claw cone pattern SO
- **Dependencies:** T-35, T-75, T-72
- **Unity Editor Steps:** Prefab with Poise 120; resistant to ordinary hitstun while Poise > 0; StaggerBar UI enable.
- **Done Notes:** §20.4 Rust Bear Elite Tank: `EnemyHealthPoise` forces EliteBossPoise + resist ordinary hitstun while Poise>0 + visible bar (120 Poise); NEW `ElitePoiseBarPresenter` + `BossStaggerBar`/`StaggerBarUI` bind remaining Poise; stun vuln `1.50×` (`RemakeStunDamageVulnerability` / `CombatCalculator.TargetStateStunnedMultiplier`). `EnemyArchetypeBehaviour.TickEliteTank` frontal hold + face player; claw via `ATK-VS_RustBear_Claw_Cone` (0.65s cone) or brain runtime fallback. `EnemyBrain` skips HitReaction when `ShouldResistOrdinaryHitstun`. `SasakPrefabBuilder` builds `Enemy_Elite` with Rust Bear SO + Poise bar; `WaveDirector` attaches elite/boss Poise bar. APIs: `ShouldResistOrdinaryHitstun`, `StunDamageVulnerability`, `ElitePoiseBarPresenter.EnsurePresentation/ConfigureForRoster`, `StaggerBarUI.Bind(EnemyHealthPoise)`. Wire: run Generate Level 1 Enemy Roster + Build Placeholder Prefabs; assign `Enemy_Elite` to EncounterDirector.ElitePrefab; enable HUD StaggerBarUI on elite/boss.

### [x] T-77: Patih Wanara Boss — Phase Gate + Patterns
- **Spec Reference:** Section 21.1–21.6, Lines 1481–1647; Section 11.4, Lines 801–820; Section 45.5, Lines 2941–2952
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Enemy/BossPhaseController.cs`; `[MODIFY] Assets/_Project/Prefabs/Greybox/Boss_Placeholder.prefab` / Boss Variant; pattern executors `[NEW] Assets/_Project/Scripts/Enemy/Boss/WanaraGroundSlam.cs`; `WanaraTripleClaw.cs`; `WanaraPillarSweep.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/Combat/EnemyAttackController.cs`
- **Dependencies:** T-20, T-35, T-57, T-72, T-38, T-33
- **Unity Editor Steps:** Boss arena chunk/scene setup; teak pillar props for Pillar Sweep; phase transition disables damage; Ground Slam collision must match expanding ring visuals.
- **Done Notes:** §11.4/`DamageResolver` phase gate clamps HP to 50% then `BossPhaseController.NotifyPhaseGateTriggered` runs transition (damage disabled → animation wait → Phase 2 → restore damage). NEW executors `WanaraGroundSlam` (Unparryable expanding ring; collision=`BossPatternSO.IsPointInsideExpandingRingCollision` synced to `GroundTelegraphView.UpdateExpandingRingRadius`), `WanaraTripleClaw` (Claw3 `IsCinematicBossAttack`/`ThreatClass.CinematicBossAttack` → Counter/CinematicAction), `WanaraPillarSweep` (P2-only 180° arc; 1.6s punish releases token, no re-consume). `EnemyAttackController.Begin/EndBossPatternWindow` + `DeliverBossPatternDamage`. Brain suppresses ordinary patterns when remake BossPatternSO list present (`SuppressOrdinaryAttackPipeline` / `SyncBossPhaseFromController`). Prefab builder wires full Boss_Placeholder stack + BOS-100. APIs: `SuppressOrdinaryAttackPipeline`, `IsDamageReceptionDisabled`, `DeliverBossPatternDamage`, executor `TryBegin`/`ForceAbort`. Wire: Generate Patih Wanara Patterns; rebuild Boss_Placeholder; assign EncounterDirector.BossPrefab; place teak pillars (`ChargePillarMarker`/tag Pillar); scene `CinematicActionController` + `AttackTokenDirector`.

### [x] T-78: Soft Crowd Separation Steering
- **Spec Reference:** Section 2.3, Lines 216–222; Section 45.4, Lines 2926–2939
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Enemy/AI/EnemyMovement.cs`; optional `[NEW] Assets/_Project/Scripts/Enemy/AI/CrowdSeparationSteering.cs`
- **Dependencies:** T-70, T-63
- **Unity Editor Steps:** Tune separation radii on ordinary enemy prefabs; verify no permanent body trapping at 30 enemies.
- **Done Notes:** NEW `CrowdSeparationSteering` owns ordinary soft-push (neighbor 1.45m / strength 3.2 + player soft-sep; Physics.OverlapSphere local query with frame stride for ~30 packs; skips Elite/Boss). `EnemyMovement.ApplyNeighborSeparation` gains deep-overlap boost + max-push clamp; `ApplySoftCrowdSeparation` overload. `EnemyBrain.ApplySpacing` defers when steering present. Prefab builder adds steering + `EnemyBodyContactGuard` on ordinary prefabs (not Elite). APIs: `CrowdSeparationSteering.Tick/NeighborRadius/NeighborStrength`, `ApplyNeighborSeparation(..., maxPush)`. Wire: rebuild ordinary enemy prefabs; tune SeparationRadius/Strength on L1 SOs; stress-test 30 ordinary + 1 Elite for no permanent trapping / no body-contact damage.

---

## Phase 5 — COMPLETE
> All Phase 5 World / Camera / Seed / Chunk tasks (T-80–T-85) authored. Fallback curated sequence if unstable by Day 28 (44.4).
> **Phase 6 COMPLETE (T-90–T-96).** **Next Task IDs (Phase 7):** T-100, T-101, T-102, T-103.

## Phase 5 — World Generation, Procedural Seeds & Spatial Systems
> P1 vertical-slice map pipeline. Fallback curated sequence if unstable by Day 28 (44.4).

### [x] T-80: Isometric Camera Baseline + Aspect Guard + Look-Ahead
- **Spec Reference:** Section 31.1–31.3, Lines 2159–2200; Section 41.6, Lines 2654–2661
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Camera/CinemachineRig.cs`; `[MODIFY] Assets/_Project/Scripts/Camera/SimpleIsometricCameraFollow.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/CameraManager.cs`; `[NEW] Assets/_Project/Scripts/Camera/AspectRatioGuard.cs`
- **Dependencies:** T-51
- **Unity Editor Steps:** Orthographic size 8.5; pitch 45°; yaw 45°; look-ahead 1.0m (60% aim / 40% move). Test 16:9 / 16:10 / 21:9. Scene camera ownership preserved.
- **Done Notes:** `CinemachineRig` §31.1 constants + `ComputeAspectGuardedOrthoSize` / `ComputeLookAheadOffset` / `ApplyBaselineLens`. NEW `AspectRatioGuard` grows ortho when aspect < 16:9 (keeps 21:9 vertical); `SetSuppressApplication` for T-57 zoom. `SimpleIsometricCameraFollow` pitch/yaw 45°, look-ahead 1.0m 60/40 via `PlayerFacingController` + SmoothDamp. `CameraManager.Instance` + `ApplyIsometricBaseline` / `EffectiveOrthographicSize` / `BindSpawnFairnessCamera`; cinematic zoom suppresses aspect guard then restores. Wire: Main Camera → `AspectRatioGuard` + `SimpleIsometricCameraFollow`; Managers → `CameraManager` refs.

### [x] T-81: CameraOcclusionFader + Event Trauma Controller
- **Spec Reference:** Section 31.4–31.5, Lines 2202–2252
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Camera/CameraOcclusionFader.cs`; `[NEW] Assets/_Project/Scripts/Presentation/CameraFeedbackController.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/IsometricCameraShake.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/CameraEventManager.cs`
- **Dependencies:** T-80, T-24, T-31
- **Unity Editor Steps:** SphereCast radius 0.6; dither fade 35%; trauma decay 0.15s; wire combat events.
- **Done Notes:** NEW `CameraOcclusionFader` SphereCast 0.6m → dither/alpha fade to 35% with 0.12s release dwell. NEW `CameraFeedbackController` owns §31.5 trauma (0–1, decay 0.15s, event table + log multi-hit cap +0.08, heavy kick 0.18, cinematic zoom 12%); drives shake transform; `IsometricCameraShake` AdapterWrap (`ShakeTarget`, `NotifyTraumaDriven`, Play* → trauma). `CameraEventManager.TriggerTrauma*` + `OnTraumaEvent`. Wire: Main Camera → OcclusionFader; Managers → CameraFeedbackController + assign `CFG-VS` CameraTraumaConfigSO.

### [x] T-82: Hierarchical Sub-Seed System
- **Spec Reference:** Section 22.1–22.2, Lines 1654–1695; Section 45.8, Lines 2987–2997
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/World/Generation/SeedHierarchy.cs`; `[NEW] Assets/_Project/Scripts/World/Generation/DeterministicRng.cs`; `[MODIFY] Assets/_Project/Scripts/Core/RunDirector.cs`; `[MODIFY] Assets/_Project/Scripts/World/Generation/RunMapGenerator.cs`; `[MODIFY] Assets/_Project/Scripts/World/Generation/RoomGraphGenerator.cs`
- **Dependencies:** T-32
- **Unity Editor Steps:** Persist RunSeed + GeneratorVersion in save diagnostics; reproducibility test harness in Diagnostics.
- **Done Notes:** NEW `SeedHierarchy` (`HashCombine`, `DeriveBiome/Zone/Chunk/Encounter/LootSeed`, `Build` snapshot, encounter/loot domain salts, `VerifyReproducibility`). NEW `DeterministicRng` (SplitMix64+xoshiro128**, inherits `System.Random`). `RunDirector` delegates Mix/Derive/Create*Rng + `SeedAlgorithmDiagnostics`. `RunMapGenerator` resolves chunk seed from RunDirector; `TryGenerateProceduralGraph` + encounter/loot fork APIs. `RoomGraphGenerator.TryGenerate(..., DeterministicRng)`. NEW `SeedReproducibilityHarness` diagnostics. Wire: assign harness; confirm SaveService already persists RunSeed/GeneratorVersion.

### [x] T-83: ChunkMapGenerator + Streaming Controller
- **Spec Reference:** Section 23.1–23.5, Lines 1701–1786; Section 41.4, Lines 2640–2645; Section 44.2, Lines 2834–2849; Section 44.4, Lines 2869–2877
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/World/Generation/ChunkMapGenerator.cs` (evolve `RunMapGenerator` / `MapGenerator` / `WorldGenerationCoordinator`); `[NEW] Assets/_Project/Scripts/World/Generation/ChunkStreamingController.cs`; `[MODIFY] Assets/_Project/Scripts/World/WorldGenerationCoordinator.cs`; `[MODIFY] Assets/_Project/Scripts/Enviroment/RuntimeNavMeshBuilder.cs`; `[MODIFY] Assets/_Project/Scripts/World/MapValidator.cs`
- **Dependencies:** T-21, T-82
- **Unity Editor Steps:** 8–10 chunk instances / level; 3-zone structure; anti-repetition rules; NavMesh continuity validation. Implement curated fallback sequencer.
- **Done Notes:** NEW `ChunkMapData` (`ChunkPlanEntry`/`GeneratedChunkMap`/`StreamedChunkInstance`). NEW `ChunkMapGenerator` — 3-zone 8–10 route via `SeedHierarchy`/`DeterministicRng`, fork single-branch (unselected not instantiated), §23.5 anti-rep, §44.4 curated fallback. NEW `ChunkStreamingController` — load/activate/unload; `EncounterDirector.SetSeed`+`StartEncounter`; hazard cap via `EnemySpawnBudget`; despawn via `PoolManager`. `WorldGenerationCoordinator` prefers chunk pipeline (`GenerateChunkWorld`) with room-graph fallback. `MapValidator.ValidateChunkMap`; `RuntimeNavMeshBuilder.ValidateChunkRouteContinuity`. Wire: assign CHK-VS library + specials; add generator+streamer on Managers; NavMeshSurface bake after stream.

### [x] T-84: Three-Zone Level 1 Content Wiring
- **Spec Reference:** Section 23.2, Lines 1713–1737; Section 28.2, Lines 2015–2052; Section 29.1, Lines 2086–2092
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Data/LevelConfigSO.cs`; `[MODIFY] Assets/_Project/Data/Levels/LVL-01_*.asset`; EncounterComposition assets; ZoneTransitionPortal
- **Dependencies:** T-83, T-73, T-22
- **Unity Editor Steps:** Zone I arrival / Zone II fork+vendor+Greed Bell / Zone III relic+boss approach+arena. Only selected Fork branch instantiated.
- **Done Notes:** Extended `LevelConfigSO` + `LevelZoneContent` (§23.2 zones, §28.2 XP, §29.1 Dinar, Fork/Vendor/Greed/Relic/Boss specials, library+curated fallback, `PickEncounterForChunk`, `ApplyToChunkMapGenerator`). `ChunkMapGenerator.ApplyFromLevelConfig`. `ZoneTransitionPortal` AdvanceStoryZone / JumpToBossArena (selected fork only). MenuItem `Generate Level 01 Three-Zone Config` → wires `LVL-01_Hutan_Kesultanan.asset` to CHK-VS_* + encounter pools. Wire: run menu; assign LevelConfig to ChunkMapGenerator/portals.

### [x] T-85: Special Rooms — Vendor, Relic Altar, Evolution Altar
- **Spec Reference:** Section 25.3, Lines 1897–1915; Section 26.1–26.3, Lines 1921–1965; Section 29.2, Lines 2094–2103
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/World/Interactables/VendorController.cs`; `[NEW] Assets/_Project/Scripts/World/Interactables/RelicAltarController.cs`; `[NEW] Assets/_Project/Scripts/World/Interactables/EvolutionAltarController.cs`; `[MODIFY] Assets/_Project/Scripts/World/Interactable.cs`; `[MODIFY] Assets/_Project/Scripts/Player/PlayerInteract.cs`
- **Dependencies:** T-84, T-18, T-22, T-94 (progression managers — can stub UI first)
- **Unity Editor Steps:** Blue interactable greybox prefabs; socket into chunk library.
- **Done Notes:** `Interactable` + `CanInteract`/`GetPrompt`/`interactOnce`. NEW `VendorController` (Stamp 60 / Heal 30 Dinar via `CurrencyWallet`, §29.3 choice). NEW `RelicAltarController` (§26.3 Guaranteed Jampi Draft events). NEW `EvolutionAltarController` (Lv.7+Jampi gate, authorized altar, evolution events for T-94). `PlayerInteract` focuses nearest `CanInteract`. Wire: blue greybox prefabs under Interactables; assign economy/evolution/jampi SOs; socket into Zone II/III chunks.

---

## Phase 6 — Progression & Economy
> P1 run loop systems. **COMPLETE (T-90–T-96).** **Next Task IDs (Phase 7):** T-100, T-101, T-102, T-103.

### [x] T-90: ExperienceSystem Formula + Dynamic XP Gems
- **Spec Reference:** Section 28.1–28.4, Lines 1993–2080; Section 45.9, Lines 2999–3011
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Systems/Progression/ExperienceSystem.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Progression/PlayerProgression.cs`; `[NEW] Assets/_Project/Scripts/World/Loot/XpGem.cs`; `[MODIFY] Assets/_Project/Scripts/World/EndlessPickup.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Progression/RewardCollector.cs`
- **Dependencies:** T-22, T-36, T-40
- **Unity Editor Steps:** XP gem prefab (green/blue/gold); pool cap 150; overflow merge preserves integer xpValue. Boss XP only post-defeat.
- **Done Notes:** `ExperienceSystem` consumes `XpProgressionConfigSO` (`XP_next=50+(Lv×25)`, cumulative helpers, zone targets). APIs: `Add`/`AddExperience`, `TrySpawnXpGem`/`TryAwardEnemyXp`, `UnlockBossXpAwards`/`CanAwardBossXp`, `CollectGem`, `CumulativeXp`/`ExperienceToNextLevel`, `OnLevelUp` (+ `GameEvents.OnLevelUp`). NEW `TheLastSasak.World.Loot.XpGem` (exact `xpValue`, Green/Blue/Gold tiers, magnet, `IPoolable`, integer `AddXpValue` merge). Overflow ≥120 merges via `SpatialGrid2D.TryFindXpGemMergeTarget`; hard cap 150 via `LootSpawnBudget` (idempotent register); never loses XP (nearest merge / bank). `EndlessPickup` Experience bridges to `XpGem`; `RewardCollector` spawns gems (skips `WaveEnemyDeathRelay`); `WaveDirector.SpawnPickup` Experience → `TrySpawnXpGem`. Wire: assign `CFG-VS_XpProgression` + XP gem prefab on ExperienceSystem; pool catalog XpGem 150; ensure `LootSpawnBudget` in scene.

### [x] T-91: Dinar Economy (Rename + Budgets)
- **Spec Reference:** Section 29.1–29.3, Lines 2086–2123
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Systems/Progression/CurrencyWallet.cs`; `[MODIFY] Assets/_Project/ScriptableObjects/Items/Definitions/CurrencyDefinitionSO.cs`; `[MODIFY] Assets/_Project/Data/Economy/CUR-001_SoulsCoin.asset` (migrate display to Dinar)
- **Dependencies:** T-22
- **Unity Editor Steps:** Update HUD currency label; separate Guaranteed vs Optional (Greed Bell) accounting flags.
- **Done Notes:** `CurrencyWallet` primary API is `Dinar` (`SoulsCoin` alias kept). `DinarIncomeKind` Guaranteed/Optional; APIs `Add`/`AddGuaranteed`/`AddOptional`/`Spend`/`CanAfford`/`CanAffordStampAndHeal`/`GetGuaranteedIncomeForBudgetCheck`/`ResetRun`. Consumes `DinarEconomyConfigSO` + `CurrencyDefinitionSO`. Run Dinar is transient (save write 0; `RunDirector.BeginRun` resets). `CUR-001_SoulsCoin.asset` display → Dinar (GUID intact). `VendorController` reads `wallet.Dinar`. Wire: assign `CFG-VS_DinarEconomy` + CUR-001 on wallet; HUD label "Dinar"; Greed Bell (T-95) must call `AddOptional`.

### [x] T-92: BuildDraftManager — Level-Up Draft
- **Spec Reference:** Section 27, Lines 1969–1987; Section 25.1–25.2, Lines 1859–1895; Section 41.5, Lines 2647–2652
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Systems/Progression/BuildDraftManager.cs`; `[NEW] Assets/_Project/Scripts/UI/Draft/LevelUpDraftUI.cs`; `[MODIFY] Assets/_Project/Scripts/Core/TimeScaleCoordinator.cs`
- **Dependencies:** T-18, T-22, T-30, T-90, T-82
- **Unity Editor Steps:** Draft UI prefab under HUD/Pause canvas; Reroll/Eliminate buttons; pause via TimeScaleCoordinator only; UI uses unscaled time.
- **Done Notes:** NEW `TheLastSasak.Systems.Progression.BuildDraftManager` — `OpenLevelUpDraft`/`OpenGuaranteedJampiDraft`, `TrySelectOffer`/`TryReroll`/`TryEliminate`, run build state (weapon Lv1–7, Jampi Lv1–5), weighted Jampi rolls via `DraftAppearanceWeight`, deterministic seed `SeedHierarchy.HashCombine(RunSeed, DraftDomainSalt, sessionIndex)`. Pause exclusively `TimeScaleCoordinator.EnterLevelUpDraft`/`ExitLevelUpDraft` (+ `Try*` + `GameStateController` forwards). NEW `LevelUpDraftUI` (unscaled fade/input, Reroll/Eliminate). Wire: Managers + `CFG-VS_LevelUpDraft` + Jampi/Weapon catalogs; HUD canvas draft panel with `LevelUpDraftUI`.

### [x] T-93: WeaponEvolutionResolver + Anti-Bad-RNG Guarantee
- **Spec Reference:** Section 26.1–26.3, Lines 1921–1965; Section 45.9–45.10, Lines 2999–3019
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Systems/Progression/WeaponEvolutionResolver.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Progression/BuildDraftManager.cs`; altar controllers from T-85
- **Dependencies:** T-18, T-92, T-85
- **Unity Editor Steps:** Guaranteed Jampi draft when Lv7 weapon present without required Jampi at Relic Altar / Relic Forge.
- **Done Notes:** NEW `WeaponEvolutionResolver` — `TryBeginGuaranteedJampiDraft` → `BuildDraftManager.OpenGuaranteedJampiDraft`; fail-safe grant if draft cannot open/dismisses without pick (§26.3). `TryApplyEvolution` (Lv7+Jampi), `ShouldOfferGuaranteedDraft`, altar sync from draft build state. Auto-binds `RelicAltarController`/`EvolutionAltarController` UnityEvents. `EvolutionAltarController` routes apply through resolver. Wire: add resolver on Managers; assign EVO-VS_* catalog; ensure Relic Altar Zone II + Relic Forge Zone III sites.

### [x] T-94: LootEconomyManager + Stamp Acquisition Path
- **Spec Reference:** Section 25.3, Lines 1897–1915; Section 29.2–29.3, Lines 2094–2123; Section 41.5, Lines 2647–2652
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Systems/Progression/LootEconomyManager.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Progression/RewardCollector.cs`; `[MODIFY] Assets/_Project/Scripts/Data/DropTableSO.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/InteractableChest.cs`
- **Dependencies:** T-22, T-37, T-91
- **Unity Editor Steps:** Stamp max 3 slots in equipment state; vendor pricing; elite reward tables for Level 1.
- **Done Notes:** NEW `LootEconomyManager` — stamp slots capped at 3 (`StampDefinitionSO.RemakeMaxEquippedSlots`); APIs `TryAcquireStamp`/`TryEquipStamp`/`TryUnequipStamp`/`TryPurchaseStampFromVendor`/`TryReceiveVendorPurchasedStamp`/`TryProcessEliteDeathReward`/`ResolveAndApplyDropTable`/`TryOpenChest`/`ApplyEquippedPoiseDamageBonus`/`HasPembelahEquipped`/`ResetRun`. Vendor spends via `CurrencyWallet` at `CFG-VS_DinarEconomy` Stamp 60. `DropTableSO` + `DropRewardKind` + append `DropSourceType.Elite/Vendor/TravelingAltar`; weighted+guaranteed resolve via loot sub-seed. `RewardCollector` + `WaveDirector` grant elite stamps; `InteractableChest` resolves through manager (`FormerlySerializedAs` dropTableId kept); `VendorController` enforces slot cap before spend. MenuItem `Generate Loot Economy Tables` → `DRP-VS_Elite_Level1` / `DRP-VS_Chest_Baseline`. Wire: Managers + stamp catalog + elite table + vendors; run MenuItem after T-18 stamps exist.

### [x] T-95: Greed Bell Event
- **Spec Reference:** Section 30, Lines 2127–2151
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/World/Events/GreedBellController.cs`; `[MODIFY] WaveDirector` / `EncounterDirector`; config SO from T-22
- **Dependencies:** T-73, T-37, T-90, T-91, T-84
- **Unity Editor Steps:** Place Greed Bell interactable in Zone II chunk; timer domain explicit; rewards only on success.
- **Done Notes:** NEW `GreedBellController` (Interactable) — `TryBeginEvent` / 30s timer via authored `GreedBellTimerDomain` (default UnscaledRealtime); success → `ExperienceSystem.Add(120)` + `CurrencyWallet.AddOptional(25)`; failure on `OnPlayerDied` grants nothing. Coordinates `WaveDirector.SetGreedBellPressure` / `RequestGreedBellPulse` + `EncounterDirector.SetGreedBellPressure` (2×, still `EnemySpawnBudget` cap 50). `GreedBellConfigSO` gains explicit timer domain. Wire: Zone II chunk blue/red interactable + `CFG-VS_GreedBell`; assign Wave/Encounter directors (auto-find OK).

### [x] T-96: LoomMetaManager (Alat Tenun Sukarara) + Death Persistence Rules
- **Spec Reference:** Section 40.2–40.3, Lines 2563–2583; Section 41.5, Lines 2647–2652; Section 39.2, Lines 2521–2535; Section 44.3, Lines 2851–2865
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Systems/Progression/LoomMetaManager.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Progression/PermanentUpgradeSystem.cs`; `[MODIFY] Assets/_Project/Scripts/Systems/Save/*`; `[MODIFY] Assets/_Project/Scripts/Player/Health/PlayerDeathHandler.cs`
- **Dependencies:** T-39, T-15, T-12
- **Unity Editor Steps:** Hub UI stub for Loom (full polish P2); death clears run level/XP/Dinar/Jampi/Stamps/temp evolution; permanent Benang Takdir / unlocks / fragments persist.
- **Done Notes:** NEW `LoomMetaManager` — Benang Takdir / Loom level+XP / unlock tree / Memory Fragments (17) / weapon+armor unlocks; `ISaveableSystem` → schema v2 `PermanentUnlockSaveData` + `LoomProgressionData`. APIs `TrySpendBenang`/`TryPurchaseLoomNode`/`TryUnlock*`/`ApplyDeathPersistenceRules`/`ApplyRunCompletionMetaReward`. Death wipe: XP, Dinar, Jampi (`BuildDraftManager`), Stamps (`LootEconomyManager`), evolution (`WeaponEvolutionResolver.ClearRunEvolutionState`), Greed Bell reset; then `SaveService.ApplyDeathPersistenceReset` + Save. `PermanentUpgradeSystem` AdapterWrap spends Benang. `PlayerDeathHandler` invokes Loom. Wire: Managers + LoomMetaManager; Hub Loom UI stub P2 (T-44.3).

---

## Phase 7 — Presentation (VFX, Animation, Audio) — COMPLETE
> Combat feel + readability. Can parallelize after Phase 3 core feels playable.
> **Phase 7 COMPLETE (T-100–T-103).** **Next Task IDs (Phase 8):** T-110, T-111, T-112, T-113, T-114.

### [x] T-100: VFXController + Hit Flash Language
- **Spec Reference:** Section 33.1–33.2, Lines 2300–2336; Section 41.6, Lines 2654–2661
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Presentation/VFXController.cs`; `[MODIFY] Assets/_Project/Scripts/Combat/CombatImpactVfx.cs`; `[MODIFY] Assets/_Project/Scripts/Enemy/EnemyVisualFeedback.cs`; `[MODIFY] Assets/_Project/Scripts/Player/Combat/MeleeSlashVfx.cs`
- **Dependencies:** T-24, T-33, T-35
- **Unity Editor Steps:** White HP / Blue-purple Poise / Yellow-orange Crit flashes; 0.07s HP flash; TrailRenderer slash setup on weapons.
- **Done Notes:** NEW `TheLastSasak.Presentation.VFXController` — §33.2 flash language + pooled impact ownership. APIs: `PlayImpactAt`/`PlayImpact`/`PlayParryImpactAt`/`PlayGuardBreakAt`/`PlayMuzzle`, `PlayHitFlash`, `NotifyCombatHit`/`NotifyParry`, `GetHitFlashColor`/`GetHitFlashDurationSeconds`, `ResolveHitFlashKind`. Consumes `CFG-VS_TelegraphStyle`/`Hitstop`/`CameraTrauma`; hitstop stays on `HitstopScheduler`, trauma on `CameraFeedbackController`/`CameraEventManager`; lifetimes via `PoolManager` + unscaled pause-aware despawn. `CombatImpactVfx` AdapterWrap (`PlayAt`/`PlayParryAt`, FormerlySerializedAs prefabs). `EnemyVisualFeedback` `IPoolable` + `PlayHitFlash(HitFlashKind)` (HP 0.07s white / Poise blue-purple / Crit yellow-orange / GuardBreak stronger). `MeleeSlashVfx` trail defaults + pooled muzzle via VFXController. `CombatFeedbackRouter` routes hit/parry VFX through controller. Wire: Managers → `VFXController` + assign CFG-VS_* + impact prefabs; enemy Root → `EnemyVisualFeedback`; weapon Visual → `TrailRenderer` + `MeleeSlashVfx`; pool impact prefabs in `PoolManager` catalog.

### [x] T-101: Animation Architecture — Blend Tree Authority
- **Spec Reference:** Section 34.1–34.4, Lines 2340–2374; Section 4.5, Lines 364–376; Section 44.1, Lines 2808–2810
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Player/PlayerAnimationController.cs`; Animator Controller assets under Player; `[MODIFY] Assets/_Project/Scripts/Player/Combat/PlayerCombatController.cs`
- **Dependencies:** T-52, T-51
- **Unity Editor Steps:** 2D Directional Blend Tree relative to facing; Upper Body for light attacks; Full Body for Heavy/Dash/Parry/Cinematic. Remove gameplay-critical Animation Events.
- **Done Notes:** `PlayerAnimationController` — facing-relative MoveX/MoveZ (§4.5/§34.1), Upper Body vs Full Body layer weights (§34.2–34.3), `PlayAttack(AttackCategory)`, `NotifyActionTimelineIdle`, empty `AnimEvent_*` stubs (§34.4 no gameplay from events). `PlayerCombatController.PlayAttackPresentation` passes category; `SetState`/`CleanupAttackState` sync Idle/Dead presentation. NEW Editor `GeneratePlayerAnimatorController` MenuItem → `AC_Player_Remake.controller` (Base 2D Blend + UpperBody + FullBody layers, placeholder clips, zero Animation Events). Wire: run menu; assign `AC_Player_Remake` on Player Visual Animator; keep Action Timeline as sole damage/hitbox/cancel authority.

### [x] T-102: AudioDirector Layers + Concurrency
- **Spec Reference:** Section 35.1–35.3, Lines 2378–2407; Section 2.5, Lines 255–267; Section 8.4 audio cues
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Presentation/AudioDirector.cs`; optional mixer assets
- **Dependencies:** T-72, T-57
- **Unity Editor Steps:** Audio mixer groups (Whoosh/Impact/Accent/Defense/Telegraph); max 4 material impacts / 0.05s; cinematic duck -6 dB.
- **Done Notes:** NEW `TheLastSasak.Presentation.AudioDirector` — layers Whoosh/MaterialImpact/CombatAccent/DefensiveFeedback/TelegraphAudio; §35.2 max 4 impacts / 0.05s (5th replaces quietest); §35.3 cinematic/heavy duck -6 dB (Telegraph+Defense unducked); deterministic steal priority; pause-aware via `TimeScaleCoordinator`. APIs: `Play`/`PlayWhoosh`/`PlayMaterialImpact`/`PlayCombatAccent`/`PlayDefensive`/`PlayTelegraph`, `NotifyCinematicParry`/`NotifyHeavyFinisher`/`NotifyPerfectParry`, `BeginDuck`. Wired: `TelegraphIndicator`/`GroundTelegraphView` → PlayTelegraph; `CinematicActionController` → NotifyCinematicParry; `CombatFeedbackRouter` → impact/whoosh/finisher. Editor `GenerateCombatAudioMixer` MenuItem. Wire: Managers → AudioDirector; assign mixer groups + cue clips; run mixer generator.

### [x] T-103: DialogueDirector (Boss + Memory Hooks)
- **Spec Reference:** Section 39.1–39.3, Lines 2515–2541; Section 41.6, Lines 2654–2661; Section 36 skip dialogue mapping
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/Presentation/DialogueDirector.cs`; `[NEW] Assets/_Project/ScriptableObjects/Narrative/MemoryFragmentSO.cs`; `[NEW] Assets/_Project/ScriptableObjects/Narrative/BossDialogueSO.cs`; `[MODIFY] Assets/_Project/Data/Cutscene/Cutscene_Bos_01.asset` consumers
- **Dependencies:** T-96 (unlock persistence), T-30 (pause policy if needed)
- **Unity Editor Steps:** Pre/post Wanara dialogue must not block combat input responsiveness; subtitle support hook for accessibility.
- **Done Notes:** NEW `MemoryFragmentSO` (17/5 acts) + `BossDialogueSO` (pre/post, non-blocking default). NEW `DialogueDirector` — `TryPlayBossDialogue`/`TryPlayWanaraPre|Post`/`TryPlayLegacyBos01`/`TryPlayCutsceneDialogueLines`/`TryPresentMemoryFragment`; skip hold Space/E/Interact (§36); `OnSubtitleChanged` a11y hook; history via `LoomMetaManager.TryRecordBossDialogue`; never `Time.timeScale`. `CutsceneTrigger`/`SequenceManager` AdapterWrap → DialogueDirector for Bos_01. Editor `GenerateNarrativeDialogueDatabase`. Wire: Managers → DialogueDirector + DLG-VS_Wanara_* + Cutscene_Bos_01; run narrative generator; HUD subscribe `OnSubtitleChanged`.

---

## Phase 8 — UI, Input, Accessibility — COMPLETE
> HUD completeness + options.
> **Phase 8 COMPLETE (T-110–T-114).** **Phase 9 COMPLETE (T-120–T-128).** **REMAKE_TRACKER 100% COMPLETE.**

### [x] T-110: Input Mapping Validation (KBM + Gamepad)
- **Spec Reference:** Section 36.1–36.2, Lines 2414–2446; Section 15.4, Lines 1117–1127
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Player/Input/PlayerInputReader.cs`; Input Actions asset(s) under `Assets/_Project/`
- **Dependencies:** T-53, T-61
- **Unity Editor Steps:** Rebind UI optional; verify Xbox/PlayStation labels; Pause Esc/Menu.
- **Done Notes:** `PlayerInputReader` validates §36/§15.4 bindings; held states + `SkipDialogueHeld`/`SkipDialogueCompletedThisFrame` (unscaled hold); `InputPromptDeviceFamily` + `GetPromptLabel` (KBM/Xbox/PS); optional `InputActionAsset` + `BeginInteractiveRebind`/`ResetBindingsToRemakeDefaults`; Pause Esc/Menu. Editor `GeneratePlayerInputActions` → `IA_Player_Remake.inputactions`. Wire: optional assign asset on Player Root `PlayerInputReader`; HUD uses `GetPromptLabel`.
- **Post-complete (Input System only):** Project Settings `activeInputHandler` set to **1** (Input System Package). Migrated leftover `Input.GetKeyDown` in `ZoneTransitionPortal` / `RoomExit` / `WorldDebugHUD` via `PlayerInputReader` + `KeyboardInputUtil`. Hub + Level1 EventSystems swapped `StandaloneInputModule` → `InputSystemUIInputModule` (MainMenu already correct).
- **Post-complete (warning cleanup):** `SequenceManager` → `PlayerMotor.SetMovementEnabled`; `WeaponDefinitionSO.GetScopedModifiers` override; Save/Pool facade binds pragma-suppressed; diagnostics use `SaveService`; removed dead Artifact branch code; const-cap checks via `RequireEqual`/`RequireTrue` (no CS0162); unity-chan `nameHash` → `shortNameHash`. Wire: assign `SequenceManager.playerMotor` if auto-find misses.

### [x] T-111: Combat HUD Information Architecture
- **Spec Reference:** Section 37, Lines 2450–2490; Section 44.1 Basic combat HUD, Lines 2824
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/UI/HUD/HUDController.cs`; `[MODIFY] Assets/_Project/Scripts/UI/HUD/HealthBarUI.cs`; `[MODIFY] Assets/_Project/Scripts/UI/HUD/StaggerBarUI.cs`; `[NEW] Assets/_Project/Scripts/UI/HUD/ShieldBarUI.cs`; `[NEW] Assets/_Project/Scripts/UI/HUD/ArtifactCooldownUI.cs`; `[NEW] Assets/_Project/Scripts/UI/HUD/XpBarUI.cs`; `[NEW] Assets/_Project/Scripts/UI/HUD/DinarUI.cs`; `[NEW] Assets/_Project/Scripts/UI/HUD/ZoneRunTimerUI.cs`; `[NEW] Assets/_Project/Scripts/UI/HUD/CounterOpportunityUI.cs`; `[NEW] Assets/_Project/Scripts/UI/HUD/BossPhaseUI.cs`
- **Dependencies:** T-34, T-35, T-61, T-90, T-91, T-56, T-77
- **Unity Editor Steps:** Rebuild HUD canvas hierarchy without obscuring telegraphs; Elite/Boss HP+Poise; phase indicator.
- **Done Notes:** `HUDController` binds PlayerHealth/Shield/Artifacts/XP/Dinar/Zone+Timer/Counter/Boss. NEW `ShieldBarUI`, `ArtifactCooldownUI` (prompts via T-110), `XpBarUI`, `DinarUI` (never "Souls"), `ZoneRunTimerUI` (unscaled, Greed Bell), `CounterOpportunityUI`, `BossPhaseUI` (auto-target Elite/Boss). `HealthBarUI`/`StaggerBarUI` remake binds. Wire: Canvas children + assign refs on HUDController; keep telegraphs unobstructed.
- **Post-complete (GPR-08-UI-01):** Figma inventory + refinement docs under `GPR_DOCUMENTATION/UI/`. Production `RemakeHudRoot` built via `GameplayHudProductionBuilder` into EndlessArena + Level1; prefab `GameplayHUD_Production`. NEW `WeaponStatusUI`, `DialogueSubtitleUI`; `HealthBarUI` critical/damage flash; HUD delayed best-player rebind; WaveDirector IMGUI debug gated off by default. Wire: Menu `The Last Sasak/UI/GPR-08 Build Production HUD In Target Scenes`; optional portrait/font imports listed in `UI_REMAINING_WORK.md`.

### [x] T-112: Equipment / Inventory UI Alignment (Armor 4-Slot, Artifacts 2, Stamps 3)
- **Spec Reference:** Section 14.1, Lines 1043–1050; Section 15.1, Lines 1081–1085; Section 25.3, Lines 1897–1901
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/UI/Equipment/EquipmentUI.cs`; `EquipmentSlotUI.cs`; `StatComparisonUI.cs`; `[MODIFY] Assets/_Project/Scripts/UI/Inventory/*`; `[MODIFY] Assets/_Project/Scripts/Weapon/EquipmentController.cs`
- **Dependencies:** T-15, T-16, T-18, T-94
- **Unity Editor Steps:** Hub equipment screen for armor; in-run pause shows build summary (not random armor swaps).
- **Done Notes:** `EquipmentController` — `TryEquipArmorSlot`/`TryUnequipArmorSlot`/`SetHubEquipmentMode`/`AllowArmorModification`/`OnArmorSlotChanged`. `EquipmentUI` HubEditable vs RunBuildSummary (4 armor + 2 artifacts + 3 stamps + summary text). `EquipmentSlotUI.BindStamp`/`SetInteractable`. `InventoryUI.TryEquipSelectedItem` + armor equip check via `State.IsArmorEquipped`. Wire: Hub canvas 4 armor slots; Pause uses `ShowRunBuildSummary()`.

### [x] T-113: Accessibility Options
- **Spec Reference:** Section 38, Lines 2494–2507
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/UI/Options/AccessibilitySettings.cs`; `[MODIFY] CameraFeedbackController`, `EnemyVisualFeedback`, `AudioDirector`, `DialogueDirector`
- **Dependencies:** T-81, T-100, T-102, T-103
- **Unity Editor Steps:** Options menu: Camera Shake slider, Hit Flash toggle, Reduced Flash, volume splits, subtitles. Persist via SaveService.
- **Done Notes:** NEW `AccessibilitySettings` (`ISaveableSystem`) — shake/hit-flash/reduced-flash/subtitles/color-independent telegraphs + Master/SFX/Music/Dialogue volumes; applies to `CameraFeedbackController`/`AudioDirector`/`DialogueDirector`; `EnemyVisualFeedback` respects `EffectiveHitFlashIntensity`. Extended `SettingsSaveData`. `AudioDirector.SetAccessibilityVolumes`. Wire: Managers → AccessibilitySettings; Options UI sliders call Set* APIs + PersistNow.

### [x] T-114: Main Menu / Game Over / Pause Flow
- **Spec Reference:** Section 40.1–40.2, Lines 2547–2572; Section 32.2 Pause ownership; Section 1.2 loop
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/UI/MainMenu/MainMenuUI.cs`; `[MODIFY] Assets/_Project/Scripts/UI/GameOver/GameOverUI.cs`; `[MODIFY] Assets/_Project/Scripts/Core/GameManager.cs` / RunDirector
- **Dependencies:** T-32, T-30, T-96
- **Unity Editor Steps:** MainMenu → Hub/Run → Death/Victory flows; pause menu hosts accessibility + build details.
- **Done Notes:** `GameStateController` — `PauseRun`/`ResumeRun`/`TogglePause` via `TimeScaleCoordinator` PauseMenu; death → `LoomMetaManager.ApplyDeathPersistenceRules`. NEW `PauseMenuUI` (Esc/Menu, accessibility + build summary, Hub/Menu abandon). `MainMenuUI` Start/Hub/Continue/Options/Quit. `GameOverUI` GameOver+Victory + Retry/Hub/Menu. Wire: Pause canvas + MainMenu/GameOver buttons; ensure TimeScaleCoordinator in scene.

---

## Phase 9 — Scene Integration, Prefabs, Editor Tooling & Quality Gates — ✅ 100% COMPLETE
> Wire everything into playable milestones; measure gates.
> **Phase 9 COMPLETE (T-120–T-128).** All remake tracker tasks closed.

### [x] T-120: Player Prefab Remake Pass (Root / Visual Law)
- **Spec Reference:** Section 2.4, Lines 232–253; Section 41.2, Lines 2623–2629; `.cursorrules` Root/Visual separation
- **Target Scripts/Prefabs:** `Assets/_Project/Prefabs/Player/Player.prefab`, `Player_Canonical.prefab`; all player scripts on Root
- **Dependencies:** T-50–T-62 (relevant installed set for P0)
- **Unity Editor Steps:** Enforce empty Root with CharacterController + scripts; Visual child with meshes/Animator/Trails/VFX only. Apply M_Green_Player placeholders as needed.
- **Done Notes:** NEW idempotent MenuItems `The Last Sasak/Integration/T-120 Player Prefab Remake Pass` + `T-120 Validate Player Prefabs` (`Assets/Editor/Integration/PlayerPrefabRemakePass.cs`). Enforces Root-vs-Visual on `Player.prefab`/`Player_Canonical.prefab` (preserve .meta GUIDs): CharacterController+gameplay on Root; meshes/Animator/Trail/VFX under Visual; AttackPoint/CameraTarget/WeaponSocket on Root. Wires remake stack — `PlayerCombatController`, `PlayerInputBuffer`, `ParryDodgeController`, `PerfectDodgeValidator`, `CounterOpportunityController`, `PlayerHealthComponent`, `PlayerShieldRuntime`, `MeleeSlashVfx`, `ProceduralWeaponAnimator` — keeps legacy AdapterWraps; binds Keris/combos/SpiritArrow/ART-VS_* when present; disables obsolete `PlayerMovement`; applies `M_Green_Player` to greybox placeholders only.

### [x] T-121: Enemy / Boss / Projectile / Loot Prefab Pass
- **Spec Reference:** Section 2.4; Section 20–21; Section 42; `.cursorrules` color materials
- **Target Scripts/Prefabs:** Greybox enemy/boss/chest/item prefabs; SpiritArrow / wind / concrete projectile; XP gem; Greed Bell
- **Dependencies:** T-75–T-77, T-36, T-90
- **Unity Editor Steps:** Batch via `Assets/Editor/SasakPrefabBuilder.cs` / new MenuItems. M_Red_Hazard enemies, M_Yellow_Item loot, M_Blue_Interactable chests/altars.
- **Done Notes:** NEW MenuItems `The Last Sasak/Integration/T-121 Enemy Loot Prefab Remake Pass` + `T-121 Validate Enemy Loot Prefabs` (`Assets/Editor/Integration/EnemyLootPrefabRemakePass.cs`). Rebuilds greybox enemies/boss/chest via `SasakPrefabBuilder` (now adds `AnomalyMarkController` + boss `EnemyBodyContactGuard`); creates/remakes `XpGem`, `GreedBell`, `WindWave_Projectile`, `Concrete_Projectile`; enforces SpiritArrow Root/Visual + Trail; wires `PoolCatalog_VS_Baseline` prefab refs (Enemy/XpGem/PlayerProj/EnemyProj). Materials: M_Red_Hazard enemies/projectiles, M_Yellow_Item loot, M_Blue_Interactable chest/bell. Prefab .meta GUIDs preserved on same-path saves.

### [x] T-122: EndlessArena → P0 Combat Arena Scene Integration
- **Spec Reference:** Section 44.1, Lines 2802–2827; Section 46.2, Lines 3055–3066
- **Target Scripts/Scenes:** `Assets/_Project/Scenes/EndlessArena.unity`; SceneBootstrap; managers from Phase 2
- **Dependencies:** T-120, T-121, T-77, T-111 (basic HUD), T-80
- **Unity Editor Steps:** Scene-owned Player/Camera/HUD/Managers; functional arena through Boss defeat. Do not runtime-replace core objects.
- **Done Notes:** NEW MenuItems `The Last Sasak/Integration/T-122 EndlessArena P0 Integration` + `T-122 Validate EndlessArena P0` (`Assets/Editor/Integration/EndlessArenaP0Integration.cs`). Idempotent scene wire under `--- MANAGERS ---`: GameState/RunDirector, TimeScaleCoordinator+HitstopScheduler, DamageResolver, PoolManager, spawn budgets, AttackTokenDirector, Anomaly/Disorder, CinematicAction, VFX, CameraManager, XP/Dinar; WaveDirector + EncounterDirector L1 defs/prefabs; keeps scene Player (§46.2 no destroy); HUD→Player remake binds; teak `ChargePillarMarker`s; disables duplicate WaveDirector/DamageResolver/TimeScaleCoordinator. Fixed `EndlessArenaBuilder` (DamageResolver, L1 assets, no Player destroy, AspectRatioGuard).

### [x] T-123: Level 1 Vertical Slice Scene / Hub Integration (P1)
- **Spec Reference:** Section 44.2, Lines 2830–2849; Section 40.1, Lines 2547–2557; Section 23.2
- **Target Scripts/Scenes:** New or evolved run scene(s); Hub scene referenced by GameManager; MainMenu
- **Dependencies:** T-84, T-85, T-92–T-95, T-122
- **Unity Editor Steps:** 12–18 min Level 1 path; zone transitions; draft pause; evolution; greed bell; boss ending rewards.
- **Done Notes:** NEW MenuItems `The Last Sasak/Integration/T-123 Level1 Vertical Slice Integration` + Validate (`Assets/Editor/Integration/Level1VerticalSliceIntegration.cs`). Creates/updates `Hub.unity` + `Level1_VerticalSlice.unity`; builds Vendor/RelicAltar/EvolutionAltar interactable prefabs (M_Blue); places GreedBell + zone portals + boss marker; wires ChunkMapGenerator from `LVL-01_Hutan_Kesultanan`, BuildDraftManager/WeaponEvolutionResolver/LootEconomyManager/XP/Dinar/GreedBell; sets GameStateController scenes MainMenu/Hub/EndlessArena/Level1_VerticalSlice; adds all four to EditorBuildSettings.

### [x] T-124: Editor Batch Generators Completeness
- **Spec Reference:** Section 46.4, Lines 3082–3098; workspace rule Batch Data Generation
- **Target Scripts:** All `Assets/Editor/Generate*.cs` from Phase 1; `[MODIFY] Assets/Editor/SasakProjectUnifier.cs` / validators; `[MODIFY] Assets/_Project/Scripts/Editor/CoreSystemsValidatorWindow.cs`
- **Dependencies:** Phase 1 tasks
- **Unity Editor Steps:** Idempotent MenuItems for every SO database; validator checks missing refs, duplicate authorities, pool reset hooks.
- **Done Notes:** NEW `The Last Sasak/Integration/T-124 Generate All Remake Databases` + `T-124 Validate Remake Databases` (`Assets/Editor/Integration/GenerateAllRemakeDatabases.cs`) — ordered invoke of all 20 `Generate*.cs` MenuItem generators. Enhanced `CoreSystemsValidatorWindow` (§46.3 duplicate authorities, remake Player Root/Visual, PoolManager/catalog hooks) + menu alias under Integration. Extended `SasakProjectUnifier.ValidateProject` with AttackCombo/Chunk/Jampi/PoolCatalog/Level01 counts and DamageResolver/HitstopScheduler type checks.

### [x] T-125: Diagnostics & Quality Gate Harness
- **Spec Reference:** Section 45.1–45.11, Lines 2881–3031; Section 43.1–43.4, Lines 2730–2788; Section 46.5, Lines 3100–3124
- **Target Scripts:** `[MODIFY] Assets/_Project/Scripts/Diagnostics/SystemDiagnosticsRunner.cs`; `[MODIFY] Assets/_Project/Scripts/Diagnostics/TLSDebugMenu.cs`; `[NEW] Assets/_Project/Scripts/Diagnostics/QualityGateRunner.cs`; EditMode/PlayMode tests under `Assets/_Project/Tests/`
- **Dependencies:** Systems under test
- **Unity Editor Steps:** Automate where possible: seed reproducibility, pool recycle 100 enemies, token counts, damage queue same-frame hits, stress 50/100/150. Record Dev vs Release FPS separately.
- **Done Notes:** NEW `QualityGateRunner` (§45.1–45.11 deterministic evaluators + pool recycle + performance scaffold). MenuItems `The Last Sasak/Quality Gates/T-125 Run Deterministic Gates (45.1-45.10)`, `T-125 Run Pool Safety Logic (45.7)`, `T-125 Performance Stress Scaffold (45.11)`, `T-125 Ensure Scene QualityGateRunner`. Extended `SystemDiagnosticsRunner` (§46.3 exclusive authorities + remake Player stack + Quality Gate harness ContextMenu). `TLSDebugMenu` System tab: T-125 Quality Gates + Performance Scaffold buttons. EditMode `QualityGateEditModeTests`; PlayMode `QualityGatePlayModeHarness` (100-enemy recycle + stress probe). Verifies input buffer, red/orange parry, Perfect Dodge empty/env, Attack Token max=2, Wanara slam/sweep, shield absorb, hit-registry generation safety, SeedHierarchy, XP/Dinar/Evolution, Keris/Kujang build divergence.

### [x] T-126: Performance Stress Pass
- **Spec Reference:** Section 43.1–43.4, Lines 2730–2788; Section 45.11, Lines 3021–3031
- **Target Scripts:** Pooling, SpatialGrid, EnemyBrain tick, AnomalyTickScheduler, AudioDirector concurrency
- **Dependencies:** T-36, T-37, T-40, T-70, T-125
- **Unity Editor Steps:** 1920×1080, 60s, 50 enemies / 100 projectiles / 150 XP gems. Target avg 60 FPS, 1% low ≥55, 0 B/frame hot-path after prewarm.
- **Done Notes:** NEW `PerformanceStressHarness` (PlayMode FPS sampler + subsystem contracts) + MenuItems `The Last Sasak/Quality Gates/T-126 Run Performance Contracts (EditMode)`, `T-126 Ensure PerformanceStressHarness`, `T-126 PlayMode Stress Instructions`. Validates Enemy/Projectile/XP caps 50/100/150, SpatialGrid 150-insert + QueryRadius alloc probe, EnemyBrain outer-ring 0.10s throttle, AnomalyTickScheduler.CancelAll, AudioDirector material-impact concurrency window. EditMode `PerformanceStressEditModeTests`. Documents Dev vs Release / GPU baseline recording per §43.4.

### [x] T-127: P2 Polish Backlog (Tracked, Deferred Until P1 Gates Pass)
- **Spec Reference:** Section 44.3, Lines 2851–2865; Section 0.2 [DEFERRED], Lines 61–67; Section 47 #20, Lines 3151
- **Target Scripts:** Kujang (T-64), second evolution, additional Jampi, two Stamps polish, Hub presentation, Loom UI, expanded dialogue/audio/VFX/animation
- **Dependencies:** All P1 Quality Gates (T-125 subset for 45.1–45.10)
- **Unity Editor Steps:** Only after Vertical Slice gates pass; may simplify for Demo Day.
- **Done Notes:** NEW `P2PolishBacklog` catalog (9 §44.3 items: Kujang, 2nd evolution, Jampi, Stamps, Hub, Loom UI, boss dialogue, audio/VFX, animation) with status DataTrackedEarly/RuntimeStubPresent/DeferredUntilP1Gates. `AreP1QualityGatesPassing` / `IsImplementationAuthorized` gate on T-125 §45.1–45.10. MenuItems `The Last Sasak/Quality Gates/T-127 P2 Polish Backlog Status` + `T-127 Check P2 Authorization (Kujang)`. EditMode `P2PolishBacklogEditModeTests`. No premature P2 feature implementation (§0.2 / §47#20).

### [x] T-128: Procedural Fallback Sequencer Ready
- **Spec Reference:** Section 44.4, Lines 2869–2877
- **Target Scripts:** `[NEW] Assets/_Project/Scripts/World/Generation/CuratedChunkSequencer.cs`; `[MODIFY] ChunkMapGenerator`
- **Dependencies:** T-83, T-21
- **Unity Editor Steps:** Curated 8–10 chunk order using same prefab library if procgen unstable by Production Day 28.
- **Done Notes:** NEW `CuratedChunkSequencer` (§44.4) — explicit 8–10 sequence or default built from shared `ChunkMetadataSO` library + specials; library membership check; anti-repeat validate; `ForceCuratedOnly`. `ChunkMapGenerator` wires sequencer (`SetCuratedFallback`, `ForceCuratedFallbackOnly`, `IsCuratedFallbackReady`); curated path via `TryResolveSequence`. MenuItems `The Last Sasak/Quality Gates/T-128 Validate Curated Chunk Sequencer` + `T-128 Force Curated Fallback On Active Generator`. EditMode `CuratedChunkSequencerEditModeTests`.

---

## Milestone Checklists (Pull From Tasks Above)

### P0 — Combat Prototype (Due before expanding roguelite systems)
Must complete: **T-00–T-02, T-10–T-14, T-19–T-20, T-23–T-24, T-30–T-38, T-50–T-59, T-63, T-70–T-72, T-75–T-78, T-80–T-81, T-100–T-101, T-110–T-111 (basic), T-120–T-122, T-125 (gates 45.1–45.7)**  
Pass criteria: Arena playable from combat entry through Patih Wanara defeat with Keris, Dash, Perfect Dodge, Parry, Poise, cinematic parry, basic HUD.

### P1 — Full Vertical Slice
Add: **T-15–T-18, T-21–T-22, T-39–T-40, T-61–T-62, T-73–T-74, T-82–T-85, T-90–T-96, T-102–T-103 (basic), T-112–T-114, T-123–T-124, T-128, remaining 45.8–45.10 gates**  
Pass criteria: 3-zone run, draft, evolution guarantee, artifact, greed bell, dinar/XP budgets, boss ending, persistence rules.

### P2 — Demo Polish
**T-64, T-113 full, T-127 items**, expanded presentation; optional if deadline requires cut scope.

---

## Explicit Non-Goals / Do-Not-Implement (v4.4)
Per Section 48.2 / 2.1 / 3 / 47:

- Additional playable characters / companions / co-op
- Passive automatic primary attacks
- Magick resource / separate sprint+jump systems
- New weapon categories beyond VS Keris (+ Kujang in P2)
- Expanding enemy archetypes beyond L1 roster for demo
- Multiplayer / team aggro
- New major systems before Vertical Slice Quality Gates pass
- Hand-creating SO databases one-by-one via MCP

---

## Suggested Execution Order (Dependency Critical Path)

```
Phase 0 (T-00..T-02)
  → Phase 1 Data (T-10..T-24)
    → Phase 2 Authorities (T-30..T-40)
      → Phase 3 Player Combat (T-50..T-63) ──┐
      → Phase 4 AI/Boss (T-70..T-78) ────────┼→ T-120..T-122 → P0 GATE
      → Phase 7 Feel (T-100..T-101) ─────────┘
        → Phase 5 World (T-80..T-85) + Phase 6 Progression (T-90..T-96)
          → Phase 8 UI (T-110..T-114) → T-123 → P1 GATE
            → T-127 P2 polish / T-126 perf continuous
```

---

## Traceability Matrix (Bible Part → Tracker Tasks)

| Bible Part | Sections | Primary Tasks |
|---|---|---|
| I Identity & Laws | 1–3 | T-00, T-63, T-120 |
| II Player Combat | 4–12 | T-10–T-14, T-33–T-35, T-50–T-60 |
| III Weapons & Build | 13–16 | T-12, T-15–T-18, T-59–T-62, T-64 |
| IV Enemy & Boss | 17–21 | T-19–T-20, T-37–T-38, T-70–T-78 |
| V Procedural World | 22–24 | T-21, T-40, T-73–T-74, T-82–T-85, T-128 |
| VI Progression | 25–30 | T-18, T-22, T-90–T-96 |
| VII Presentation | 31–35 | T-24, T-30–T-31, T-57, T-80–T-81, T-100–T-103 |
| VIII Input/UI/A11y | 36–38 | T-110–T-114 |
| IX Narrative/Save | 39–40 | T-39, T-96, T-103 |
| X Tech Architecture | 41–43 | T-02, T-36–T-40, T-124–T-126 |
| XI Production | 44–45 | Milestone lists, T-122–T-128 |
| XII Authority | 46–48 | Process rules embedded in every task |

---

**Tracker Status:** Phase 0 complete; Phase 1 underway — `T-10`–`T-14` done (combos, identity tokens, VS weapons, movement config, player HP/grace baseline).
**Next Action:** Continue Phase 1 data contracts — prefer `T-15` (Armor, deps: T-01) / `T-16` (Artifacts, deps: T-01+T-14) or `T-18` (needs T-12). Run `The Last Sasak/Data/Generate Player Base Stats` in Editor if the default asset needs re-applied after pull.

---

## Runtime Hotfix — Console Exceptions (2026-03-26)

### Done
1. **HitstopScheduler** — `Update`/`ClearActor` now snapshot keys into `_keyScratch` before mutating `_states` (fixes `InvalidOperationException` during enumeration).
2. **EnemyAttackController** — null-safe `EvaluateMeleeHitbox` / `IsInsideShape` (step, pattern, attackOrigin, target).
3. **Pillar tag** — registered in `ProjectSettings/TagManager.asset`; `IsDesignatedPillar` skips `CompareTag` unless tag is registered; teak pillar builder assigns `"Pillar"`.
4. **EnemySpawnLifecycle** — extracted to own `.cs` file; restored script GUID on `Enemy_Charger` / `Enemy_Ranged` / `Enemy_Melee` / `Enemy_Swarm` (was Missing Script → `<null>` pool noise).
5. **PoolManager / WaveDirector** — null prefab / null Instantiate validation + error logs before spawn.
6. **SystemDiagnosticsRunner** — skips Player / Hitstop gameplay asserts on MainMenu / bootstrap / Hub scenes.
7. **Item icons** — no project sprites for WPN-014 / WPN-001 / ART-VS_*; UI already null-guards (`InventorySlotUI`, `ItemDetailUI`, `ArtifactCooldownUI`).

### Manual Unity Inspector / Scene wiring
- [ ] Re-run `TLS` / Endless Arena P0 integration (or open EndlessArena) so teak pillars pick up tag `"Pillar"`.
- [ ] Confirm WaveDirector prefab refs (`chaserPrefab`, `chargerPrefab`, `rangedPrefab`, `bossPrefab`) point at Greybox enemy prefabs — not Missing.
- [ ] Optional: author UI sprites for the four ItemDefinitionSO assets and assign via `SetIcon` / Inspector.
- [ ] Enter Play Mode on EndlessArena and confirm Console is clean of Hitstop / IsInsideShape / Pillar-tag / Missing Script errors.
