# MASTER DESIGN BIBLE v4.4
# THE LAST SASAK: UNKNOWN LAND

**Final Consolidated Specification & Prototype Validation Edition**

**Studio:** Kasantara Studio — Class 11 Project 2  
**Document Date:** 2 December 2026  
**Target Demo Day:** 10 January 2027  
**Production Window:** 39 Days  
**Engine:** Unity 6 LTS  
**Platform:** Windows PC — Single Player  
**Genre:** Isometric Hack-and-Slash Action Roguelite / Horde Survival  
**Visual Direction:** Dark Fantasy 3D Stylized — Nusantara-Inspired  
**Document Status:** Consolidated Implementation Baseline

---

# DOCUMENT GOVERNANCE

## 0.1 Purpose

This document defines the complete design, gameplay, technical architecture, progression, presentation, and production requirements for *The Last Sasak: Unknown Land*.

It serves as the primary source of truth for:

- Game designers.
- Gameplay programmers.
- Technical artists.
- 3D artists and animators.
- UI/UX designers.
- Audio designers.
- QA testers.
- Unity AI coding agents.

All implementation decisions must follow this document unless a formally approved revision explicitly changes an existing requirement.

The objective of v4.4 is not to expand the original concept. It is to consolidate the existing design into a consistent, testable, and implementable specification.

## 0.2 Requirement Classification

Every specification uses one of three classifications.

### [LOCK] — Mandatory Design Contract

A non-negotiable requirement.

- Must be implemented as specified.
- Cannot be changed through informal implementation decisions.
- Must pass its associated validation criteria.
- Any modification requires an explicit design revision.

### [TUNING] — Prototype Baseline

An initial value intended for measurable testing.

- Must have an initial implementation.
- May be adjusted through gameplay testing and profiling.
- Changes must be documented.
- Must not contradict [LOCK] requirements.

### [DEFERRED] — Outside Current Production Scope

A feature or implementation detail intentionally postponed.

- Must not be implemented before the required production milestone.
- Must not delay P0 or P1 objectives.
- May be reconsidered after the Vertical Slice has passed its Quality Gates.

## 0.3 Source of Truth

When multiple documents or implementation instructions disagree, use this priority:

1. Latest approved Master Design Bible.
2. Approved technical specifications.
3. Approved implementation documentation.
4. Existing source code and Unity scene configuration.
5. Informal discussions or AI-generated suggestions.

Existing code is not automatically correct merely because it already exists.

An implementation that contradicts the Master Design Bible must be identified and reviewed rather than silently accepted.

---

# PART I — GAME IDENTITY AND DESIGN PILLARS

# 1. GAME OVERVIEW

## 1.1 High Concept

*The Last Sasak: Unknown Land* is a single-protagonist, isometric hack-and-slash action roguelite set in a dying version of Sumbawa, within a dark fantasy interpretation of Nusantara.

Players fight through increasingly dangerous encounters against creatures corrupted by asphalt, rust, and industrial decay known as **Wisha Karat**.

The protagonist seeks the legendary **Tirta Kamandalu**, an ancient relic connected to a tragic cycle of time, love, sacrifice, and the corruption of the land.

The experience combines:

- Responsive manual hack-and-slash combat.
- Horde survival and crowd positioning.
- Precision-based defensive mechanics.
- Elite and boss encounters.
- Roguelite build development.
- Procedural room composition.
- Nusantara-inspired weapons, artifacts, and mythology.
- Environmental storytelling and fragmented memories.

## 1.2 Core Gameplay Loop

The primary gameplay loop is:

1. Enter a procedurally assembled zone.
2. Fight enemy encounters.
3. Collect XP, Dinar, and progression rewards.
4. Select upgrades through Level-Up Drafts.
5. Visit special rooms, vendors, and progression altars.
6. Strengthen the current build.
7. Defeat elite encounters and survive escalating threats.
8. Reach the final boss.
9. Defeat Patih Wanara.
10. Receive permanent progression rewards or lose temporary run progression upon death.

The experience must maintain a continuous relationship between combat, progression, exploration, and narrative.

## 1.3 Core Design Pillars

### Pillar A — Deliberate Solo Combat

The protagonist is always the center of the combat experience.

Every attack, defensive action, and upgrade must reinforce the player's individual agency.

### Pillar B — Readable Horde Pressure

Large enemy populations create pressure through positioning, area control, and coordinated attack opportunities rather than unavoidable body collisions.

### Pillar C — Precision Defensive Mechanics

Parry and Dodge must reward timing and threat recognition.

Defensive rewards cannot be granted merely because a button was pressed.

### Pillar D — Meaningful Build Development

Weapons, Jampi, Stamps, Armor, Artifacts, and Anomaly interactions must create distinguishable combat builds.

### Pillar E — Fair Procedural Encounters

Procedural generation must create variation without compromising navigability, visibility, combat fairness, or progression consistency.

### Pillar F — Distinctive Nusantara Identity

The game's identity must remain recognizable through its environments, weapons, mythology, sound design, architecture, and narrative.

---

# 2. NON-NEGOTIABLE DESIGN LAWS

## 2.1 Single Playable Protagonist [LOCK]

Exactly one player-controlled character may participate in the combat arena.

The game must not introduce:

- Character switching.
- Secondary playable characters during combat.
- AI combat companions.
- Off-field partner attacks.
- Cooperative combat systems.

The protagonist's partner may appear through:

- Prologue sequences.
- Dialogue.
- Flashbacks.
- Environmental storytelling.
- Cinematic scenes.
- Memory fragments.

## 2.2 Two-Layer Combat Separation [LOCK]

Combat is divided into two distinct systems.

**Layer 1 — Horde Combat**

Designed around ordinary enemies.

Primary mechanics:

- Positioning.
- Wide attacks.
- Crowd separation.
- Kill chains.
- XP collection.
- Area control.
- Continuous movement.

Ordinary enemies primarily pressure the player through population and positioning.

**Layer 2 — Precision Combat**

Designed around Elite enemies and Bosses.

Primary mechanics:

- Telegraph recognition.
- Perfect Parry.
- Perfect Dodge.
- Guard/Poise destruction.
- Counter opportunities.
- Attack commitment.
- Boss-specific defensive mechanics.

Elite and Boss encounters must reward mechanical understanding rather than indiscriminate attack spam.

## 2.3 Zero Body-Contact Damage [LOCK]

Enemy body colliders never directly damage the player.

Enemy contact must not produce unavoidable damage.

Ordinary enemies use soft crowd-separation steering to prevent permanent body blocking.

All direct enemy damage must originate from:

- A validated Active Hitbox.
- A valid projectile.
- A specifically authorized environmental hazard.

Every attack must be associated with a valid Attack Token or an explicitly defined projectile authorization.

## 2.4 Scene and Prefab Ownership [LOCK]

Core scene objects must be explicitly provided by their scenes or prefabs.

These include:

- Player.
- Main floor and base environment.
- Main camera.
- HUD.
- Core managers.
- Scene-level gameplay infrastructure.

Runtime scripts must not delete, recreate, or replace these core hierarchies.

Runtime generation is limited to explicitly authorized systems:

- Map chunks.
- Enemies.
- Projectiles.
- Loot.
- Temporary encounter objects.

## 2.5 Visual and Audio Readability [LOCK]

Every combat threat must be readable through a combination of:

- Color.
- Shape.
- Animation.
- Timing.
- Audio.

Color must never be the only indicator of attack classification.

Audio concurrency must remain controlled during large encounters.

---

# 3. REFERENCE DESIGN FILTER

The following references define the selected design influences.

| Reference | Adopted Design Principles | Explicitly Excluded |
|---|---|---|
| Zenless Zone Zero | Localized hitstop, hit flash, directional camera kick, camera trauma, precise parry, boss counter presentation, Guard/Poise | Character rotation, quick swap, team assist, partner combat |
| HoloCure | Continuous wave escalation, Level-Up Draft, Reroll, Eliminate, Weapon Evolution, risk-versus-reward events | Passive automatic player attacks, unreadable projectile spam |
| Hades I & II | Solo progression, boss dialogue, Guard/Poise gating, enemy archetypes, escalating difficulty modifiers | Magick management, separate sprint and dash, automatic jumping |
| Minecraft Dungeons | Isometric readability, clear 3D silhouettes, four armor visual slots, active artifacts, equipment-based builds | Multiplayer systems, team aggro, large equipment inventory |

These references are design inspiration, not implementation templates.

No reference-specific feature may override the game's established design laws.

---

# PART II — PLAYER CONTROL AND COMBAT

# 4. PLAYER MOVEMENT AND AIMING

## 4.1 Position Ownership [LOCK]

Unity's CharacterController is the sole authority responsible for player positional movement.

All player displacement must be routed through:

`CharacterController.Move()`

The following are prohibited for player positional ownership:

- Rigidbody-based parallel movement.
- Animator Root Motion movement.
- Direct Transform translation from independent gameplay systems.

Other systems may request movement through PlayerMotor, but must not independently modify the player's world position.

## 4.2 Grounding and Gravity

The player does not have a Jump action.

The PlayerMotor must implement:

- Ground detection.
- Vertical velocity management.
- Downward ground adhesion.
- Slope validation.
- Step handling.
- Collision-aware movement.

Baseline parameters:

| Parameter | Baseline |
|---|---:|
| Gravity acceleration | -9.81 m/s² |
| Maximum slope | 45° |
| Jump | Disabled |
| Ground-stick velocity | [TUNING] |
| Step Offset | [TUNING] |
| Skin Width | [TUNING] |
| Minimum Move Distance | [TUNING] |

