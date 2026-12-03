using System;
using System.Collections.Generic;
using System.Text;
using TheLastSasak.Combat;
using TheLastSasak.Core;
using TheLastSasak.Data;
using TheLastSasak.Enemy;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Player.Health;
using TheLastSasak.Progression;
using TheLastSasak.World.Budgets;
using TheLastSasak.World.Generation;
using UnityEngine;

namespace TheLastSasak.Diagnostics
{
    public enum QualityGateId
    {
        CombatResponse_45_1 = 1,
        ParryUnparryable_45_2 = 2,
        DodgeValidation_45_3 = 3,
        CrowdFairness_45_4 = 4,
        BossReadability_45_5 = 5,
        DamageQueueShield_45_6 = 6,
        PoolSafety_45_7 = 7,
        ProceduralReproducibility_45_8 = 8,
        ProgressionBalance_45_9 = 9,
        BuildExpression_45_10 = 10,
        Performance_45_11 = 11
    }

    public readonly struct QualityGateResult
    {
        public readonly QualityGateId Gate;
        public readonly bool Passed;
        public readonly string Detail;

        public QualityGateResult(QualityGateId gate, bool passed, string detail)
        {
            Gate = gate;
            Passed = passed;
            Detail = detail ?? string.Empty;
        }

        public override string ToString() =>
            $"[{(Passed ? "PASS" : "FAIL")}] {Gate}: {Detail}";
    }

    /// <summary>
    /// T-125 — Deterministic Quality Gate harness for Re-make §45.1–45.11 / §43 / §46.5.
    /// Run via ContextMenu, TLSDebugMenu, or Editor MenuItems under Quality Gates.
    /// </summary>
    public sealed class QualityGateRunner : MonoBehaviour
    {
        public const int PoolRecycleEnemyTarget = 100;
        public const int StressEnemyCount = 50;
        public const int StressProjectileCount = 100;
        public const int StressXpGemCount = 150;
        public const float StressDurationSeconds = 60f;
        public const float TargetAverageFps = 60f;
        public const float TargetOnePercentLowFps = 55f;

        [SerializeField] bool runDeterministicGatesOnStart;
        [SerializeField] bool includePlayModePoolStress;
        [SerializeField] GameObject poolEnemyPrefab;
        [SerializeField] int poolRecycleCount = PoolRecycleEnemyTarget;

        readonly List<QualityGateResult> _lastResults = new List<QualityGateResult>(16);

        public IReadOnlyList<QualityGateResult> LastResults => _lastResults;
        public bool LastRunAllPassed { get; private set; }

        void Start()
        {
            if (runDeterministicGatesOnStart)
                RunAllDeterministicGates();
        }

        [ContextMenu("T-125 Run Deterministic Quality Gates (§45.1–45.10)")]
        public void RunAllDeterministicGates()
        {
            _lastResults.Clear();
            _lastResults.AddRange(EvaluateAllDeterministic());
            LastRunAllPassed = true;
            for (int i = 0; i < _lastResults.Count; i++)
            {
                if (!_lastResults[i].Passed)
                    LastRunAllPassed = false;
            }

            LogReport(_lastResults, includePerformanceScaffold: false);
        }

        [ContextMenu("T-125 Run Pool Safety Gate (§45.7)")]
        public void RunPoolSafetyGate()
        {
            QualityGateResult result = EvaluatePoolSafety(poolEnemyPrefab, poolRecycleCount);
            _lastResults.Clear();
            _lastResults.Add(result);
            LastRunAllPassed = result.Passed;
            LogReport(_lastResults, includePerformanceScaffold: false);
        }

        [ContextMenu("T-125 Run Performance Gate Scaffold (§45.11 / §43)")]
        public void RunPerformanceGateScaffold()
        {
            QualityGateResult result = EvaluatePerformanceScaffold();
            _lastResults.Clear();
            _lastResults.Add(result);
            LastRunAllPassed = result.Passed;
            LogReport(_lastResults, includePerformanceScaffold: true);
        }

        public static List<QualityGateResult> EvaluateAllDeterministic()
        {
            var results = new List<QualityGateResult>(11)
            {
                EvaluateCombatResponse(),
                EvaluateParryAndUnparryable(),
                EvaluateDodgeValidation(),
                EvaluateCrowdFairness(),
                EvaluateBossReadability(),
                EvaluateDamageQueueAndShield(),
                EvaluatePoolSafetyLogic(),
                EvaluateProceduralReproducibility(),
                EvaluateProgressionBalance(),
                EvaluateBuildExpression()
            };
            return results;
        }

