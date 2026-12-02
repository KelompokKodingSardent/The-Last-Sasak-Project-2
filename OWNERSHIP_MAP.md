# OWNERSHIP MAP — The Last Sasak v4.4
**Authority:** `Re-make.md` §2.1–2.5, §46.1–46.3, §47 · **Baseline:** `AUDIT_FOR_AI.txt` (2026-12-02) · **T-00**
**Rule:** Read this file before writing any remake C#. Prefer refactor/rename over duplicate authorities.

---

## 1. Design Laws & Invariants (LOCK)

| # | Law | Implication |
|---|---|---|
| 2.1 | Single playable protagonist | No companions, switching, co-op, off-field partner attacks |
| 2.2 | Two-layer combat | Horde = population/position; Elite/Boss = telegraphs, Parry/Dodge, Poise |
| 2.3 | Zero body-contact damage | Damage only via Active Hitbox, authorized projectile, or explicit env hazard + Attack Token |
| 2.4 | Scene/prefab ownership | Runtime must **not** delete/recreate Player, Floor, Main Camera, HUD, core managers |
| 2.5 | Multi-channel readability | Color never sole threat cue; audio concurrency controlled |
| 46.1 | Inspect before modify | Structure, scripts, SOs, scenes, prefabs, refs, packages |
| 46.2 | Preserve scene ownership | Only change hierarchies when task explicitly requires + ownership-compatible |
| 46.3 | Single authority | No duplicate owners for movement, damage, global time, spawn/loot, action timing |
| 47.3–4 | Manual attack input | No passive/auto primary attacks |
| 47.6–7 | Central damage + PlayerMotor | All HP writes via DamageResolver; CharacterController motion sole positional owner |
| 47.8–11 | Action timelines | Deterministic combos; 1 Parry = 1 attack; Perfect Dodge needs threat; Unparryable bypasses Parry |
| 47.12–13 | Boss/Elite | Explicit HP phase gates; Poise independent of HP |
| 47.14–17 | Budgets / seeds / pools | Central spawn budgets; hierarchical deterministic seeds; off-screen spawn rules; full pool reset |
| 47.18–19 | Time vs presentation | **One** global `Time.timeScale` owner; presentation never becomes gameplay authority |
| 47.20 | Scope gate | No new major systems before Vertical Slice quality gates |

### Hitstop / Time Split (critical)
- **Global pause only:** `TimeScaleCoordinator` — Pause + Level-Up Draft (and explicit run pauses).
- **Combat feel:** `HitstopScheduler` — **per-actor** Animator/local slow; must **not** drive combat via global `Time.timeScale`.
- **Legacy:** `TimeEffectController` currently freezes global scale for hitstop → migrate away (T-30/T-31). Cinematic boss parry uses local 0.25×, not global freeze.

### Deterministic seed hierarchy
`RunSeed` → zone/chunk/encounter/loot sub-seeds via `SeedHierarchy` + `DeterministicRng`; persist `RunSeed` + `GeneratorVersion`.

---

## 2. Scene / Prefab Ownership (Current → Target)

### EndlessArena (P0 combat arena)
Scene is binary; ownership reconstructed from `EndlessArenaBuilder` + audit:

| Bucket | Current | Target |
|---|---|---|
| `--- ENVIRONMENT ---` | Courtyard / walls / floor | Keep scene-owned; no runtime replace |
| `--- MANAGERS ---` | `TimeEffectController`, `CombatSystem`(+`CombatResolver`,`ParryResolver`), `CombatImpactVfx`, `ProjectilePool`, `EndlessWaveDirector` | Add `TimeScaleCoordinator`, budgets, `AttackTokenDirector`, `WaveDirector`/`EncounterDirector`; evolve resolvers |
| `--- LIGHTING & CAMERA ---` | `Main Camera` + `SimpleIsometricCameraFollow` + `IsometricCameraShake` | Keep; extend via `CameraFeedbackController` / AspectGuard |
| `--- ENTITIES ---` | Instantiated `Player` from `Player_Canonical` | Scene-owned Player instance; never factory-spawn Player |
| `--- NAVIGATION ---` | `NavMeshSurface` | Keep; chunk streaming must maintain continuity |
| HUD | Present in project UI stack (not rebuilt by arena builder) | Scene-owned HUD canvas; remake via T-111 |
| `GameManager` | DDOL singleton (may live outside arena roots) | Split → `GameStateController` + `RunDirector` |

`SceneBootstrap` / `EntityFactory` = **empty stubs by design** (must not create Player/managers).