Gravity is acceleration, not a constant downward displacement.

When airborne, vertical velocity must be integrated over time.

When grounded, the controller may apply a small downward ground-stick velocity to maintain contact with the terrain.

`CharacterController.isGrounded` and collision flags must be used appropriately.

## 4.3 Movement Input [LOCK]

Supported movement:

- WASD.
- Left Gamepad Stick.

Movement occurs on the XZ plane.

Eight-direction input is normalized to prevent diagonal movement from exceeding the intended movement magnitude.

`MovementVector.magnitude <= 1.0`

## 4.4 Movement Baseline [TUNING]

| Parameter | Value |
|---|---:|
| Top Speed | 7.5 m/s |
| Acceleration Time | 0.05 s |
| Deceleration Time | 0.06 s |

These values must be validated through actual character movement testing.

## 4.5 Facing and Movement Separation [LOCK]

Facing Direction and Movement Direction are independent.

The character may:

- Walk backward while facing forward.
- Strafe while aiming at a target.
- Move diagonally while maintaining attack orientation.

A 2D Directional Blend Tree must support locomotion relative to Facing Direction.

Attack direction must follow Aim Direction.

## 4.6 Aiming [LOCK]

**Mouse Aiming**

The mouse position is projected onto a horizontal aiming plane near the player's waist height.

The system must use a camera raycast against the appropriate aiming plane or ground surface.

**Gamepad Aiming**

The Right Stick controls Aim Direction.

Baseline:

- Dead Zone: 0.15.
- Soft Aim Assist Cone: 15°.

Aim Assist must not automatically reverse attacks toward enemies behind the player.

## 4.7 Badik Micro-Lunge [LOCK]

The Badik weapon may use a limited forward micro-lunge.

Constraints:

- Maximum target angle: 45°.
- Maximum target distance: 2.2 m.
- Target must be in front of the player.
- Targets behind the player must never be selected.

---

# 5. DASH AND PERFECT DODGE

## 5.1 Dash Specification

Dash is a movement and defensive action.

Baseline:

| Parameter | Value |
|---|---:|
| Distance | 4.5 m |
| Duration | 0.28 s |
| I-Frames | 0.18 s |
| Reuse Lockout | 0.25 s |
| Input Buffer | 0.12 s |

Dash displacement must be handled by PlayerMotor.

Collision detection must use capsule-based movement validation.

Dash must stop or shorten when a wall, pillar, or other blocking obstacle prevents further movement.

## 5.2 I-Frames and Perfect Dodge Separation [LOCK]

I-Frames and Perfect Dodge are separate systems.

**I-Frames** determine whether the player can receive direct damage.

**Perfect Dodge Validation** determines whether a defensive counter opportunity is earned.

A Dash performed in empty space must never grant a Perfect Dodge reward.

## 5.3 Perfect Dodge Validation

The system must evaluate whether a valid enemy attack would have intersected the player's hurtbox if Dash I-Frames had not been active.

The validation must use the actual attack's geometry and timing.

Baseline validation window: 0.10 s before or around the expected impact.

A successful validation creates:

`CounterOpportunity`

Duration: 0.40 s.

The player must manually press Attack during this window.

Successful activation executes:

`DodgeCounterSlash`

Damage multiplier: 1.50x.

If the player does not attack before expiration, the opportunity is discarded.

## 5.4 Environmental Damage Exception [LOCK]

Dash I-Frames protect against direct enemy attacks, including Parryable and Unparryable attacks.

Environmental hazards use separate damage rules.

A hazard may still damage the player after Dash I-Frames end if the player remains inside the dangerous area.

---

# 6. UNIFIED ACTION TIMELINE

## 6.1 Core Principle [LOCK]

All player attack phases must use one deterministic action timeline controlled by PlayerCombatController.

The Animator is a visual representation of gameplay state.

It must not independently determine damage, attack validity, or cancel availability.

Normalized progress:

`ActionProgress = ElapsedActionTime / TotalActionDuration`

## 6.2 AttackComboSO

Each attack definition is stored in an AttackComboSO ScriptableObject.

| Field | Type | Purpose |
|---|---|---|
| attackID | string | Unique attack identifier |
| attackCategory | enum | Light, Heavy, Parry Counter, Dodge Counter, Cinematic Counter |
| totalActionDuration | float | Total action duration in real seconds |
| startupRange | Vector2 | Normalized startup interval |
| activeRange | Vector2 | Normalized hitbox interval |
| comboTransitionRange | Vector2 | Valid follow-up input interval |
| cancelToDashRange | Vector2 | Dash cancellation interval |
| cancelToParryRange | Vector2 | Parry cancellation interval |
| damageMultiplier | float | HP damage multiplier |
| poiseMultiplier | float | Poise damage multiplier |
| lungeDistance | float | Authorized movement during attack |
| hitstopDuration | float | Per-target hitstop |
| traumaAmount | float | Camera trauma contribution |

## 6.3 Controlled Cancel Rules

**Light Attack**

- Dash cancel begins after the first 20% of the post-active interval.
- Parry cancel follows the same minimum recovery requirement.
- Combo input is accepted only during comboTransitionRange.

**Heavy Finisher**

- Dash cancel becomes available only after Active Range has ended.
- Parry cancel remains locked until the full action completes.
- This preserves Heavy Finisher commitment.

The action timeline is the authority for all these decisions.

## 6.4 Attack Multipliers

| Attack Type | Damage Multiplier |
|---|---:|
| Light Attack | 1.00x |
| Heavy Finisher | 1.45x |
| Dodge Counter | 1.50x |
| Parry Counter | 1.60x |
| Cinematic Boss Parry | 2.20x |

Baseline Poise multipliers:

| Attack Type | Poise Multiplier |
|---|---:|
| Light Attack | 1.00x |
| Heavy Finisher | 1.50x |
| Other counters | Defined by attack-specific SO |

## 6.5 Local Time Synchronization

All action progress must use a consistent time domain.

Normal combat uses gameplay time.

Localized cinematic actions use a controlled local-time system.

A time-domain transition must preserve the action's intended real-time duration and must not cause the Animator, Action Timeline, and Motor to drift apart.

---

# 7. ATTACK HIT REGISTRY AND POOL IDENTITY

## 7.1 Attack Instance Identity [LOCK]

Every attack execution creates a unique AttackInstanceID.

Each attack stores a collection of already-hit entity identities.

A normal attack may damage the same entity only once per AttackInstanceID.

## 7.2 EntityRuntimeToken

Each pooled enemy receives an identity containing:

- ActorID.
- SpawnGeneration.

SpawnGeneration increments every time the entity is activated from its pool.

Conceptual structure:

```csharp
public readonly struct EntityRuntimeToken
{
    public readonly uint ActorId;
    public readonly uint SpawnGeneration;
}
```

Equality must compare both fields.

Hash codes may accelerate lookup but must never be treated as guaranteed unique identifiers.

The Hit Registry must use a type-safe equality implementation.

This prevents a recycled enemy from inheriting hit history from its previous lifetime.

---

# 8. PARRY SYSTEM

## 8.1 Parry Activation [LOCK]

One Parry activation processes a maximum of one incoming attack.

After processing a successful Perfect Parry or Normal Guard, the activation ends.

A multi-hit attack requires a new Parry input for each individual hit.

## 8.2 Parry Timeline

Baseline:

| Phase | Duration |
|---|---:|
| Startup | 0.03 s |
| Perfect Parry Window | 0.12 s |
| Normal Guard Window | 0.13 s |
| Whiff Recovery | 0.28 s |
| Counter Opportunity | 0.40 s |

These values are [TUNING].

## 8.3 Attack Classification

| Threat | Perfect Parry | Normal Guard |
|---|---|---|
| Standard Parryable Melee | Zero damage, 2.5x Poise Damage, Counter Opportunity | 70% damage reduction, no counter |
| Reflectable Projectile | Reflects projectile for 150% original damage | Destroys projectile, 70% damage reduction |
| Cinematic Boss Attack | Localized Cinematic Boss Parry | 70% damage reduction, no cinematic counter |
| Unparryable Attack | Bypasses Parry | Bypasses Guard |
| Environmental Hazard | Cannot be parried | Cannot be guarded |

## 8.4 Telegraph Classification

**Parryable**

- Orange-gold.
- Four-point star indicator.
- High-pitched audio cue.

**Cinematic Boss Opportunity**

- Bright gold.
- Resonance ring.
- Distinct high-pitched audio cue.

**Unparryable**

- Deep red or purple.
- Clearly defined geometric ground warning.
- Unlit or emissive warning shader.
- Fully visible before impact.

## 8.5 Counter Activation

Perfect Parry creates a 0.40-second Counter Opportunity.

The player must manually attack to execute the counter.

Parry Counter damage multiplier: 1.60x.

A Perfect Parry does not automatically perform the counterattack.

---

# 9. LOCALIZED CINEMATIC BOSS PARRY

## 9.1 Core Behavior [LOCK]

A successful Cinematic Boss Parry triggers a localized presentation effect.

Only the player and affected boss are slowed.

Baseline:

| Parameter | Value |
|---|---:|
| Local Time Scale | 0.25x |
| Real-Time Duration | 0.18 s |
| Camera Zoom | 12% |
| Counter Damage | 2.20x |
| Core Counter Invulnerability | 0.25 s |

## 9.2 Ownership

CinematicActionController owns the localized action.

It synchronizes:

- Player Animator.
- Boss Animator.
- Player Action Timeline.
- Boss Action Timeline.
- Player Motor.
- Boss Motor.

The following remain at normal speed:

- Horde AI.
- WaveDirector.
- AttackTokenDirector.
- UI.
- Environmental systems not directly involved in the cinematic action.

Camera Zoom runs in unscaled time.

## 9.3 Time Scale Restrictions

TimeScaleCoordinator is the only system permitted to modify global `Time.timeScale`.

It owns:

- Pause.
- Level-Up Draft.
- Other explicitly authorized global pause states.

CinematicActionController must never use global time scale to simulate localized slowdown.

Coroutine delays associated with cinematic presentation must use the appropriate real-time mechanism.

---

# 10. INPUT BUFFER AND ACTION PRIORITY

## 10.1 Input Buffer [LOCK]

Only one buffered action may exist at a time.

Baseline expiration: 0.15 s.

The buffer is cleared when:

- Player dies.
- Player enters mandatory knockdown.
- Player changes scene.
- A state transition explicitly invalidates the buffered action.

## 10.2 Action Priority

At most one new player action may be executed per frame.

Priority:

1. Death / Game Over.
2. Mandatory Hit Reaction.
3. Localized Cinematic Boss Parry.
4. Dash.
5. Parry.
6. Counter Opportunity.
7. Attack / Combo.
8. Locomotion.

Higher-priority actions may invalidate lower-priority buffered requests.

---

# 11. DAMAGE RESOLUTION

## 11.1 Centralized DamageResolver [LOCK]

All HP damage must pass through DamageResolver.

No weapon, enemy, projectile, artifact, or environmental script may independently subtract health from a target.

Damage audit stages:

`Source → Base Damage → Attack Multiplier → Additive Bonuses → Critical → Target State → Resistance → Boss Phase → Final Damage`

Formula:

`FinalDamage = BaseWeaponDamage × A × (1 + ΣAdditiveBonuses) × C × S × R_target × P_boss`

Where:

- A = Attack Multiplier.
- C = Critical Multiplier.
- S = Target State Multiplier.
- R_target = Target Type / Element Modifier.
- P_boss = Boss Phase Modifier.

## 11.2 Target State Multiplier

Stun and Backstab are non-stacking.

Use the highest applicable multiplier.

| Target State | Multiplier |
|---|---:|
| Normal | 1.00x |
| Stunned | 1.50x |
| Backstab | 1.50x |

## 11.3 Tirta Suci Target Modifier

A Wisha Karat target carrying Tirta Suci receives:

`R_target = 1.15`

Otherwise:

`R_target = 1.00`

The modifier exists only while the relevant Mark is active.

## 11.4 Boss Health Threshold Gate

Boss phase transitions must use explicit health thresholds.

For Patih Wanara:

`Phase 2 Threshold = 50% Max HP`

When incoming damage would cross the threshold:

1. Clamp the applied damage to the remaining HP above the threshold.
2. Set Boss HP exactly to the threshold.
3. Enter Phase Transition.
4. Disable damage reception during the transition.
5. Execute the phase transition animation and state changes.
6. Restore damage reception after the new phase becomes active.

A Boss must never die from damage crossing a mandatory phase threshold.

The old 0.5x transition damage multiplier is not a substitute for this system.

## 11.5 Player Health Baseline

| Parameter | Value |
|---|---:|
| Base Max HP | 100 |
| Post-Hit Direct Damage Grace | 0.45 s |
| Environmental Hazard Tick Interval | 0.75 s |

Environmental damage uses a separate source policy.

## 11.6 Player Damage Queue

All incoming damage events must pass through one serialized player damage-resolution path.

Required validation:

1. Is the player dead?
2. Is the incoming source valid?
3. Is the player in Dash I-Frames?
4. Is direct-hit grace active?
5. Is the damage eligible to interact with Shield?
6. Is the damage an environmental hazard?
7. Has this source already resolved within its authorized damage window?

The system must prevent multiple same-frame direct attacks from bypassing the player's grace period.

A single serialized resolution path must establish the first accepted hit before later direct-hit events are processed.

## 11.7 Shield Interaction

Shield absorbs eligible damage before HP.

Shield does not grant invulnerability.

Baseline Perisai Sasak:

- 35 Shield HP.
- 4.0-second duration.

Rules:

- Damage is absorbed by Shield first.
- Remaining damage affects HP only if Shield is depleted.
- Fully absorbed damage may still produce impact feedback.
- Shield does not automatically remove status effects.
- Shield does not grant automatic hit immunity.
- Unused Shield HP expires when the duration ends.
- Environmental damage follows its explicit damage-source rules.

---

# 12. POISE DAMAGE

## 12.1 Separate HP and Poise Resolution [LOCK]

HP damage and Poise damage must be calculated independently.

A successful attack may produce:

- HP Damage.
- Poise Damage.
- Both.

The Poise calculation must not depend on the HP damage result unless a specific mechanic explicitly requires it.

Formula:

`FinalPoiseDamage = BaseWeaponPoiseDamage × AttackPoiseMultiplier × WeaponPoiseModifier × MarkModifier`

Critical HP damage does not automatically increase Poise Damage.

## 12.2 Poise Multipliers

Baseline:

| Attack | Multiplier |
|---|---:|
| Light | 1.00x |
| Heavy Finisher | 1.50x |
| Parry Counter | Defined in attack data |
| Dodge Counter | Defined in attack data |
| Cinematic Boss Parry | Defined in attack data |

## 12.3 Enemy Poise

Ordinary enemies have no visible Guard/Poise meter.

Elite and Boss enemies use EnemyHealthPoise.

When Poise reaches zero:

- Enter Guard Break / Stunned.
- Disable additional Poise reduction during Stun.
- Apply 1.50x target-state HP damage.
- End the Stun after its configured duration.
- Restore Poise to maximum.

Baseline:

| Parameter | Value |
|---|---:|
| Stun Duration | 3.0 s |
| Partial Poise Recovery Delay | 4.0 s |
| Poise Recovery Rate | 15 Poise/s |

Poise begins recovering only after the configured delay without further Poise damage.

---

# PART III — WEAPONS AND PLAYER BUILD

# 13. WEAPON DEFINITIONS

## 13.1 Vertical Slice Weapons

The initial weapon specifications are:

| Parameter | Keris — Pusaka Sukarara | Kujang — Crescent Blade |
|---|---:|---:|
| Base HP Damage | 18 | 34 |
| Base Poise Damage | 12 | 32 |
| Critical Chance | 15% | 10% |
| Critical Multiplier | 1.50x | 1.60x |
| Attack Range | 2.4 m | 3.1 m |
| Attack Angle | 85° | 180° |
| Combo Hits | 5 | 3 |
| Total Combo Duration | 1.65 s | 1.75 s |

## 13.2 Keris Combat Identity

Keris is the precision-oriented weapon.

Characteristics:

- Faster combo.
- More frequent attack opportunities.
- Better precision.
- Narrower attack area.
- Better single-target pressure.
- Fifth-hit wind projectile.

The fifth attack releases a straight wind wave with a baseline range of 4.5 m.

## 13.3 Kujang Combat Identity

Kujang is the heavy crowd-control weapon.

Characteristics:

- Higher base damage.
- Higher Poise Damage.
- Wider attack coverage.
- Stronger crowd-clearing potential.
- Slower action commitment.
- Third-hit ground slam.

The third attack produces a ground impact with a baseline radius of 2.8 m.

## 13.4 Weapon Balance Validation

Theoretical baseline combo damage:

**Keris**

`(4 × 18) + (18 × 1.45) = 98.1`

`98.1 / 1.65 = 59.45 theoretical DPS`

Expected critical factor:

`1 + (0.15 × 0.50) = 1.075`

Expected theoretical DPS:

`63.9`

**Kujang**

`(2 × 34) + (34 × 1.45) = 117.3`

`117.3 / 1.75 = 67.03 theoretical DPS`

Expected critical factor:

`1 + (0.10 × 0.60) = 1.06`

Expected theoretical DPS:

`71.1`

These are theoretical uninterrupted single-target values, not guaranteed gameplay DPS.

They exclude:

- Missed attacks.
- Enemy movement.
- Recovery windows.
- Hit reactions.
- Counter opportunities.
- Weapon upgrades.
- Anomaly effects.
- Target defenses.

Balance must be evaluated through actual encounter tests.

The intended distinction is:

| Keris | Kujang |
|---|---|
| Precision | Wide Cleave |
| Fast Combo | Heavy Combo |
| Single-Target Pressure | Crowd Clearing |
| Frequent Action Opportunities | Greater Commitment |
| Controlled Hit Placement | Strong Poise Pressure |

Neither weapon should become universally superior.

---

# 14. ARMOR SYSTEM

## 14.1 Armor Slots [LOCK]

Four visual armor slots:

1. Head.
2. Chest.
3. Thigh.
4. Legs.

Each slot has exactly one Main Affix.

## 14.2 Baseline Affixes

| Slot | Main Affix | Baseline |
|---|---|---:|
| Head | Critical Chance | +12% |
| Chest | Maximum HP | +25 |
| Thigh | Dash Lockout Reduction | -15% |
| Legs | Movement Speed | +12% |

Each armor slot must have a distinct affix category.

Duplicate category stacking is restricted.

Maximum combined bonus within the same category: +40%.

Final values are subject to testing.

## 14.3 Armor Ownership

Armor selection and upgrades occur in the Hub before a run.

Armor must not be treated as an in-run random equipment replacement system unless explicitly introduced in a later revision.

---

# 15. ACTIVE ARTIFACTS

## 15.1 Artifact Slots [LOCK]

The player has two Active Artifact slots.

Cooldown starts immediately when the artifact is successfully activated.

## 15.2 Gendang Beleq

Baseline:

| Parameter | Value |
|---|---:|
| Cooldown | 14 s |
| Radius | 5.5 m |
| HP Damage | 45 |
| Ordinary Enemy Stop | 2.5 s |
| Elite/Boss Poise Damage | 90 |

Gendang Beleq creates a sound-wave explosion.

It must not automatically grant a free Boss Stun.

## 15.3 Perisai Sasak

Baseline:

| Parameter | Value |
|---|---:|
| Cooldown | 18 s |
| Shield HP | 35 |
| Duration | 4.0 s |

Perisai Sasak creates a temporary protective shield.

It follows the Shield Interaction rules defined in Section 11.7.

## 15.4 Artifact Input Mapping [LOCK]

Keyboard and Mouse:

- Artifact 1: `1`
- Artifact 2: `2`

Gamepad:

- Artifact 1: `LB`
- Artifact 2: `RB`

## 15.5 Artifact Interruption Policy

Artifact activation is an explicit player action and must be processed by the central input-priority system.

Baseline policy:

| Current State | Artifact Activation |
|---|---|
| Locomotion | Allowed |
| Light Attack | Allowed only through an authorized cancel transition |
| Heavy Finisher | Rejected until action recovery permits activation |
| Dash | Rejected |
| Parry | Rejected |
| Mandatory Hit Reaction | Rejected |
| Knockdown | Rejected |
| Death | Rejected |
| Cinematic Boss Parry | Rejected |

Artifact activation uses an explicit activation state.

The system must never silently interrupt an action without an approved transition.

The initial animation implementation may use Upper Body or Full Body presentation according to the artifact's animation requirements, but its gameplay timing remains controlled by the action system.

---

# 16. ANOMALY SYSTEM

## 16.1 Mark Rules [LOCK]

Each target may hold a maximum of one active Anomaly Mark.

Baseline Mark duration: 5.0 s.

Rules:

- Same element refreshes the existing Mark.
- Different element triggers Disorder.
- Both participating Marks are consumed.
- Each target receives a 3.0-second Disorder Lockout.

## 16.2 Element Definitions

### Bara

Damage over Time:

- 6 HP damage per second.
- 4.0-second duration.
- Does not stack.

### Petir

Chain lightning:

- Maximum 4 nearby targets.
- 4.5 m search radius.
- 20% damage reduction per subsequent bounce.

Tick execution must use AnomalyTickScheduler.

### Belerang

Increases Poise Damage against marked targets by 35%.

It does not create a separate Armor Break system.

### Tirta Suci

Against Wisha Karat:

- +15% HP damage while the Mark remains active.

When consumed by Disorder:

- Restore 3 HP.
- Healing is limited to one activation every 2.0 seconds.

## 16.3 Disorder Resolution Order [LOCK]

When an attack applies a different element to an already-marked target:

1. Resolve the incoming attack's direct HP damage.
2. Inspect the existing Mark.
3. If both elements match, refresh the current Mark.
4. If the elements differ, consume both Marks.
5. Trigger Disorder.
6. Apply Disorder area damage.
7. Start the target's Disorder Lockout.
8. Continue existing independently scheduled DoT effects until their own expiration.

Disorder explosions must not automatically spread new Marks in the current implementation.

This prevents uncontrolled recursive chain reactions.

Disorder damage, radius, and element-specific scaling must be stored in explicit data definitions.

Baseline explosion radius: 3.0 m.

---

# PART IV — ENEMY AI AND ENCOUNTERS

# 17. ENEMY ARCHITECTURE

## 17.1 Enemy Archetypes

The initial enemy roster consists of:

- Chaser.
- Charger.
- Ranged.
- Elite Tank.
- Boss.

Each enemy archetype must use reusable behavior components.

EnemyBrain owns decision-making.

EnemyHealthPoise owns health and Poise state.

Enemy attack definitions own attack-specific timing and hitbox data.

## 17.2 Ordinary Enemy Recovery

Ordinary enemies do not have visible Poise bars.

They use an internal HitReactionRecovery state.

Baseline:

`0.45 s`

Rules:

- The first valid hit triggers the intended hit reaction.
- Subsequent hits during recovery may still deal damage.
- Repeated hits do not automatically extend recovery.
- Heavy attacks may use different reactions when explicitly configured.
- Dead enemies immediately leave all combat states.

This prevents permanent hit-stunlock while preserving attack feedback.

## 17.3 Elite and Boss Recovery

Elite and Boss enemies use EnemyHealthPoise.

When Poise reaches zero:

- Enter Stunned.
- Apply 1.50x damage vulnerability.
- Disable additional Poise reduction during Stun.
- Restore full Poise after the Stun ends.

---

# 18. THREAT BUDGET ARCHITECTURE

## 18.1 Global Spawn Budget Ownership [LOCK]

All active-object limits must be enforced by centralized budget systems.

No independent director may bypass the global budget.

Required owners:

- EnemySpawnBudget.
- ProjectileSpawnBudget.
- LootSpawnBudget.

WaveDirector and EncounterDirector must request authorization before spawning enemies.

PoolManager handles object acquisition and release, not gameplay spawn permission.

## 18.2 Enemy Hard Cap

Maximum active enemies:

`50`

This includes all enemy categories:

- Ordinary enemies.
- Elite enemies.
- Bosses.
- Encounter-specific enemy units.

The hard cap is global for the active combat population.

## 18.3 Attack Token Budget

Ordinary combat:

- Maximum 2 ordinary enemies attacking simultaneously.
- Minimum token grant interval: 0.35 s.

Elite/Boss combat:

- Maximum 1 Elite/Boss attacker.
- Maximum 1 ordinary minion attacker.

Attack tokens must be released immediately when an attack ends, is interrupted, or becomes invalid.

## 18.4 Projectile Budget

| Projectile Category | Maximum Active |
|---|---:|
| Enemy Projectiles | 60 |
| Player Projectiles | 40 |
| Total | 100 |

Each projectile stores:

- ownerID.
- AttackInstanceID.
- Lifetime.
- Collision configuration.
- Reflection state.

Baseline lifetime: 4.0 s.

Reflectable projectiles must support ownership transfer and damage-source reassignment after Parry.

## 18.5 Environmental Hazard Budget

Maximum active hazards per combat area:

`1`

EncounterDirector must not activate another hazard while a conflicting boss pattern is active.

In particular, Triple Claw must not overlap with a newly introduced environmental hazard.

---

# 19. ENEMY BRAIN STATE MACHINE

The standard enemy state flow is:

`Spawn → Approach → CombatPositioning → RequestToken → Telegraph → Windup → ActiveHitbox → Recovery`

If an Attack Token is denied:

`CombatPositioning → Surround / Reposition`

If an enemy is interrupted:

`Telegraph / Windup / ActiveHitbox → Staggered`

If HP reaches zero:

`Any State → Dead`

## 19.1 Interrupt Cleanup [LOCK]

When an enemy dies or is interrupted during:

- Telegraph.
- Windup.
- Active Hitbox.

The system must immediately:

1. Disable the Active Hitbox.
2. Release the Attack Token.
3. Clear the pending attack state.
4. Prevent duplicate damage events.
5. Transition to the correct recovery or death state.

Projectiles already released are independent objects and may continue their existing trajectory.

## 19.2 Decision Tick Optimization

Outer-ring enemies use a decision interval of:

`0.10 s`

Movement interpolation and visual animation continue every frame.

This separates expensive decision logic from smooth visual movement.

## 19.3 Population Profiles

| Encounter Type | Expected Population |
|---|---:|
| Normal | 15–25 |
| Large Horde | 25–35 |
| Absolute Active Cap | 50 |

WaveDirector must validate the global budget before requesting pooled enemies.

---

# 20. ENEMY ROSTER — LEVEL 1

| Enemy | Archetype | HP | Damage | XP | Dinar |
|---|---|---:|---:|---:|---:|
| Acid Komodo Hatchling | Chaser | 45 | 8 | 10 | 1 |
| Saw-Backed Babirusa | Charger | 75 | 14 | 18 | 2 |
| Concrete Orangutan | Ranged | 60 | 10 | 15 | 2 |
| Rust Bear | Elite Tank | 260 | 18 | 65 | 8 |
| Patih Wanara | Boss | 1,400 | 16–24 | 250 | 35 |

## 20.1 Acid Komodo Hatchling

Role: Fast close-range pressure.

Attack:

- Bite.
- 0.45-second orange telegraph.
- Light knockback on valid hit.

## 20.2 Saw-Backed Babirusa

Role: Straight-line charging threat.

Attack:

- Red directional line.
- 0.70-second telegraph.
- Straight charge.
- Collision with designated pillars causes 2.0-second Stun.

## 20.3 Concrete Orangutan

Role: Ranged pressure.

Attack:

- Throws a concrete projectile.
- 0.60-second telegraph.
- Projectile is reflectable by Parry.

## 20.4 Rust Bear

Role: Elite Tank.

Stats:

- 260 HP.
- 120 Poise.
- 18 base damage.

Attack:

- Short red claw cone.
- 0.65-second telegraph.
- Resistant to ordinary hitstun while Poise remains above zero.

---

# 21. PATIH WANARA — BOSS DESIGN

## 21.1 Boss Overview

Patih Wanara is the Level 1 final boss.

The encounter uses two phases.

Baseline target duration:

`90–150 seconds`

This is a tuning target, not a guaranteed result.

## 21.2 Phase Transition

Phase 2 begins at 50% HP.

The Boss Health Threshold Gate must enforce the transition.

During the transition:

- Damage is disabled.
- The Boss performs the phase transition animation.
- Phase-specific attacks become available only after transition completion.