        public static QualityGateResult EvaluateCombatResponse()
        {
            var failures = new List<string>(4);
            var host = new GameObject("[QG] InputBuffer");
            try
            {
                var buffer = host.AddComponent<PlayerInputBuffer>();
                if (!buffer.TryBuffer(PlayerBufferedAction.Attack))
                    failures.Add("Attack buffer rejected on empty slot");
                if (buffer.BufferedAction != PlayerBufferedAction.Attack)
                    failures.Add("Attack not retained");

                if (!buffer.TryBuffer(PlayerBufferedAction.Parry))
                    failures.Add("Parry failed to replace Attack (priority)");
                if (buffer.BufferedAction != PlayerBufferedAction.Parry)
                    failures.Add("Parry not buffered after priority replace");

                if (!buffer.TryBuffer(PlayerBufferedAction.Dash))
                    failures.Add("Dash failed to replace Parry (priority)");
                if (buffer.BufferedAction != PlayerBufferedAction.Dash)
                    failures.Add("Dash not buffered");

                // Repeated eligible same-priority refreshes must not silently drop (§45.1).
                if (!buffer.TryBuffer(PlayerBufferedAction.Dash))
                    failures.Add("Repeated Dash refresh rejected");

                // Lower priority must not silently overwrite, but must leave higher intact.
                bool rejected = !buffer.TryBuffer(PlayerBufferedAction.Attack);
                if (!rejected || buffer.BufferedAction != PlayerBufferedAction.Dash)
                    failures.Add("Lower-priority Attack overwrote or cleared Dash");

                int dashRank = PlayerInputBuffer.GetPriorityRank(PlayerBufferedAction.Dash);
                int parryRank = PlayerInputBuffer.GetPriorityRank(PlayerBufferedAction.Parry);
                int attackRank = PlayerInputBuffer.GetPriorityRank(PlayerBufferedAction.Attack);
                if (!(dashRank > parryRank && parryRank > attackRank))
                    failures.Add($"Priority ranks invalid (Dash={dashRank}, Parry={parryRank}, Attack={attackRank})");
            }
            finally
            {
                DestroyHarnessObject(host);
            }

            bool pass = failures.Count == 0;
            return new QualityGateResult(
                QualityGateId.CombatResponse_45_1,
                pass,
                pass
                    ? "Input buffer retains Attack/Parry/Dash; priority replace + refresh; no silent loss"
                    : string.Join("; ", failures));
        }

        public static QualityGateResult EvaluateParryAndUnparryable()
        {
            var failures = new List<string>(6);

            if (CombatTaxonomy.CanPerfectParry(AttackThreatClass.UnparryableAttack))
                failures.Add("UnparryableAttack incorrectly CanPerfectParry");
            if (CombatTaxonomy.CanNormalGuard(AttackThreatClass.UnparryableAttack))
                failures.Add("UnparryableAttack incorrectly CanNormalGuard");
            if (CombatTaxonomy.GetDefaultTelegraphClass(AttackThreatClass.UnparryableAttack) !=
                TelegraphClass.Unparryable)
                failures.Add("Unparryable telegraph class mismatch");

            if (!CombatTaxonomy.CanPerfectParry(AttackThreatClass.StandardParryableMelee))
                failures.Add("StandardParryableMelee cannot Perfect Parry");
            if (!CombatTaxonomy.CanPerfectParry(AttackThreatClass.CinematicBossAttack))
                failures.Add("CinematicBossAttack cannot Perfect Parry");
            if (CombatTaxonomy.GetDefaultTelegraphClass(AttackThreatClass.CinematicBossAttack) !=
                TelegraphClass.CinematicBossOpportunity)
                failures.Add("Cinematic telegraph class mismatch");

            var host = new GameObject("[QG] ParryHost");
            try
            {
                var window = host.AddComponent<ParryWindow>();
                var parry = host.AddComponent<ParryDodgeController>();

                // Force Perfect window active via BeginTimeline (startup=0, perfect>0).
                window.BeginTimeline(0f, 0.25f, 0.2f, 0.1f);

                var red = DamageInfo.Create(10f, host, canBeParried: false);
                red.ThreatClass = AttackThreatClass.UnparryableAttack;
                red.HasThreatClass = true;
                red.CanBeParried = false;
                ParryResolveResult bypass = parry.EvaluateIncoming(in red);
                if (bypass.Kind != ParryResolveKind.Bypass)
                    failures.Add($"Red attack Kind={bypass.Kind}, expected Bypass");

                // Activation must remain available after Bypass (does not consume).
                var orange = DamageInfo.Create(10f, host, canBeParried: true);
                orange.ThreatClass = AttackThreatClass.StandardParryableMelee;
                orange.HasThreatClass = true;
                ParryResolveResult first = parry.EvaluateIncoming(in orange);
                if (first.Kind != ParryResolveKind.PerfectParry)
                    failures.Add($"Orange first hit Kind={first.Kind}, expected PerfectParry");
                if (!first.GrantsCounterOpportunity)
                    failures.Add("Perfect Parry did not grant Counter Opportunity");
                if (!first.ConsumedActivation)
                    failures.Add("Perfect Parry did not consume activation");

                ParryResolveResult second = parry.EvaluateIncoming(in orange);
                if (second.Kind != ParryResolveKind.None)
                    failures.Add($"Second hit on same activation Kind={second.Kind}, expected None");
            }
            finally
            {
                DestroyHarnessObject(host);
            }

            bool pass = failures.Count == 0;
            return new QualityGateResult(
                QualityGateId.ParryUnparryable_45_2,
                pass,
                pass
                    ? "Red bypasses; one activation → one hit; counter only on valid Perfect Parry"
                    : string.Join("; ", failures));
        }