### Player prefabs (`Player.prefab`, `Player_Canonical.prefab`)
- **Root:** `CharacterController` + gameplay (`PlayerMotor`, `PlayerActionController`, `AttackController`, `DodgeController`, `ParryController`, `Health`, input, equipment, etc.).
- **Child `Visual`:** meshes / Animator / trails — OK under Root/Visual law.
- Arena builder prefers **`Player_Canonical`**. Remake consolidates combat onto Root (T-52/T-54/T-120).

### Illegal / non-central damage paths (T-63 / T-33)
No enemy `OnCollision*` body-damage found. **Bypass `CombatResolver` today** (must funnel into `DamageResolver`):
1. `EnemyAttackController` → direct `IDamageable.TakeDamage`
2. `Projectile` → direct `Health.TakeDamage`
3. `ArenaHazardZone` → direct TakeDamage (hazard OK; path wrong)
4. `EnemyArchetypeBehaviour` nested AoE DPS puddle → direct TakeDamage
5. `CombatSystem` fallback when resolver missing → direct TakeDamage
6. `TLSDebugMenu` cheats (diag-only; keep gated)

---

## 3. System Ownership & Migration Table

Disposition: **Keep** · **Refactor** · **Adapter** · **Replace**

### Core / Time / Save
| Legacy | v4.4 Owner | Disp. | Phase |
|---|---|---|---|
| `GameManager` | `GameStateController` + `RunDirector` | Refactor → split | T-32 |
| `GameState` | same enum/state machine | Refactor | T-32 |
| `SceneBootstrap` | scene ownership helper (still no GO spawn) | Keep/thin | T-32 |
| `TimeEffectController` | `TimeScaleCoordinator` (global) + `HitstopScheduler` (per-actor) | Adapter then strip | T-30/T-31 |
| `SaveSystem` | `SaveService` | Refactor/rename | T-39 |
| `ObjectPoolManager` / pools | `PoolManager` + reset/`SpawnGeneration` | Refactor | T-36 |
| `EntityFactory` | authorized spawn only (never Player) | Keep stub→wire | T-36/T-37 |

### Combat / Damage
| Legacy | v4.4 Owner | Disp. | Phase |
|---|---|---|---|
| `CombatResolver` | **`DamageResolver`** | Rename/Refactor | T-33 |
| `CombatCalculator` / `DamageInfo` / `DamageResult` | Damage stack | Refactor | T-33 |
| `CombatSystem` | thin facade → DamageResolver | Adapter | T-33 |
| `Health` | Player → `PlayerHealthComponent`; Enemy → `EnemyHealthPoise` | Refactor/split | T-34/T-35 |
| `StaggerComponent` | Poise path inside `EnemyHealthPoise` | Adapter→merge | T-35 |
| `HitboxController` / `Projectile` | AttackHitRegistry + DamageResolver only | Refactor | T-58 |
| `ParryResolver` / `ParryWindow` | `ParryDodgeController` stack | Refactor | T-54 |
| `AttackDefinitionSO` | `AttackComboSO` | Adapter then deprecate | T-10 |
| `CombatDirector` | **`AttackTokenDirector`** (+ spatial) | Refactor | T-38 |
| `IsometricCameraShake` | `CameraFeedbackController` consumer | Keep/Refactor | T-81 |

### Player
| Legacy | v4.4 Owner | Disp. | Phase |
|---|---|---|---|
| `PlayerMotor` | **sole positional authority** | Keep/Refactor | T-50 |
| `PlayerMovement` (if parallel) | deprecate | Replace | T-50 |
| `PlayerActionController` / `AttackController` / `PlayerAttack` | **`PlayerCombatController`** | Merge/Rename | T-52 |
| `ParryController` + `DodgeController` | **`ParryDodgeController`** | Merge | T-54/T-55 |
| `PlayerInputReader` | + `PlayerInputBuffer` | Refactor | T-53 |
| `PlayerFacingController` | aim/facing separation | Keep/Refactor | T-51 |

### AI / Encounters / World
| Legacy | v4.4 Owner | Disp. | Phase |
|---|---|---|---|
| `EnemyBrain` / movement / attack ctrl | Enemy AI + interrupt contract | Refactor | T-70/T-71 |
| `EnemyArchetypeBehaviour` | L1 archetypes; strip illegal DPS paths | Refactor | T-75/T-63 |
| `EndlessWaveDirector` | **`WaveDirector`** | Refactor | T-73 |
| `RoomEncounterController` | **`EncounterDirector`** | Refactor | T-73 |
| `RoomDefinitionSO` / `RunMapGenerator` / room graph | **`ChunkMetadata` + `ChunkMapGenerator` + `ChunkStreamingController`** | Replace (bridge during P1) | T-82–T-83 |
| `BossPhaseController` | keep; wire Wanara thresholds | Refactor | T-77 |