## 21.3 Wanara Ground Slam

Classification: Unparryable Area Attack.

Applies in both phases.

Baseline:

| Parameter | Value |
|---|---:|
| Telegraph | 0.75 s |
| Maximum Radius | 12.0 m |
| Ring Thickness | 1.2 m |
| Damage | 18 |
| Expansion Speed | [TUNING] |
| Active Duration | [TUNING] |

Attack behavior:

1. Boss prepares the ground impact.
2. The danger zone becomes clearly visible.
3. Boss creates one expanding radial shockwave.
4. The shockwave travels outward.
5. The player may evade by using Dash through the ring's safe interior or by moving outside its collision path.

The collision model must match the visual shockwave.

Required implementation parameters:

- waveExpansionSpeed.
- maxRadius.
- ringThickness.
- damageWindow.
- activeDuration.
- waveOrigin.
- collisionShape.

The wave must not deal damage merely because its visual effect overlaps the player.

Damage is resolved only during the actual collision window.

## 21.4 Wanara Triple Claw

Classification: Parryable Combo.

Applies in both phases.

**Claw 1**

- Telegraph: 0.55 s.
- Active: 0.12 s.
- Recovery: 0.25 s.
- Damage: 16.

**Claw 2**

- Telegraph: 0.45 s.
- Active: 0.12 s.
- Recovery: 0.25 s.
- Damage: 16.

**Claw 3**

- Telegraph: 0.65 s.
- Active: 0.15 s.
- Recovery: 0.50 s.
- Damage: 22.
- Classification: Cinematic Boss Parry Opportunity.

Claw 3 must use:

- Bright gold telegraph.
- Resonance ring.
- Distinct high-pitched audio cue.

The attack sequence must be tested to ensure the player has sufficient time to recognize and respond to each individual strike.

Counter Opportunities must not unintentionally prevent the player from preparing for the next attack.

## 21.5 Wanara Pillar Sweep

Classification: Unparryable.

Phase 2 only.

Trigger:

`Boss HP < 50%`

Attack:

- Boss removes a teak pillar.
- Sweeps a 180-degree arc.
- Telegraph: 0.85 s.
- Active: 0.25 s.
- Damage: 24.
- Recovery: 1.6 s.

Recovery includes an Exhausted Roar animation.

The 1.6-second recovery is a guaranteed player punish opportunity.

It does not consume another Attack Token.

## 21.6 Boss Balance Validation

Boss duration must be measured using three player skill profiles.

**Beginner**

- Frequently misses attacks.
- Makes defensive timing mistakes.
- Takes more damage.
- Has lower effective uptime.

**Average**

- Recognizes most telegraphs.
- Uses Parry and Dash inconsistently.
- Maintains moderate attack uptime.

**Skilled**

- Consistently recognizes patterns.
- Uses Parry and Dodge effectively.
- Capitalizes on punish windows.

Record:

- Total encounter duration.
- Damage dealt.
- Damage received.
- Successful Parries.
- Successful Dodges.
- Failed defensive actions.
- Remaining HP.
- Weapon selection.
- Build configuration.

Do not balance the Boss using only highly optimized playtests.

---

# PART V — WORLD GENERATION AND PROCEDURAL SYSTEMS

# 22. PROCEDURAL SEED ARCHITECTURE

## 22.1 Hierarchical Sub-Seed System [LOCK]

Randomness must be separated into deterministic subsystems.

Hierarchy:

`RunSeed → BiomeSeed → ZoneSeed → ChunkSeed → EncounterSeed → LootSeed`

Conceptually:

`BiomeSeed = Hash(RunSeed, BiomeID)`

`ZoneSeed = Hash(BiomeSeed, ZoneIndex)`

`ChunkSeed = Hash(ZoneSeed, ChunkIndex)`

`EncounterSeed = Hash(ChunkSeed, EncounterIndex)`

`LootSeed = Hash(ChunkSeed, LootIndex)`

## 22.2 Deterministic Generation Requirements

The implementation must define:

- Hash algorithm.
- Input encoding.
- Input ordering.
- Integer conversion.
- Random number generator algorithm.
- Generator version.

Do not rely on runtime-dependent string or object hash behavior.

Add:

`GeneratorVersion`

to run diagnostics and save metadata where appropriate.

Identical inputs and identical generator versions must produce reproducible results.

Changes to loot generation must not unexpectedly change chunk composition.

---

# 23. CHUNK GENERATION

## 23.1 Level Structure

One Story Level contains:

`8–10 Chunk Instances`

The count includes the Boss Arena Chunk.

Unselected Fork branches do not count as instantiated chunks.

The initial library contains 8 Chunk Prefabs.

## 23.2 Three-Zone Structure

**Zone I — Arrival**

- 2–3 chunks.
- Introduction to basic enemies.
- Early XP and Dinar collection.
- Initial combat learning.

**Zone II — Escalation**

- 3–4 chunks.
- Increased enemy pressure.
- Greed Bell opportunity.
- Single-Branch Fork.
- Vendor or special encounter.

Only the selected Fork branch is instantiated before Route Rejoin.

**Zone III — Climax**

- 2 regular chunks.
- Relic Altar.
- Boss approach.
- Boss Arena Chunk.

## 23.3 ChunkMetadata

Each Chunk Prefab must expose:

| Field | Purpose |
|---|---|
| chunkID | Unique identifier |
| biomeID | Associated biome |
| allowedZones | Valid zone assignments |
| encounterTag | Encounter classification |
| entrySocketType | Entry connection |
| exitSocketType | Exit connection |
| compatibleConnectionTags | Valid connections |
| groundHeight | Ground reference |
| cameraClearance | Camera visibility clearance |
| obstacleBounds | Obstacle geometry |
| spawnExclusionZones | Forbidden spawn areas |
| hazardZones | Authorized hazard regions |
| maxEncounterPopulation | Local encounter limit |
| enemySpawnPoints | Enemy spawn references |
| lootSpawnPoints | Loot spawn references |
| navMeshData | Navigation configuration |

Supported encounter tags:

- Combat.
- Exploration.
- Treasure.
- Hazard.
- Recovery.
- Elite.
- BossApproach.

## 23.4 Navigation Continuity

Chunk connections must maintain geometrically compatible floor surfaces.

NavMesh connectivity must be validated during generation.

NavMeshLink must not be used as an arbitrary substitute for incompatible floor geometry.

## 23.5 Anti-Repetition Rules [LOCK]

- Do not repeat the same prefab consecutively.
- Do not repeat an identical three-chunk sequence.
- Do not place two Forks consecutively.
- Maintain valid socket compatibility.
- Preserve navigability and encounter constraints.

## 23.6 Initial Chunk Categories

The eight-prefab library should provide meaningful environmental and spatial variation.

Suggested categories:

1. Open Courtyard.
2. Narrow Ruins.
3. Broken Bridge.
4. Pillar Forest.
5. River Crossing.
6. Treasure Clearing.
7. Hazard Arena.
8. Boss Approach.

These categories define intended visual and gameplay variety.

---

# 24. SPAWN FAIRNESS

## 24.1 Off-Screen Spawn Requirements [LOCK]

A minimum distance alone is insufficient to guarantee off-screen spawning.

Each enemy spawn candidate must pass both:

1. Minimum player distance validation.
2. Camera viewport exclusion validation.

Baseline minimum distance:

`11.0 m`

The spawn point must be outside the main camera's visible viewport with an additional safety margin.

Viewport testing must account for:

- Camera projection.
- Orthographic framing.
- Aspect ratio.
- Camera look-ahead.
- Terrain elevation.
- Spawn collider bounds.

## 24.2 Spawn Feedback

Every newly spawned enemy receives:

- 0.50-second spawn visual indicator.
- 0.60-second Spawn Grace Period.

During Spawn Grace:

- The enemy cannot request an Attack Token.
- The enemy cannot release projectiles.
- The enemy cannot deal damage.
- Its initialization must finish successfully.

## 24.3 Ranged Enemy Acquisition

Ranged enemies must complete target acquisition and valid telegraph authorization before releasing projectiles.

A newly spawned ranged enemy must not immediately fire at the player.

---

# PART VI — PROGRESSION AND ECONOMY

# 25. WEAPON PROGRESSION

## 25.1 Weapon Levels

Weapons progress through:

`Level 1–7`

Weapon upgrades are obtained through Level-Up Drafts.

Progression may improve:

- Base damage.
- Attack range.
- Explicit weapon-specific properties.

## 25.2 Jampi Nusantara

Jampi progress through:

`Level 1–5`

They provide passive bonuses and elemental properties.

The full Jampi data catalog must define:

- Unique ID.
- Name.
- Rarity.
- Maximum level.
- Effects.
- Modified statistics.
- Compatible weapons.
- Evolution relationship.
- Draft appearance weight.

Not every Jampi must be a direct damage upgrade.

Movement, survival, attack behavior, and utility are valid design categories.

## 25.3 Stamps

Maximum equipped slots:

`3`

Stamps modify weapon behavior.

Examples:

**Stamp Pembelah**

Adds a wind projectile to a configured weapon attack.

**Stamp Penghancur**

Adds 50% Poise Damage.

Stamps are obtained through Elite rewards or the Traveling Altar.

---

# 26. WEAPON EVOLUTION

## 26.1 Evolution Requirements [LOCK]

Weapon Evolution requires:

- Weapon Level 7.
- Its corresponding Jampi.
- An authorized Evolution Altar.

## 26.2 Evolution Definitions

**Keris Nagasasra Badai**

Requirement:

`Keris Lv.7 + Jampi Angin Rinjani`