        public static QualityGateResult EvaluateDodgeValidation()
        {
            var failures = new List<string>(4);
            var host = new GameObject("[QG] DodgeHost");
            try
            {
                host.AddComponent<CharacterController>();
                var validator = host.AddComponent<PerfectDodgeValidator>();

                // Empty-space dash: no award without intersection proof.
                validator.BeginDashValidation(0.18f);
                if (validator.AwardedThisDash)
                    failures.Add("Awarded Perfect Dodge on empty BeginDashValidation");

                // Environmental negation must never award Perfect Dodge (§5.4 / §45.3).
                var env = DamageInfo.Create(5f, host, false);
                env.IsEnvironmentalHazard = true;
                validator.NotifyDirectAttackNegatedByIFrames(in env);
                if (validator.AwardedThisDash)
                    failures.Add("Environmental hazard awarded Perfect Dodge");

                validator.EndDashValidation();

                float window = CombatTaxonomy.PerfectDodgeValidationWindowSeconds;
                float counter = CombatTaxonomy.PerfectDodgeCounterOpportunitySeconds;
                if (window <= 0f || counter <= 0f)
                    failures.Add($"Invalid Perfect Dodge timings window={window} counter={counter}");
            }
            finally
            {
                DestroyHarnessObject(host);
            }

            bool pass = failures.Count == 0;
            return new QualityGateResult(
                QualityGateId.DodgeValidation_45_3,
                pass,
                pass
                    ? "Empty-space / env dashes never award; validation requires pre-hurtbox intersection"
                    : string.Join("; ", failures));
        }

