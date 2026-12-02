using System;
using System.Collections.Generic;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Player.Stats;
using UnityEngine;

namespace TheLastSasak.Player.Health
{
    /// <summary>
    /// Player HP authority + serialized damage queue (§11.5–11.7 / §45.6 / §46.3).
    /// Sole player HP writer when present. Routes through <see cref="DamageResolver"/> for final amounts.
    /// Legacy <see cref="global::Health"/> AdapterWraps here until removed from the Player prefab.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(InvulnerabilityHandler))]
    public sealed class PlayerHealthComponent : MonoBehaviour, IDamageable, IHealthStatReceiver
    {
        public const float DefaultBaseMaxHp = PlayerBaseStatsSO.RemakeBaseMaxHp;
        public const float DefaultPostHitGraceSeconds = PlayerBaseStatsSO.RemakePostHitDirectDamageGraceSeconds;
        public const float DefaultEnvTickIntervalSeconds = PlayerBaseStatsSO.RemakeEnvironmentalHazardTickIntervalSeconds;

        [Header("Baseline (§11.5)")]
        [SerializeField] private PlayerBaseStatsSO baseStats;
        [SerializeField] private float maxHealth = DefaultBaseMaxHp;
        [SerializeField] private float currentHealth;
        [SerializeField] private float postHitDirectDamageGrace = DefaultPostHitGraceSeconds;
        [SerializeField] private float environmentalHazardTickInterval = DefaultEnvTickIntervalSeconds;

        [Header("Wiring")]
        [SerializeField] private InvulnerabilityHandler invulnerability;
        [SerializeField] private PlayerShieldRuntime shieldRuntime;
        [SerializeField] private global::Health legacyHealthAdapter;

        readonly Queue<DamageInfo> _damageQueue = new Queue<DamageInfo>(8);
        readonly HashSet<int> _resolvedAttackIdsInWindow = new HashSet<int>();

        bool _isResolvingQueue;
        float _directGraceRemaining;
        float _envTickCooldownRemaining;
        int _lastAcceptedEnvSourceId;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public bool IsDead { get; private set; }
        public bool IsDirectHitGraceActive => _directGraceRemaining > 0f;
        public bool IsDashIFramesActive => invulnerability != null && invulnerability.IsDashIFramesActive;
        public PlayerShieldRuntime Shield => shieldRuntime;
        public PlayerBaseStatsSO BaseStats => baseStats;

        public event Action<float, float> OnHealthChanged;
        public event Action OnDied;
        public event Action<DamageInfo, DamageResult> OnDamageResolved;

        void Awake()
        {
            if (invulnerability == null)
                invulnerability = GetComponent<InvulnerabilityHandler>();
            if (shieldRuntime == null)
                shieldRuntime = GetComponent<PlayerShieldRuntime>();
            if (legacyHealthAdapter == null)
                legacyHealthAdapter = GetComponent<global::Health>();

            ApplyBaselineFromStatsAsset();
            if (currentHealth <= 0f)
                currentHealth = maxHealth;

            SyncLegacyAdapter(mirrorCurrent: true);
        }

        void OnEnable()
        {
            if (legacyHealthAdapter != null)
                legacyHealthAdapter.BindPlayerHealthAuthority(this);
        }

        void OnDisable()
        {
            if (legacyHealthAdapter != null)
                legacyHealthAdapter.UnbindPlayerHealthAuthority(this);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_directGraceRemaining > 0f)
            {
                _directGraceRemaining -= dt;
                if (_directGraceRemaining <= 0f)
                {
                    _directGraceRemaining = 0f;
                    _resolvedAttackIdsInWindow.Clear();
                }
            }

            if (_envTickCooldownRemaining > 0f)
                _envTickCooldownRemaining = Mathf.Max(0f, _envTickCooldownRemaining - dt);
        }

        public void ConfigureFromStats(PlayerBaseStatsSO stats)
        {
            baseStats = stats;
            ApplyBaselineFromStatsAsset();
            ResetHealth();
        }

        public void Configure(float max)
        {
            maxHealth = Mathf.Max(1f, max);
            ResetHealth();
        }

        public void SyncInitialMaxHealth(float initialMax, bool fillCurrentToMax)
        {
            maxHealth = Mathf.Max(1f, initialMax);
            if (!IsDead)
            {
                currentHealth = fillCurrentToMax
                    ? maxHealth
                    : Mathf.Clamp(currentHealth, 1f, maxHealth);
            }

            RaiseHealthChanged();
            SyncLegacyAdapter(mirrorCurrent: true);
        }