Effect:

Weapon thrusts summon chained lightning.

**Kujang Kawah Merah**

Requirement:

`Kujang Lv.7 + Jampi Bara Tambora`

Effect:

Weapon attacks leave explosive lava fractures.

## 26.3 Anti-Bad-RNG Guarantee

If the player reaches an authorized Evolution Altar with a Level 7 weapon but does not own the required Jampi:

- Display a Guaranteed Jampi Draft.
- Include the missing compatible Jampi.
- Allow the player to acquire the required evolution component.
- Proceed with the evolution selection.

This rule applies at:

- Relic Altar, end of Zone II.
- Relic Forge, end of Zone III.

The system must not allow an eligible player to miss a guaranteed evolution solely because of random draft selection.

---

# 27. LEVEL-UP DRAFT

The Level-Up Draft is the primary in-run upgrade selection system.

It must support:

- Upgrade selection.
- Reroll.
- Eliminate.
- Weapon progression.
- Jampi progression.
- Validity checks.
- Guaranteed evolution requirements.

Draft generation must use the appropriate deterministic seed stream.

The Level-Up Draft pauses global gameplay through TimeScaleCoordinator.

UI must remain responsive while gameplay is paused.

---

# 28. EXPERIENCE SYSTEM

## 28.1 XP Formula [LOCK]

Required XP for the next level:

`XP_next = 50 + (CurrentLevel × 25)`

Cumulative thresholds:

| Level | Cumulative XP |
|---|---:|
| 1 | 0 |
| 2 | 75 |
| 3 | 175 |
| 4 | 300 |
| 5 | 450 |
| 6 | 625 |
| 7 | 825 |
| 8 | 1,050 |
| 9 | 1,300 |
| 10 | 1,575 |
| 11 | 1,875 |

## 28.2 Zone XP Targets

| Zone | Target XP | Expected Level |
|---|---:|---|
| Zone I | ~280 | Level 3, approaching Level 4 |
| Zone II | ~700 additional; ~980 cumulative | Level 7, approaching Level 8 |
| Zone III | ~580 additional; ~1,560 cumulative | Level 9, approaching Level 10 |

Progress at each milestone:

**End of Zone I**

280 XP:

- Level 3.
- 105 / 125 XP toward Level 4.

**End of Zone II**

980 XP:

- Level 7.
- 155 / 225 XP toward Level 8.

**Boss Entry**

1,560 XP:

- Level 9.
- 260 / 275 XP toward Level 10.

The player has not reached Level 10 at 1,560 XP.

If the design requires Level 10 before Boss entry, the minimum cumulative target must be at least 1,575 XP, preferably with a small safety margin.

Boss XP is awarded only after Boss defeat.

It must not be included in pre-Boss progression guarantees.

## 28.3 Dynamic XP Gem

Every XP Gem stores an exact integer:

`xpValue`

Visual classification:

| XP Value | Color |
|---|---|
| 1–9 | Green |
| 10–49 | Blue |
| 50+ | Gold |

## 28.4 XP Gem Hard Cap

Maximum active XP Gems:

`150`

When active count reaches 120, newly generated XP Gems must use overflow merging.

Their exact xpValue is added to an existing nearby gem.

No XP may be lost.

Merging must preserve integer accuracy.

---

# 29. DINAR ECONOMY

## 29.1 Zone Budget

| Zone | Expected Dinar |
|---|---:|
| Zone I | 30–35 |
| Zone II | 80–105 |
| Zone III | 65–75 |

## 29.2 Vendor Costs

Baseline:

- Stamp: 60 Dinar.
- Healing: 30 Dinar.

Combined purchase cost:

`90 Dinar`

## 29.3 Guaranteed vs. Optional Income

The economy must distinguish:

**Guaranteed Dinar Budget**

Income available through the normal expected encounter path.

**Optional Event Reward**

Additional income obtained by completing optional activities.

Greed Bell reward must not be included in guaranteed baseline income.

A player with 80–89 Dinar cannot be guaranteed both a Stamp and Healing purchase.

The vendor economy must communicate this as a choice rather than an assured combined purchase.

If the intended design is to guarantee both purchases, guaranteed Zone II income must be raised to at least 90 Dinar.

---

# 30. GREED BELL

Greed Bell is an optional risk-versus-reward event.

Baseline design:

| Parameter | Value |
|---|---:|
| Duration | 30 s |
| Spawn Pressure | 2x baseline |
| Active Enemy Cap | 50 global |
| XP Reward | 120 |
| Dinar Reward | 25 |

Rules:

- Reward is granted only after successful completion.
- Failure does not grant completion rewards.
- Enemy spawning must obey the global Spawn Budget.
- The event must not exceed the hard enemy cap.
- EncounterDirector and WaveDirector must coordinate event activity.
- The event timer must continue according to its designated time domain.
- Existing combat and attack-token rules remain valid.

Greed Bell must provide a meaningful decision, not an unavoidable reward.

---

# PART VII — PRESENTATION AND GAME FEEL

# 31. CAMERA SYSTEM

## 31.1 Isometric Camera [LOCK]

Projection:

`Orthographic`

Baseline:

| Parameter | Value |
|---|---:|
| Orthographic Size | 8.5 |
| Pitch | 45° |
| Yaw | 45° |
| Reference Resolution | 1920×1080 |
| Reference Aspect Ratio | 16:9 |

These are baseline presentation values.

## 31.2 Aspect Ratio Guard

Camera framing must be tested at:

- 16:9.
- 16:10.
- 21:9.

The camera must preserve fair telegraph visibility.

Critical attack indicators must not disappear at the edge of supported screen configurations.

## 31.3 Look-Ahead

Baseline look-ahead distance:

`1.0 m`

Blend:

- 60% Aim / Facing Direction.
- 40% Movement Direction.

The look-ahead system must avoid excessive camera movement during rapid changes in aim.

## 31.4 Camera Occlusion

CameraOcclusionFader uses SphereCast.

Baseline radius:

`0.6 m`

Blocking environmental objects may fade using dithered transparency.

Baseline transparency:

`35%`

The system must preserve player visibility without creating distracting environmental flicker.

## 31.5 Event-Based Camera Trauma

Trauma range:

`0.0–1.0`

Baseline decay duration:

`0.15 s`

Trauma is added once per combat event.

| Event | Trauma |
|---|---:|
| Light Attack | +0.08 |
| Heavy Finisher | +0.25 |
| Standard Perfect Parry | +0.30 |
| Cinematic Boss Parry | +0.60 |
| Guard Break | +0.60 |

Heavy Finisher:

- Directional Kick: 0.18 units.

Cinematic Boss Parry:

- Zoom-In: 12%.

Multiple targets hit by one attack may contribute a logarithmic bonus.

Maximum additional multi-target bonus:

`+0.08`

Camera trauma must never grow linearly without an upper bound.

---

# 32. HITSTOP AND TIME MANAGEMENT

## 32.1 Per-Actor HitstopScheduler [LOCK]

Hitstop is managed per actor.

Identity:

`ActorRuntimeID`

Not global time scale.

Baseline:

| Attack | Hitstop |
|---|---:|
| Light | 0.035 s |
| Finisher | 0.060 s |

When multiple hits affect the same actor during an existing hitstop:

- Keep the maximum remaining duration.
- Do not add durations together.

When an object returns to PoolManager:

`Animator.speed = 1.0`

All temporary animation speed modifications must be cleared.

## 32.2 TimeScaleCoordinator [LOCK]

TimeScaleCoordinator is the sole owner of global Time.timeScale.

Authorized use:

- Pause Menu.
- Level-Up Draft.
- Explicitly approved global time transitions.

Gameplay coroutines must not independently modify global time scale.

---

# 33. VISUAL EFFECTS

## 33.1 Telegraph Language

**Parryable**

- Orange-gold #FF9900.
- Four-point star shape.
- High-pitched audio cue.

**Cinematic Boss Parry**

- Bright gold #FFD700.
- Expanding resonance ring.
- Distinct audio cue.

**Unparryable**

- Deep red #FF2222 or purple.
- Strong geometric floor indicator.
- Unlit warning material.
- Fully visible before impact.

## 33.2 Enemy Hit Flash

| Event | Visual Feedback |
|---|---|
| HP Damage | White |
| Poise Damage | Blue-purple |
| Critical Hit | Yellow-orange |
| Guard Break | Dedicated stronger break effect |

Baseline HP hit flash duration:

`0.07 s`

Effects must remain readable when multiple enemies are hit simultaneously.

---

# 34. ANIMATION ARCHITECTURE

## 34.1 Locomotion

Use a 2D Directional Blend Tree.

Movement animation is evaluated relative to Facing Direction.

## 34.2 Upper Body Layer

Used for compatible Light Attacks.

## 34.3 Full Body Actions

Required for:

- Heavy Finisher.
- Dash.
- Parry.
- Cinematic Counter.
- Other explicitly designated mandatory actions.

## 34.4 Animation Authority [LOCK]

Animator parameters follow gameplay state.

Gameplay must never rely exclusively on Animation Events for:

- Damage.
- Hitbox activation.
- Action cancellation.
- Counter availability.
- State completion.

The deterministic Action Timeline remains authoritative.

---

# 35. AUDIO ARCHITECTURE

## 35.1 Audio Layers

The combat mix is divided into five layers:

1. Whoosh.
2. Material Impact.
3. Combat Accent.
4. Defensive Feedback.
5. Telegraph Audio.

## 35.2 Concurrency

Maximum Material Impact sounds within a 0.05-second window:

`4`

A fifth impact replaces the quietest active impact.

## 35.3 Priority Mixing