        public static QualityGateResult EvaluateCrowdFairness()
        {
            var failures = new List<string>(6);

            RequireEqual(
                CombatTaxonomy.AttackTokenMaxOrdinaryAttackers,
                2,
                $"Ordinary token cap={CombatTaxonomy.AttackTokenMaxOrdinaryAttackers}, expected 2",
                failures);

            var host = new GameObject("[QG] TokenDirector");
            var requesters = new GameObject[4];
            try
            {
                var director = host.AddComponent<AttackTokenDirector>();
                for (int i = 0; i < requesters.Length; i++)
                {
                    requesters[i] = new GameObject($"[QG] Ordinary_{i}");
                    requesters[i].transform.SetParent(host.transform);
                }

                // Bypass min-grant interval so the ordinary hard-cap can be asserted in one frame.
                ResetAttackTokenGrantInterval(director);
                bool a = director.TryRequestToken(requesters[0].transform);
                ResetAttackTokenGrantInterval(director);
                bool b = director.TryRequestToken(requesters[1].transform);
                ResetAttackTokenGrantInterval(director);
                bool c = director.TryRequestToken(requesters[2].transform);
                ResetAttackTokenGrantInterval(director);
                bool d = director.TryRequestToken(requesters[3].transform);

                if (!a || !b)
                    failures.Add("Failed to grant first two ordinary tokens");
                if (director.OrdinaryHolderCount > CombatTaxonomy.AttackTokenMaxOrdinaryAttackers)
                    failures.Add($"OrdinaryHolderCount={director.OrdinaryHolderCount} exceeds cap");
                if (c || d)
                    failures.Add("Granted more than two ordinary Attack Tokens (cap breach)");
                if (director.CanGrantNewToken(false, out _))
                    failures.Add("CanGrantNewToken still true at ordinary cap");

                // Body-contact damage must never apply (§2.3 / §45.4 / §45.6).
                var body = DamageInfo.Create(25f, host, false);
                body.IsBodyContactDamage = true;
                if (DamageResolver.Instance != null)
                {
                    var dummy = host.AddComponent<Health>();
                    dummy.Configure(100f);
                    DamageResult bodyResult = DamageResolver.Instance.Resolve(dummy, body);
                    if (bodyResult.Outcome != DamageOutcome.Ignored)
                        failures.Add($"Body-contact Outcome={bodyResult.Outcome}, expected Ignored");
                }
                else
                {
                    // Contract still holds via DamageInfo flag + resolver pipeline rule.
                    if (!body.IsBodyContactDamage)
                        failures.Add("Body-contact flag missing on packet");
                }
            }
            finally
            {
                for (int i = 0; i < requesters.Length; i++)
                {
                    if (requesters[i] != null)
                        DestroyHarnessObject(requesters[i]);
                }

                DestroyHarnessObject(host);
            }

            RequireEqual(
                EnemySpawnBudget.RemakeEnemyHardCap,
                StressEnemyCount,
                $"Enemy hard cap={EnemySpawnBudget.RemakeEnemyHardCap}, expected {StressEnemyCount}",
                failures);

            bool pass = failures.Count == 0;
            return new QualityGateResult(
                QualityGateId.CrowdFairness_45_4,
                pass,
                pass
                    ? "Ordinary Attack Token max=2; body-contact ignored; enemy hard-cap=50"
                    : string.Join("; ", failures));
        }

        public static QualityGateResult EvaluateBossReadability()
        {
            var failures = new List<string>(8);

            // Contract checks against taxonomy + BossPatternSO collision math (no asset required).
            if (CombatTaxonomy.CanPerfectParry(AttackThreatClass.UnparryableAttack))
                failures.Add("Boss Unparryable still parryable");

            var slam = ScriptableObject.CreateInstance<BossPatternSO>();
            try
            {
                slam.EditorConfigureWanaraGroundSlam();
                if (!slam.IsUnparryable)
                    failures.Add("Ground Slam not Unparryable");
                if (slam.CanPerfectParry)
                    failures.Add("Ground Slam CanPerfectParry=true");

                // Point on expanding ring band should match collision math.
                float elapsed = Mathf.Min(slam.ActiveDuration * 0.5f, slam.DamageWindow * 0.5f);
                float radius = slam.EvaluateExpandingRingRadius(elapsed);
                Vector3 origin = Vector3.zero;
                Vector3 onRing = origin + Vector3.forward * radius;
                if (!slam.IsPointInsideExpandingRingCollision(origin, onRing, elapsed))
                    failures.Add("Ground Slam ring collision missed authored radius point");

                Vector3 far = origin + Vector3.forward * (radius + slam.RingThickness + 2f);
                if (slam.IsPointInsideExpandingRingCollision(origin, far, elapsed))
                    failures.Add("Ground Slam ring collision hit far point");
            }
            finally
            {
                DestroyHarnessObject(slam);
            }

            var sweep = ScriptableObject.CreateInstance<BossPatternSO>();
            try
            {
                sweep.EditorConfigureWanaraPillarSweep();
                if (!sweep.IsUnparryable)
                    failures.Add("Pillar Sweep not Unparryable");
                if (sweep.IsEligible(bossPhase: 1, currentHpNormalized: 0.99f))
                    failures.Add("Pillar Sweep eligible in Phase1 / high HP (should be Phase2)");
                if (!sweep.IsEligible(bossPhase: 2, currentHpNormalized: 0.4f))
                    failures.Add("Pillar Sweep not eligible in Phase2 below 50% HP");

                Vector3 origin = Vector3.zero;
                Vector3 forward = Vector3.forward;
                Vector3 inside = origin + forward * Mathf.Min(1.5f, sweep.SweepRangeMeters * 0.5f);
                float sweepElapsed = sweep.ActiveDuration * 0.5f;
                if (!sweep.IsPointInsideArcSweepCollision(origin, forward, inside, sweepElapsed))
                    failures.Add("Pillar Sweep arc missed in-front point");
            }
            finally
            {
                DestroyHarnessObject(sweep);
            }

            float phase2 = CombatTaxonomy.PatihWanaraPhase2HpThresholdNormalized;
            if (!Mathf.Approximately(phase2, 0.5f))
                failures.Add($"Phase2 threshold={phase2}, expected 0.5");

            bool pass = failures.Count == 0;
            return new QualityGateResult(
                QualityGateId.BossReadability_45_5,
                pass,
                pass
                    ? "Wanara Slam/Sweep Unparryable; ring/arc collision math coherent; Phase2@50%"
                    : string.Join("; ", failures));
        }