        public void ApplyMaxHealthChange(float previousMaxHealth, float newMaxHealth, MaxHealthRecalculationPolicy policy)
        {
            float clampedMax = Mathf.Max(1f, newMaxHealth);
            float effectivePrevMax = previousMaxHealth > 0f ? previousMaxHealth : maxHealth;
            maxHealth = clampedMax;

            if (!IsDead)
            {
                float resolved = HealthPolicyUtility.ResolveNewCurrentHealth(
                    currentHealth,
                    effectivePrevMax,
                    maxHealth,
                    policy);
                currentHealth = Mathf.Clamp(resolved, 1f, maxHealth);
            }

            RaiseHealthChanged();
            SyncLegacyAdapter(mirrorCurrent: true);
        }

        public void SetMaxHealth(float newMax, bool healDifference = false)
        {
            float clampedMax = Mathf.Max(1f, newMax);
            float diff = clampedMax - maxHealth;
            maxHealth = clampedMax;

            if (!IsDead)
            {
                if (healDifference && diff > 0f)
                    currentHealth = Mathf.Min(maxHealth, currentHealth + diff);
                else
                    currentHealth = Mathf.Clamp(currentHealth, 1f, maxHealth);
            }

            RaiseHealthChanged();
            SyncLegacyAdapter(mirrorCurrent: true);
        }

        public void ResetHealth()
        {
            IsDead = false;
            currentHealth = maxHealth;
            _directGraceRemaining = 0f;
            _envTickCooldownRemaining = 0f;
            _lastAcceptedEnvSourceId = 0;
            _resolvedAttackIdsInWindow.Clear();
            _damageQueue.Clear();
            shieldRuntime?.Clear(raiseExpired: false);
            invulnerability?.Clear();
            RaiseHealthChanged();
            SyncLegacyAdapter(mirrorCurrent: true);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return;

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            RaiseHealthChanged();
            SyncLegacyAdapter(mirrorCurrent: true);
        }

        /// <summary>Activates Perisai Sasak Shield via runtime pool (§11.7).</summary>
        public void ActivateShield(ArtifactDefinitionSO definition)
        {
            EnsureShieldRuntime();
            shieldRuntime.ActivateFromArtifact(definition);
        }

        public void ActivateShield(float shieldHp, float durationSeconds)
        {
            EnsureShieldRuntime();
            shieldRuntime.Activate(shieldHp, durationSeconds);
        }

        /// <summary>
        /// Serialized player damage path (§11.6). Always enters through DamageResolver for final amounts.
        /// </summary>
        public DamageResult TakeDamage(DamageInfo damageInfo)
        {
            // §2.3 Zero Body-Contact Damage — body overlap packets never reduce player HP.
            if (damageInfo.IsBodyContactDamage)
                return DamageResult.Ignored;

            if (DamageResolver.ResolvingDepth <= 0 && !DamageResolver.AllowDirectTakeDamage)
            {
                if (DamageResolver.Instance != null)
                    return DamageResolver.Instance.Resolve(this, damageInfo);

                if (CombatSystem.Instance != null)
                    return CombatSystem.Instance.ApplyDamage(this, damageInfo);

                Debug.LogError($"[{nameof(PlayerHealthComponent)}] TakeDamage blocked — no DamageResolver (§11.1).", this);
                return DamageResult.Ignored;
            }

            return EnqueueOrResolve(damageInfo);
        }

        /// <summary>
        /// Entry used by legacy <see cref="global::Health"/> AdapterWrap when DamageResolver already owns depth.
        /// </summary>
        public DamageResult EnqueueOrResolve(DamageInfo damageInfo)
        {
            if (_isResolvingQueue)
            {
                _damageQueue.Enqueue(damageInfo);
                return DamageResult.Ignored;
            }

            _isResolvingQueue = true;
            DamageResult last = DamageResult.Ignored;
            try
            {
                last = ResolveQueuedDamage(damageInfo);
                while (_damageQueue.Count > 0)
                {
                    DamageInfo next = _damageQueue.Dequeue();
                    DamageResult resolved = ResolveQueuedDamage(next);
                    if (resolved.Outcome != DamageOutcome.Ignored)
                        last = resolved;
                }
            }
            finally
            {
                _isResolvingQueue = false;
            }

            return last;
        }