### Progression / Presentation / UI
| Legacy | v4.4 Owner | Disp. | Phase |
|---|---|---|---|
| `ExperienceSystem` / `CurrencyWallet` | XP gems + **Dinar** budgets | Refactor | T-90/T-91 |
| `PermanentUpgradeSystem` | `LoomMetaManager` | Refactor | T-96 |
| — | `BuildDraftManager`, `WeaponEvolutionResolver`, `LootEconomyManager`, `GreedBellController` | NEW | T-92–T-95 |
| Combat VFX / shake | `VFXController`, `CinematicActionController`, `AudioDirector`, `DialogueDirector` | NEW/Refactor | T-57/T-100–T-103 |
| HUD / menus | HUD stack + accessibility | Refactor/NEW | T-110–T-114 |

---

## 4. Codebase Conventions (T-01+ / T-10+)

### Folder layout
```
Assets/_Project/
  Scripts/   Core|Data|Combat|Player|Enemy|World|Systems|Presentation|UI|Camera|Diagnostics|Weapon
  ScriptableObjects/  Combat|Player|Enemy|Items|Progression|World|Narrative
  Data/      player|Combat|Enemies|Bosses|Economy|Levels|...   (.asset databases)
  Prefabs/   Player|Greybox|Combat|...
  Scenes/    EndlessArena, MainMenu, Hub/run (later)
  Art/       GreyboxMaterials (M_Grey/Red/Yellow/Green/Blue)
Assets/Editor/   Generate*.cs MenuItems only for SO DBs
```
Namespaces: `TheLastSasak.<Domain>` (e.g. `.Combat`, `.Player`, `.Enemy`, `.World`, `.Systems.Save`, `.Data`, `.UI.*`). Legacy global classes: wrap/rename gradually — **do not mass-move in one task**.

### ScriptableObject menus
Standardize new assets under **`The Last Sasak/<Domain>/...`**. Legacy `TLS/...` / `TheLastSasak/...` / `Kasantara/...` remain until generators rewrite them. **Never** hand-create SO DBs via MCP — `[MenuItem]` only.

### Core contracts (extend; don't fork)
- **Events:** `GameEvents` (+ payloads) — keep ClearAll on domain reload; add chunk/draft/budget events as needed; deprecate room-only events when chunk pipeline lands.
- **Damage:** `IDamageable.TakeDamage` callable **only** from `DamageResolver` (gameplay). Diagnostices may remain explicit.
- **Pooling:** `IPoolable` full state reset + generation token (T-11/T-36).
- **Identity:** `EntityRuntimeToken`, `AttackInstanceId`, `AttackHitRegistry` (T-11).
- **Prefabs:** Root = logic/physics/refs; Visual = mesh/Animator/VFX only.

---

## 5. Zero-Broken-Compile Strategy

1. **One authority cutover per task** — ship Adapter that forwards old API → new owner; delete old path only after grep shows zero gameplay callers.
2. **Never dual-write HP** — while migrating, either all paths go through resolver or temporarily keep `CombatResolver` name as type alias/`[Obsolete]` subclass of `DamageResolver`.
3. **Preserve MonoBehaviour script GUIDs** on rename when possible (same file rename) so prefab/scene refs survive.
4. **Enum changes:** append values / obsolete aliases; avoid reordering serialized ints; regenerate SOs via MenuItem after taxonomy lock (T-01).
5. **No parallel managers** with the same duty (two time owners, two spawn directors, etc.).
6. **Don't runtime-spawn** Player/Camera/HUD/managers to “fix” missing refs — fix the scene/prefab in Editor steps.
7. **Compile gate:** after every task, project must compile; incomplete features behind clearly disabled components are OK; `// TODO` stubs are not.
8. **Prefabs last in a phase** — logic + adapters first; mass prefab rewires in T-120–T-122.

---

## 6. T-00 Audit Snapshot
- Ownership documented for EndlessArena buckets + Player Root/Visual.
- Body-contact: **no** enemy collider contact damage found; **five** non-resolver damage writers listed above.
- Biggest invariant gaps today: global hitstop via `TimeEffectController`, non-central damage writers, room-graph vs future chunk pipeline, `GameManager` mixed duties.

---

## 7. T-02 Rename vs Wrap Decision Matrix (LOCKED for P0)