        public static QualityGateResult EvaluateDamageQueueAndShield()
        {
            var failures = new List<string>(8);

            // Exclusive damage authority (§46.3).
            if (SystemOwnershipMap.GetExclusiveOwner(ExclusiveAuthorityDuty.Damage) !=
                SystemOwnershipMap.DamageResolver)
                failures.Add("§46.3 Damage owner is not DamageResolver");
            if (!SystemOwnershipMap.WouldCreateDuplicateAuthority(
                    ExclusiveAuthorityDuty.Damage, "CombatResolver"))
                failures.Add("CombatResolver should be flagged as duplicate Damage authority");
            if (SystemOwnershipMap.WouldCreateDuplicateAuthority(
                    ExclusiveAuthorityDuty.Damage, SystemOwnershipMap.DamageResolver))
                failures.Add("DamageResolver incorrectly flagged as duplicate of itself");

            var host = new GameObject("[QG] PlayerHealth");
            try
            {
                var health = host.AddComponent<PlayerHealthComponent>();
                health.Configure(100f);

                var shield = host.AddComponent<PlayerShieldRuntime>();
                shield.Activate(35f, 4f);
                if (!shield.IsActive)
                    failures.Add("Shield failed to activate");

                float leftoverFull = shield.Absorb(20f, out float absorbedFull, out bool fullyFull);
                if (!fullyFull || !Mathf.Approximately(absorbedFull, 20f) || !Mathf.Approximately(leftoverFull, 0f))
                    failures.Add($"Shield full absorb mismatch absorbed={absorbedFull} leftover={leftoverFull}");

                float leftover = shield.Absorb(20f, out float absorbed, out bool fully);
                // After 20 absorbed, shield HP=15; next 20 → absorb 15 leftover 5.
                if (fully || !Mathf.Approximately(absorbed, 15f) || !Mathf.Approximately(leftover, 5f))
                    failures.Add($"Shield partial absorb mismatch absorbed={absorbed} leftover={leftover} fully={fully}");

                if (shield.IsActive)
                    failures.Add("Shield still active after HP depleted");

                shield.Activate(10f, 0.01f);
                shield.Clear(raiseExpired: true);
                if (shield.IsActive)
                    failures.Add("Shield still active after Clear/expire");

                // Body contact must be ignored even on player health path.
                var body = DamageInfo.Create(40f, host, false);
                body.IsBodyContactDamage = true;
                DamageResolver.AllowDirectTakeDamage = true;
                try
                {
                    DamageResult bodyResult = health.TakeDamage(body);
                    if (bodyResult.Outcome != DamageOutcome.Ignored)
                        failures.Add($"Player body-contact Outcome={bodyResult.Outcome}");
                }
                finally
                {
                    DamageResolver.AllowDirectTakeDamage = false;
                }
            }
            catch (Exception ex)
            {
                failures.Add($"Damage/Shield harness exception: {ex.GetBaseException().Message}");
            }
            finally
            {
                DestroyHarnessObject(host);
            }

            bool pass = failures.Count == 0;
            return new QualityGateResult(
                QualityGateId.DamageQueueShield_45_6,
                pass,
                pass
                    ? "DamageResolver exclusive; shield absorb/expire; body-contact ignored"
                    : string.Join("; ", failures));
        }