Cinematic Parry and Heavy Finisher sounds may duck ordinary horde sounds by:

`-6 dB`

Important telegraph audio must remain identifiable during crowded encounters.

Voice stealing must use deterministic priority rules rather than arbitrary source replacement.

---

# PART VIII — INPUT, UI, ACCESSIBILITY

# 36. INPUT MAPPING

## 36.1 Keyboard and Mouse

| Action | Input |
|---|---|
| Movement | WASD |
| Aim | Mouse |
| Attack | Left Click |
| Parry | Right Click |
| Dash | Space |
| Artifact 1 | 1 |
| Artifact 2 | 2 |
| Interact | E |
| Pause | Esc |
| Skip Dialogue | Hold Space / E |

## 36.2 Gamepad

| Action | Input |
|---|---|
| Movement | Left Stick |
| Aim | Right Stick |
| Attack | X / Square |
| Parry | B / Circle |
| Dash | A / Cross |
| Artifact 1 | LB |
| Artifact 2 | RB |
| Interact | Y / Triangle |
| Pause | Menu |
| Skip Dialogue | Hold Interact |

Gamepad mapping must be validated against the target controller layouts.

All mappings should be configurable where supported by the input settings architecture.

---

# 37. HUD INFORMATION ARCHITECTURE

Minimum combat HUD:

1. Player HP.
2. Shield HP and duration.
3. Artifact 1 icon and cooldown.
4. Artifact 2 icon and cooldown.
5. XP Bar.
6. Player Level.
7. Current Zone.
8. Dinar.
9. Run Timer.
10. Elite/Boss HP.
11. Elite/Boss Poise.
12. Counter Opportunity indicator.
13. Boss Phase indicator.

Information hierarchy:

**Highest Priority**

- Player HP.
- Immediate threat feedback.
- Defensive action availability.

**Medium Priority**

- Artifact cooldowns.
- Boss state.
- XP progression.

**Lower Priority**

- Detailed build statistics.
- Secondary progression information.
- Inventory details.

Detailed build information may be displayed in Pause or dedicated menu screens.

The HUD must not obscure critical combat telegraphs.

---

# 38. ACCESSIBILITY

The game must support:

- Camera Shake Slider.
- Hit Flash Toggle.
- Reduced Flash Option.
- Color-independent Telegraph Shapes.
- Subtitles.
- Separate SFX Volume.
- Separate Music Volume.
- Separate Dialogue Volume.

Critical gameplay information must remain understandable with reduced visual effects.

---

# PART IX — NARRATIVE AND META PROGRESSION

# 39. STORY STRUCTURE

## 39.1 Protagonist

The only playable protagonist for the Vertical Slice is:

**Baiq Rumi Kinasih**

## 39.2 Memory Fragments

The narrative contains 17 Memory Fragments.

Five narrative acts:

| Act | Fragments | Theme |
|---|---|---|
| I | 1–3 | Encounter |
| II | 4–6 | Promise |
| III | 7–10 | Conflict |
| IV | 11–14 | Curse |
| V | 15–17 | Time Cycle |

Memory Fragments are unlocked through the permanent progression system.

## 39.3 Boss Dialogue

Boss encounters may include dialogue before or after the encounter.

Dialogue must not compromise combat readability or input responsiveness.

---

# 40. CAMPAIGN STRUCTURE AND SAVE RULES

## 40.1 Campaign Duration

Target full campaign duration:

`45–60 minutes`

The campaign consists of five biomes.

Level 1 Vertical Slice duration:

`12–18 minutes`

The five-biome campaign must use its own duration allocation.

The Level 1 target must not be multiplied automatically by five.

## 40.2 Death Persistence

The following reset upon death:

- Current run character level.
- Current run XP.
- Current run Dinar.
- Active Jampi.
- Active Stamps.
- Temporary Weapon Evolution state.

## 40.3 Permanent Persistence

SaveService permanently stores:

- Benang Takdir.
- Alat Tenun Sukarara progression.
- Unlocked weapons.
- Unlocked armor.
- Unlocked Memory Fragments.
- Boss dialogue history.

## 40.4 SaveService Requirements

Save format:

Versioned JSON.

Required safety mechanisms:

- Temporary file write.
- Atomic replacement where supported.
- Backup file.
- Version migration handling.
- Corruption detection.
- Safe default recovery.

File naming:

- Main save.
- `.tmp`
- `.bak`

A failed save must not silently destroy the last valid save.

---

# PART X — UNITY TECHNICAL ARCHITECTURE

# 41. MODULAR SCRIPT OWNERSHIP

The following is the approved system responsibility map.

## 41.1 Core and Time

- GameStateController.
- RunDirector.
- TimeScaleCoordinator.
- SaveService.

## 41.2 Player

- PlayerMotor.
- PlayerCombatController.
- ParryDodgeController.
- PlayerHealthComponent.
- DamageResolver.

## 41.3 World and AI

- EnemyBrain.
- EnemyHealthPoise.
- WaveDirector.
- EncounterDirector.
- AttackTokenDirector.
- EnemySpawnBudget.

## 41.4 Map and Spatial

- ChunkMapGenerator.
- ChunkStreamingController.
- PoolManager.
- SpatialGrid2D.

## 41.5 Progression

- BuildDraftManager.
- WeaponEvolutionResolver.
- LootEconomyManager.
- LoomMetaManager.

## 41.6 Presentation

- CameraFeedbackController.
- HitstopScheduler.
- CinematicActionController.
- VFXController.
- AudioDirector.
- DialogueDirector.

Additional specialized components may exist when required by an approved responsibility boundary.

The purpose of this map is clear ownership, not forcing unrelated logic into a fixed number of scripts.

---

# 42. OBJECT POOLING

## 42.1 Hard Cap Ownership [LOCK]

Unity ObjectPool<T>.maxSize limits retained inactive objects, not total active gameplay population.

Therefore, hard caps must be enforced by the gameplay spawn budget systems.

Required caps:

| Object Category | Active Cap |
|---|---:|
| Enemies | 50 |
| Projectiles | 100 |
| XP Gems | 150 |

PoolManager must not be treated as the authority for whether gameplay is allowed to spawn another object.

## 42.2 Prewarming

Pools must be prewarmed during the loading phase.

The objective is to eliminate recurring runtime creation allocations in the combat hot path.

Prewarming must account for expected peak object populations.

## 42.3 Reset Protocol

Every pooled entity must execute a complete reset protocol.

OnSpawnFromPool:

1. Increment SpawnGeneration.
2. Reset HP.
3. Reset Poise.
4. Clear Anomaly Marks.
5. Reset Animator.speed.
6. Release stale Attack Tokens.
7. Clear Hit Registry state.
8. Remove old TrailRenderer state.
9. Clear temporary status effects.
10. Reset timers and pending actions.
11. Validate component initialization.

OnReturnToPool:

1. Disable Active Hitboxes.
2. Release Attack Tokens.
3. Cancel scheduled actions.
4. Stop temporary effects.
5. Restore Animator speed.
6. Clear ownership references.
7. Disable collision where appropriate.
8. Return object to the correct pool.

No pooled object may retain state from its previous lifetime.

---

# 43. PERFORMANCE REQUIREMENTS

## 43.1 Target Hardware Profiles

Performance must be validated on two separate profiles:

**Dedicated GPU**

- GTX 1050 Ti baseline.

**Integrated GPU**

- Intel Iris Xe baseline.

The test machine must document its actual CPU, memory, driver, resolution, and graphics settings.

## 43.2 Stress Test

Resolution:

`1920 × 1080`

Test duration:

`60 seconds`

Stress configuration:

- 50 active enemies.
- 100 active projectiles.
- 150 active XP Gems.

## 43.3 Performance Targets

| Metric | Target |
|---|---|
| Average FPS | 60 |
| 1% Low | At least 55 FPS |
| Gameplay Hot-Path GC.Alloc | 0 B/frame target |
| Recurring Managed Allocation | None after prewarm |

## 43.4 GC Measurement Rules

The 0 B/frame target applies to normal gameplay hot paths after initialization and prewarming.

It does not automatically apply to:

- Initial scene loading.
- Save initialization.
- Asset loading.
- Scene transitions.
- Editor-only behavior.
- Explicitly documented background operations.

Testing must distinguish gameplay allocation from initialization and loading allocation.

Use Development Builds for allocation profiling.

Use Release Builds for final FPS validation.

Editor profiling alone is not sufficient evidence of final player performance.

---

# PART XI — PRODUCTION SCOPE

# 44. PRODUCTION MILESTONES

The production schedule runs from:

`2 December 2026 → 10 January 2027`

The schedule prioritizes a working combat prototype before the complete roguelite loop.

## 44.1 P0 — Combat Prototype

**Objective: Prove that the core combat is functional and enjoyable.**

Required:

- Baiq Rumi Kinasih.
- CharacterController-based PlayerMotor.
- 2D Directional Blend Tree.
- Complete Keris combat.
- Unified Action Timeline.
- Controlled Cancel.
- Dash.
- Perfect Dodge Validation.
- Parry State Timeline.
- Three basic enemy archetypes.
- Rust Bear Elite.
- Patih Wanara Boss.
- Two Boss phases.
- Localized Cinematic Boss Parry.
- Functional combat arena.
- HP and Poise resolution.
- Basic combat HUD.

P0 must provide a playable arena experience from initial combat to Boss defeat.

P0 is not yet the complete roguelite Vertical Slice.

## 44.2 P1 — Full Vertical Slice

**Objective: Prove the complete core gameplay loop.**

Required:

- Three-zone progression.
- Chunk composition.
- Single-Branch Fork.
- Level-Up Draft.
- Guaranteed Evolution Selection.
- At least one completed Weapon Evolution.
- At least one functional Active Artifact.
- Greed Bell event.
- Dinar economy.
- XP progression.
- Boss ending.
- Run completion and reward flow.

The Vertical Slice must demonstrate that combat, procedural composition, and progression work together.

## 44.3 P2 — Demo Polish and Expansion

**Objective: Improve presentation and variety without compromising stability.**

Target features:

- Kujang.
- Second Weapon Evolution.
- Additional Jampi.
- Two Stamps.
- Complete Hub presentation.
- Alat Tenun Sukarara interface.
- Additional Boss dialogue.
- Expanded audio and VFX polish.
- Additional animation polish.

P2 features may be simplified if required by the deadline.

## 44.4 Fallback Map

If procedural generation is not stable by Production Day 28:

Use a curated chunk sequence.

The fallback must still use the same Chunk Prefab Library.

The goal is to preserve a playable Level 1 experience rather than sacrifice the entire demo to unfinished procedural generation.

---

# 45. QUALITY GATES

A milestone is complete only when its required Quality Gates pass.

## 45.1 Combat Response

Test:

- Repeated Attack input.
- Parry input.
- Dash input.
- Combo buffering.
- Action transitions.

Pass:

No valid input is silently lost during an eligible action window.

## 45.2 Parry and Unparryable Validation

Test:

- Parry against red Unparryable attacks.
- Parry against orange-gold attacks.
- Consecutive enemy attacks.

Pass:

- Red attacks always bypass Parry.
- One Parry activation processes only one hit.
- Counter Opportunity is granted only for valid Perfect Parry.

## 45.3 Dodge Validation

Test:

- Dash in empty space.
- Dash early.
- Dash immediately before impact.
- Dash against valid incoming attacks.

Pass:

Counter Opportunity occurs only when the attack would genuinely intersect the pre-Dodge hurtbox.

## 45.4 Crowd Fairness

Test:

- 30 ordinary enemies.
- One Elite.
- 60-second sustained encounter.

Pass:

- No permanent body trapping.
- No body-contact damage.
- Maximum two ordinary attackers at once.
- Attack Token ownership is correct.

## 45.5 Boss Readability

Test all Patih Wanara patterns.

Pass:

- Telegraphs are identifiable.
- Parry classification is correct.
- Unparryable attacks cannot be parried.
- Phase transitions cannot be skipped.
- Ground Slam collision matches its visual effect.
- Recovery windows provide intended punish opportunities.

## 45.6 Damage Queue and Shield

Test:

- Multiple same-frame incoming hits.
- Shield absorption.
- Shield expiration.
- Direct-hit grace.
- Environmental damage.
- Dash I-Frames.

Pass:

No direct damage event bypasses the centralized damage-resolution rules.

## 45.7 Pool Safety

Test:

- Kill and recycle at least 100 enemies.
- Repeated AoE attacks.
- Repeated Hitstop.
- Repeated spawn and despawn.

Pass:

- No stale hit registry.
- No frozen reused Animator.
- No stale Attack Token.
- No retained Anomaly Mark.
- No old TrailRenderer state.
- No invalid duplicate damage.

## 45.8 Procedural Reproducibility

Test:

Generate the same run using the same RunSeed and GeneratorVersion.

Pass:

The resulting generation decisions are reproducible.

Changing loot generation must not unexpectedly alter chunk selection.

## 45.9 Progression Balance

Test:

Complete a full Level 1 run.

Pass:

- XP progression matches the documented thresholds.
- Dinar income is within the expected budget.
- Guaranteed Evolution logic works.
- No XP is lost through gem overflow.
- Boss reward is not included in pre-Boss progression guarantees.

## 45.10 Build Expression

Test two substantially different valid builds.

Pass:

The builds produce observable differences in combat behavior, not merely different UI statistics.

## 45.11 Performance

Test the complete stress configuration.

Pass:

- Average 60 FPS target.
- 1% Low at least 55 FPS.
- No recurring gameplay hot-path managed allocation after prewarm.

Record separate Development and Release Build results.

---

# PART XII — FINAL DESIGN AUTHORITY

# 46. IMPLEMENTATION RULES FOR AI CODING AGENTS

Any AI agent working inside the Unity project must follow these rules.

## 46.1 Inspect Before Modifying

Before implementing a feature, inspect:

- Existing project structure.
- Relevant scripts.
- Existing ScriptableObjects.
- Scene hierarchy.
- Prefab hierarchy.
- Existing references.
- Package dependencies.

Do not assume the project is empty.

## 46.2 Preserve Existing Scene Ownership

Do not automatically create or replace:

- Player.
- Main Camera.
- HUD.
- Floor.
- Core managers.
- Existing gameplay scene objects.

Only modify scene hierarchies when explicitly requested and when the requested change is compatible with the ownership rules.

## 46.3 Respect Modular Responsibilities

Do not place unrelated systems inside a single manager merely to reduce file count.

Do not create duplicate authorities for:

- Player movement.
- Damage.
- Global time scale.
- Enemy spawning.
- Projectile spawning.
- Loot spawning.
- Action timing.

## 46.4 ScriptableObject Requirements

Data-driven definitions should be stored in ScriptableObjects where appropriate.

Examples:

- AttackComboSO.
- WeaponDefinitionSO.
- BossPatternSO.
- EnemyDefinitionSO.
- JampiDefinitionSO.
- StampDefinitionSO.
- ChunkMetadata.

Runtime state must not be stored directly in shared ScriptableObject assets.

Mutable per-run or per-actor state belongs in runtime instances.

## 46.5 Validation Before Completion

An implementation is not complete merely because the code compiles.

The agent must verify:

- Compilation.
- Inspector references.
- Scene references.
- Runtime behavior.
- State transitions.
- Error logs.
- Relevant Quality Gates.

The agent must report:

1. Files created.
2. Files modified.
3. Architectural decisions.
4. Inspector setup required.
5. Scene setup required.
6. Tests performed.
7. Known limitations.

Do not claim an untested feature is fully functional.

---

# 47. FINAL DESIGN CONSTRAINTS

The following principles remain permanent design constraints for the current production cycle.

1. One playable protagonist.
2. No combat companion.
3. Manual attack input.
4. No passive automatic primary attacks.
5. No body-contact damage.
6. Centralized damage resolution.
7. Centralized player positional movement.
8. Deterministic action timelines.
9. One Parry activation processes at most one attack.
10. Perfect Dodge requires genuine threat validation.
11. Unparryable attacks bypass Parry.
12. Boss phase transitions use explicit health thresholds.
13. Elite and Boss Poise are independent of HP.
14. All active-object limits use centralized spawn budgets.
15. Procedural generation uses deterministic sub-seeds.
16. Off-screen spawn requires distance and viewport validation.
17. Pool reuse requires complete state reset.
18. Global time scale has one owner.
19. Presentation systems must not become gameplay authorities.
20. No new major gameplay systems before the Vertical Slice passes its Quality Gates.

---

# 48. FINAL PRODUCTION DECISION

## 48.1 Document Status

**MASTER DESIGN BIBLE v4.4 is the consolidated implementation baseline.**

It supersedes v4.3 as the primary design specification.

It incorporates the existing design decisions and the following mandatory corrections:

- Boss Health Threshold Gate.
- Corrected Grounding and Gravity Model.
- Explicit HP and Poise Damage Separation.
- Centralized Player Damage Queue.
- Defined Shield Interaction.
- Camera Viewport Spawn Validation.
- Deterministic Procedural Generation.
- Centralized Spawn Budget Ownership.
- Explicit Anomaly Resolution Order.
- Artifact Input and Interruption Policy.
- Corrected XP Milestone Mathematics.
- Separated Guaranteed and Optional Dinar Income.
- Explicit Boss Pattern Parameters.
- Refined P0/P1/P2 Production Scope.
- Measurable Performance and Quality Gates.

## 48.2 What v4.4 Does Not Do

This revision does not:

- Introduce additional playable characters.
- Expand the combat system with unrelated mechanics.
- Add new weapon categories.
- Expand the number of enemy archetypes.
- Add multiplayer.
- Introduce additional progression layers.
- Replace the original narrative direction.
- Increase the scope of the current demo unnecessarily.

## 48.3 Final Development Philosophy

The project's immediate priority is not feature quantity.

It is implementation quality and measurable gameplay validation.

The production order is:

**Combat Prototype → Full Vertical Slice → Demo Polish**

The most important development goals are:

1. **Combat Feel:** Keris attacks, Parry, Dash, Hitstop, and enemy reactions must feel responsive and satisfying.
2. **Encounter Fairness:** Large enemy populations must create pressure without producing unavoidable damage or unreadable combat situations.
3. **Boss Quality:** Patih Wanara must reward pattern recognition, precise defense, and appropriate punish timing.
4. **Run Satisfaction:** A complete Level 1 run must provide meaningful progression, build development, and a satisfying final encounter.
5. **Technical Stability:** Pooling, deterministic generation, damage ownership, and performance must remain reliable under stress.

A single polished combat loop is more valuable than several unfinished gameplay systems.

A complete, stable Vertical Slice is more valuable than a larger demo whose systems have not been validated.

---

# DOCUMENT END

**THE LAST SASAK: UNKNOWN LAND**  
**Kasantara Studio**  
**MASTER DESIGN BIBLE v4.4**  
**Final Consolidated Specification & Prototype Validation Edition**

**Status: APPROVED AS IMPLEMENTATION BASELINE — SUBJECT TO PROTOTYPE VALIDATION**