**Code mirror:** `TheLastSasak.Core.SystemOwnershipMap` (`Assets/_Project/Scripts/Core/SystemOwnershipMap.cs`).  
**Rule:** Do **not** add parallel MonoBehaviours of the same duty mid-P0. Follow Kind + TrackerTaskId. Thin wrappers land only in the owning task.

| Legacy | v4.4 Target(s) | Kind | Task | Prefab-safe cutover |
|---|---|---|---|---|
| `GameManager` | `GameStateController` + `RunDirector` | **SplitExtract** | T-32 | Rename `GameManager`→`GameStateController` **in-place** (keep `.meta` GUID). **NEW** `RunDirector` for RunSeed / begin-end run. Temp facade OK until callers move. |
| `TimeEffectController` | `TimeScaleCoordinator` + `HitstopScheduler` | **SplitExtract** → Adapter strip | T-30 / T-31 | **NEW** both. Legacy becomes **AdapterWrap** (pause→coordinator, hitstop→scheduler) then strip global hitstop. Sole `Time.timeScale` owner = coordinator. |
| `CombatResolver` | `DamageResolver` | **RenameInPlace** | T-33 | Rename class/file; keep script GUID. `CombatSystem` may AdapterWrap. |
| `SaveSystem` | `SaveService` | **RenameInPlace** | T-39 | Same GUID; namespace stays `TheLastSasak.Systems.Save`. |
| `ObjectPoolManager` | `PoolManager` | **RenameInPlace** | T-36 | Same GUID; clarify role + SpawnGeneration / `IPoolable` reset. |
| `CombatDirector` | `AttackTokenDirector` (+ spatial) | **SplitExtract** | T-38 | **NEW** token director. Spatial stays on legacy briefly as AdapterWrap — never two token owners. |
| `EndlessWaveDirector` | `WaveDirector` | **RenameInPlace** | T-73 | Same GUID for EndlessArena. Consumes `EnemySpawnBudget` (T-37); not a second hard-cap owner. |
| `RoomEncounterController` | `EncounterDirector` | **ReplaceBridge** | T-73 | **NEW** EncounterDirector; room controller bridges during room→chunk, then retire. |

### §41 owners with no T-02 bullet (still scaffolded)
| Target | Kind | Task |
|---|---|---|
| `PlayerMotor` | Keep (sole move authority) | T-50 |
| `PlayerCombatController` | SplitExtract from action/attack stack | T-52 |
| `ParryDodgeController` | SplitExtract merge Parry+Dodge | T-54 |
| `PlayerHealthComponent` / `EnemyHealthPoise` | AdapterWrap / ReplaceBridge from `Health` | T-34 / T-35 |
| `EnemyBrain` | Keep | T-70 |
| `EnemySpawnBudget` (+ projectile/loot budgets) | NewAuthority | T-37 |
| `ChunkMapGenerator` / `ChunkStreamingController` / `SpatialGrid2D` | ReplaceBridge / New | T-82 / T-83 / T-40 |
| `BuildDraftManager`, `WeaponEvolutionResolver`, `LootEconomyManager`, `LoomMetaManager` | New / Adapter / Rename | T-91–T-96 |
| `CameraFeedbackController`, `CinematicActionController`, `VFXController`, `AudioDirector`, `DialogueDirector` | Adapter / New | T-81, T-100–T-103 |

### §46.3 exclusive duty → canonical owner
| Duty | Owner type name |
|---|---|
| Player movement | `PlayerMotor` |
| Damage | `DamageResolver` |
| Global time scale | `TimeScaleCoordinator` |
| Enemy spawning (cap) | `EnemySpawnBudget` |
| Projectile spawning (cap) | `ProjectileSpawnBudget` |
| Loot spawning (cap) | `LootSpawnBudget` |
| Action timing | `PlayerCombatController` (`HitstopScheduler` = presentation only) |

### Serialization / compile-safe rules for downstream tasks
1. **RenameInPlace:** rename `.cs` + class; **never** delete/recreate `.meta` (GUID = prefab/scene binding).
2. **SplitExtract:** rename the primary MB first; add extracted components as **new** types; optional temporary facade methods on the renamed type.
3. **AdapterWrap:** keep legacy type compiling; forward to new owner; `[Obsolete]` + grep-zero before delete.
4. **ReplaceBridge:** new authority is source of truth; legacy only translates room/chunk until P1 bridge removed.
5. **No dual `Time.timeScale` writers** and **no dual HP writers** during any partial cutover (see §5).