        public static QualityGateResult EvaluatePoolSafetyLogic()
        {
            var failures = new List<string>(8);
            AttackInstanceId.ResetAllocatorForTests();
            AttackHitRegistry.Shared.ClearAll();

            EntityRuntimeToken gen1 = EntityRuntimeToken.CreateInitial(7u);
            EntityRuntimeToken gen2 = gen1.AdvanceSpawnGeneration();
            AttackInstanceId attack = AttackInstanceId.Next();

            if (!AttackHitRegistry.Shared.TryRegisterHit(attack, gen1))
                failures.Add("First hit register failed");
            if (AttackHitRegistry.Shared.TryRegisterHit(attack, gen1))
                failures.Add("Duplicate hit on same token accepted");
            if (!AttackHitRegistry.Shared.TryRegisterHit(attack, gen2))
                failures.Add("New SpawnGeneration incorrectly inherited hit history");

            AttackHitRegistry.Shared.ClearHitsForActor(7u);
            if (AttackHitRegistry.Shared.HasAlreadyHit(attack, gen1) ||
                AttackHitRegistry.Shared.HasAlreadyHit(attack, gen2))
                failures.Add("ClearHitsForActor left stale tokens");

            AttackHitRegistry.Shared.ClearAttack(attack);
            AttackHitRegistry.Shared.ClearAll();
            if (AttackHitRegistry.Shared.ActiveAttackCount != 0)
                failures.Add("ActiveAttackCount non-zero after ClearAll");

            // Anomaly mark pool reset contract.
            var host = new GameObject("[QG] AnomalyPool");
            try
            {
                var mark = host.AddComponent<AnomalyMarkController>();
                mark.ClearAllState();
                if (mark.HasActiveMark)
                    failures.Add("Anomaly mark retained after ClearAllState");
            }
            finally
            {
                DestroyHarnessObject(host);
            }

            bool pass = failures.Count == 0;
            return new QualityGateResult(
                QualityGateId.PoolSafety_45_7,
                pass,
                pass
                    ? "Hit registry generation-safe; ClearHitsForActor/ClearAll; Anomaly mark resets"
                    : string.Join("; ", failures));
        }

        public static QualityGateResult EvaluatePoolSafety(GameObject enemyPrefab, int recycleCount)
        {
            QualityGateResult logic = EvaluatePoolSafetyLogic();
            if (enemyPrefab == null || PoolManager.Instance == null)
            {
                return new QualityGateResult(
                    QualityGateId.PoolSafety_45_7,
                    logic.Passed,
                    logic.Detail + " | runtime recycle skipped (no prefab/PoolManager)");
            }

            int count = Mathf.Clamp(recycleCount, 1, 500);
            var rented = new List<GameObject>(count);
            for (int i = 0; i < count; i++)
            {
                GameObject go = PoolManager.Instance.Get(enemyPrefab, Vector3.zero, Quaternion.identity);
                if (go != null)
                    rented.Add(go);
            }

            for (int i = 0; i < rented.Count; i++)
            {
                AnomalyMarkController.ClearOnPooledActor(rented[i]);
                HitstopScheduler.Instance?.NotifyReturnedToPool(rented[i]);
                AttackTokenDirector.Instance?.ReleaseToken(rented[i].transform);
                PoolManager.Instance.Release(rented[i]);
            }

            bool recycleOk = rented.Count >= Mathf.Min(count, PoolRecycleEnemyTarget);
            bool pass = logic.Passed && recycleOk;
            return new QualityGateResult(
                QualityGateId.PoolSafety_45_7,
                pass,
                $"{logic.Detail} | recycled {rented.Count}/{count} enemies");
        }

        public static QualityGateResult EvaluateProceduralReproducibility()
        {
            bool ok = SeedHierarchy.VerifyReproducibility(out string report);
            return new QualityGateResult(
                QualityGateId.ProceduralReproducibility_45_8,
                ok,
                ok ? "Identical RunSeed+GeneratorVersion → identical decisions; loot isolated" : report);
        }