        DamageResult ResolveQueuedDamage(DamageInfo info)
        {
            // 1. Dead?
            if (IsDead)
                return DamageResult.Ignored;

            // 2. Valid source / amount?
            if (info.Amount <= 0f && info.PoiseDamage <= 0f && info.Stagger <= 0f)
                return DamageResult.Ignored;

            bool isEnvironmental = info.IsEnvironmentalHazard;

            // 3. Dash I-Frames? (§5.2 / §5.4 — direct only; env ignores Dash I-Frames)
            if (invulnerability != null && invulnerability.BlocksDirectDamage(isEnvironmental))
            {
                if (IsDashIFramesActive)
                {
                    PerfectDodgeValidator dodgeValidator = GetComponent<PerfectDodgeValidator>();
                    dodgeValidator?.NotifyDirectAttackNegatedByIFrames(in info);
                }

                return DamageResult.Blocked;
            }

            // 4. Direct-hit grace?
            if (!isEnvironmental && IsDirectHitGraceActive)
                return DamageResult.Blocked;

            // 6+7. Environmental tick window / duplicate source window
            if (isEnvironmental)
            {
                if (!CanAcceptEnvironmentalTick(info))
                    return DamageResult.Blocked;
            }
            else if (info.AttackId != 0 && _resolvedAttackIdsInWindow.Contains(info.AttackId))
            {
                // 7. Same attack already resolved in the authorized window.
                return DamageResult.Blocked;
            }

            // 5. Shield eligibility + absorption (§11.7)
            float damageForHp = info.Amount;
            float absorbedByShield = 0f;
            bool fullyAbsorbed = false;
            bool shieldEligible = IsShieldEligible(in info);

            if (shieldEligible && shieldRuntime != null && shieldRuntime.IsActive && damageForHp > 0f)
            {
                damageForHp = shieldRuntime.Absorb(damageForHp, out absorbedByShield, out fullyAbsorbed);
            }

            // Accept the hit into grace / env tick policy before HP write.
            RegisterAcceptedHit(in info, isEnvironmental);

            if (fullyAbsorbed || damageForHp <= 0f)
            {
                // Applied with 0 HP loss so DamageResolver / feedback still treat it as an accepted hit (§11.7).
                DamageResult absorbed = DamageResult.Applied(0f, currentHealth);
                absorbed.AbsorbedByShield = absorbedByShield;
                OnDamageResolved?.Invoke(info, absorbed);
                return absorbed;
            }

            float applied = Mathf.Min(currentHealth, damageForHp);
            currentHealth = Mathf.Max(0f, currentHealth - damageForHp);

            DamageResult result;
            if (currentHealth <= 0f)
            {
                IsDead = true;
                shieldRuntime?.Clear(raiseExpired: false);
                RaiseHealthChanged();
                SyncLegacyAdapter(mirrorCurrent: true);
                if (legacyHealthAdapter != null)
                    GameEvents.RaiseEntityDied(legacyHealthAdapter);
                OnDied?.Invoke();
                result = DamageResult.Killed(applied);
            }
            else
            {
                RaiseHealthChanged();
                SyncLegacyAdapter(mirrorCurrent: true);
                result = DamageResult.Applied(applied, currentHealth);
            }

            result.AbsorbedByShield = absorbedByShield;
            OnDamageResolved?.Invoke(info, result);
            return result;
        }

        static bool IsShieldEligible(in DamageInfo info)
        {
            // Eligible unless explicitly opted out. Environmental follows §11.7 (may absorb).
            return !info.IgnoresShield;
        }

        bool CanAcceptEnvironmentalTick(in DamageInfo info)
        {
            if (_envTickCooldownRemaining > 0f)
                return false;

            // Reserved for future per-source windows; AttackId captured on accept.
            _ = info;
            return true;
        }

        void RegisterAcceptedHit(in DamageInfo info, bool isEnvironmental)
        {
            if (isEnvironmental)
            {
                _envTickCooldownRemaining = GetEnvTickInterval();
                _lastAcceptedEnvSourceId = info.AttackId != 0
                    ? info.AttackId
                    : info.Instigator != null ? info.Instigator.GetInstanceID() : 0;
                return;
            }

            _directGraceRemaining = GetPostHitGrace();
            if (info.AttackId != 0)
                _resolvedAttackIdsInWindow.Add(info.AttackId);
        }

        float GetPostHitGrace()
        {
            if (baseStats != null)
                return Mathf.Max(0f, baseStats.PostHitDirectDamageGrace);
            return Mathf.Max(0f, postHitDirectDamageGrace);
        }

        float GetEnvTickInterval()
        {
            if (baseStats != null)
                return Mathf.Max(0.0001f, baseStats.EnvironmentalHazardTickInterval);
            return Mathf.Max(0.0001f, environmentalHazardTickInterval);
        }

        void ApplyBaselineFromStatsAsset()
        {
            if (baseStats == null)
                return;

            maxHealth = Mathf.Max(1f, baseStats.BaseMaxHp);
            postHitDirectDamageGrace = baseStats.PostHitDirectDamageGrace;
            environmentalHazardTickInterval = baseStats.EnvironmentalHazardTickInterval;
        }

        void EnsureShieldRuntime()
        {
            if (shieldRuntime != null)
                return;

            shieldRuntime = GetComponent<PlayerShieldRuntime>();
            if (shieldRuntime == null)
                shieldRuntime = gameObject.AddComponent<PlayerShieldRuntime>();
        }

        void RaiseHealthChanged()
        {
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        void SyncLegacyAdapter(bool mirrorCurrent)
        {
            if (legacyHealthAdapter == null)
                return;

            legacyHealthAdapter.MirrorFromPlayerHealth(this, mirrorCurrent);
        }
    }
}