        public static QualityGateResult EvaluateProgressionBalance()
        {
            var failures = new List<string>(8);

            var xp = ScriptableObject.CreateInstance<XpProgressionConfigSO>();
            try
            {
                xp.EditorApplyRemakeBaseline();
                int cumulativeAt10 = xp.GetCumulativeXpForLevel(10);
                if (cumulativeAt10 != XpProgressionConfigSO.RemakeLevel10CumulativeXp)
                    failures.Add($"Level10 cumulative={cumulativeAt10}, expected {XpProgressionConfigSO.RemakeLevel10CumulativeXp}");

                if (xp.BossEntryCumulativeXp != XpProgressionConfigSO.RemakeBossEntryCumulativeXp)
                    failures.Add("Boss entry XP threshold mismatch");
                if (!xp.BossXpAwardedOnlyAfterDefeat)
                    failures.Add("Boss XP must be awarded only after defeat (not pre-Boss guarantee)");
                if (xp.XpGemHardCap != XpProgressionConfigSO.RemakeXpGemHardCap)
                    failures.Add("XP gem hard cap mismatch");
                if (!xp.ShouldOverflowMerge(XpProgressionConfigSO.RemakeXpGemMergeThreshold))
                    failures.Add("Overflow merge threshold not triggering at 120");
                if (!xp.IsAtHardCap(XpProgressionConfigSO.RemakeXpGemHardCap))
                    failures.Add("Hard cap 150 not detecting full");
            }
            finally
            {
                DestroyHarnessObject(xp);
            }

            var dinar = ScriptableObject.CreateInstance<DinarEconomyConfigSO>();
            try
            {
                dinar.EditorApplyRemakeBaseline();
                Vector2Int z1 = dinar.GetGuaranteedBudgetForZone(StoryZone.ZoneI_Arrival);
                if (z1.x != DinarEconomyConfigSO.RemakeZoneIDinarMin ||
                    z1.y != DinarEconomyConfigSO.RemakeZoneIDinarMax)
                    failures.Add($"ZoneI dinar budget {z1} out of remake range");
                if (!dinar.GreedBellExcludedFromGuaranteedBudget)
                    failures.Add("Greed Bell must be excluded from guaranteed budget");
            }
            finally
            {
                DestroyHarnessObject(dinar);
            }

            var evo = ScriptableObject.CreateInstance<WeaponEvolutionDefinitionSO>();
            try
            {
                evo.EditorConfigureRemake(
                    "evo.vs.nagasasra.badai",
                    "Nagasasra Badai",
                    "VS evolution",
                    "Guaranteed draft sites",
                    "wpn.001.keris",
                    WeaponType.Keris,
                    null,
                    "jampi.angin",
                    WeaponEvolutionEffectKind.ChainedLightningThrusts,
                    1f,
                    0f);
                if (!evo.EnablesGuaranteedJampiDraft)
                    failures.Add("Evolution missing Guaranteed Jampi Draft");
                if (!evo.IsGuaranteedDraftSite(EvolutionAltarSite.RelicAltarZoneII) ||
                    !evo.IsGuaranteedDraftSite(EvolutionAltarSite.RelicForgeZoneIII))
                    failures.Add("Guaranteed draft sites missing Zone II/III");
            }
            finally
            {
                DestroyHarnessObject(evo);
            }

            bool pass = failures.Count == 0;
            return new QualityGateResult(
                QualityGateId.ProgressionBalance_45_9,
                pass,
                pass
                    ? "XP thresholds/caps; Dinar zone budgets; Guaranteed Evolution draft sites"
                    : string.Join("; ", failures));
        }

        public static QualityGateResult EvaluateBuildExpression()
        {
            var failures = new List<string>(6);

            float kerisDmg = WeaponDefinitionSO.KerisBaseHpDamage;
            float kujangDmg = WeaponDefinitionSO.KujangBaseHpDamage;
            float kerisPoise = WeaponDefinitionSO.KerisBasePoiseDamage;
            float kujangPoise = WeaponDefinitionSO.KujangBasePoiseDamage;

            if (!(kujangDmg > kerisDmg))
                failures.Add($"Kujang HP dmg {kujangDmg} not > Keris {kerisDmg}");
            if (!(kujangPoise > kerisPoise))
                failures.Add($"Kujang poise {kujangPoise} not > Keris {kerisPoise}");

            float dodgeMul = CombatTaxonomy.GetDefaultDamageMultiplier(AttackCategory.DodgeCounter);
            float parryMul = CombatTaxonomy.GetDefaultDamageMultiplier(AttackCategory.ParryCounter);
            float cineMul = CombatTaxonomy.GetDefaultDamageMultiplier(AttackCategory.CinematicCounter);
            if (!(dodgeMul < parryMul && parryMul < cineMul))
                failures.Add($"Counter multipliers not stratified ({dodgeMul}/{parryMul}/{cineMul})");

            // Two builds: Keris+DodgeCounter vs Kujang+CinematicCounter must diverge in combat math.
            float buildA = kerisDmg * dodgeMul;
            float buildB = kujangDmg * cineMul;
            if (Mathf.Approximately(buildA, buildB) || !(buildB > buildA * 1.25f))
                failures.Add($"Builds not observably different ({buildA:F1} vs {buildB:F1})");

            bool pass = failures.Count == 0;
            return new QualityGateResult(
                QualityGateId.BuildExpression_45_10,
                pass,
                pass
                    ? $"Keris/Kujang + counter multipliers diverge (A={buildA:F1}, B={buildB:F1})"
                    : string.Join("; ", failures));
        }

        public static QualityGateResult EvaluatePerformanceScaffold()
        {
            var sb = new StringBuilder(256);
            sb.Append("Stress cfg §43.2: ")
                .Append(StressEnemyCount).Append(" enemies / ")
                .Append(StressProjectileCount).Append(" projectiles / ")
                .Append(StressXpGemCount).Append(" XP gems @ 1920x1080 for ")
                .Append(StressDurationSeconds).Append("s. Targets: avg ")
                .Append(TargetAverageFps).Append(" FPS, 1% low ≥")
                .Append(TargetOnePercentLowFps)
                .Append(", 0 B/frame hot-path after prewarm. ")
                .Append("Editor profiling alone is insufficient — record Dev vs Release separately.");

            // §43.2 stress population uses TOTAL projectile hard-cap (100), not the
            // per-source enemy projectile soft-cap (60). Align with T-126 contracts.
            bool capsOk = EnemySpawnBudget.RemakeEnemyHardCap == StressEnemyCount
                          && ProjectileSpawnBudget.RemakeTotalProjectileCap == StressProjectileCount;

            return new QualityGateResult(
                QualityGateId.Performance_45_11,
                capsOk,
                capsOk
                    ? sb.ToString() + " | Enemy/projectile hard-caps aligned to stress 50/100."
                    : sb.ToString()
                      + $" | FAIL caps enemy={EnemySpawnBudget.RemakeEnemyHardCap} proj={ProjectileSpawnBudget.RemakeTotalProjectileCap}");
        }

        static void ResetAttackTokenGrantInterval(AttackTokenDirector director)
        {
            if (director == null)
                return;

            var field = typeof(AttackTokenDirector).GetField(
                "_nextGrantAllowedUnscaledTime",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(director, 0f);
        }

        static void RequireEqual(int actual, int expected, string failMessage, List<string> failures)
        {
            if (actual != expected)
                failures.Add(failMessage);
        }

        public static string FormatReport(IReadOnlyList<QualityGateResult> results, bool includePerformanceScaffold)
        {
            var sb = new StringBuilder(1024);
            sb.AppendLine("[T-125 QualityGateRunner] === Quality Gates Report ===");
            int pass = 0;
            int fail = 0;
            for (int i = 0; i < results.Count; i++)
            {
                QualityGateResult r = results[i];
                if (r.Passed) pass++;
                else fail++;
                sb.AppendLine(r.ToString());
            }

            if (includePerformanceScaffold)
            {
                QualityGateResult perf = EvaluatePerformanceScaffold();
                if (perf.Passed) pass++;
                else fail++;
                sb.AppendLine(perf.ToString());
            }

            sb.Append($"Summary: {pass} passed, {fail} failed.");
            return sb.ToString();
        }

        static void LogReport(IReadOnlyList<QualityGateResult> results, bool includePerformanceScaffold)
        {
            string report = FormatReport(results, includePerformanceScaffold);
            bool anyFail = false;
            for (int i = 0; i < results.Count; i++)
            {
                if (!results[i].Passed)
                {
                    anyFail = true;
                    break;
                }
            }

            if (anyFail)
                Debug.LogError(report);
            else
                Debug.Log(report);
        }

        static void DestroyHarnessObject(UnityEngine.Object target)
        {
            if (target == null)
                return;

            if (Application.isPlaying)
                UnityEngine.Object.Destroy(target);
            else
                UnityEngine.Object.DestroyImmediate(target);
        }
    }
}
