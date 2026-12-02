using System;
using TheLastSasak.Data;
using TheLastSasak.Player.Stats;
using UnityEngine;

namespace TheLastSasak.Enemy.Combat
{
    public enum EnemyPoisePresentation : byte
    {
        /// <summary>§17.2 Ordinary — internal HitReactionRecovery only; no visible Poise bar.</summary>
        OrdinaryHitReaction = 0,
        /// <summary>§12.3 / §17.3 Elite & Boss — visible EnemyHealthPoise meter.</summary>
        EliteBossPoise = 1
    }

    /// <summary>
    /// Enemy HP + Poise authority (Re-make §12.1–12.3 / §17.2–17.3). ReplaceBridge over shared Health
    /// for enemies; Poise is resolved independently from HP (§12.1).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyHealthPoise : MonoBehaviour, IDamageable, IHealthStatReceiver, IPoolable
    {
        public const float RemakeStunDurationSeconds = 3.0f;
        public const float RemakePartialPoiseRecoveryDelaySeconds = 4.0f;
        public const float RemakePoiseRecoveryPerSecond = 15f;
        public const float RemakeOrdinaryHitReactionRecoverySeconds = 0.45f;
        /// <summary>§17.3 — damage vulnerability while Stunned after Poise break.</summary>
        public const float RemakeStunDamageVulnerability = 1.50f;

        [Header("Presentation")]
        [SerializeField] private EnemyPoisePresentation presentation = EnemyPoisePresentation.OrdinaryHitReaction;
        [SerializeField] private bool showPoiseBar;
        [SerializeField] private bool resistsOrdinaryHitstunWhilePoiseAboveZero;

        [Header("HP")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth;
        [SerializeField] private global::Health legacyHealthAdapter;

        [Header("Poise (§12.3)")]
        [SerializeField] private float maxPoise;
        [SerializeField] private float currentPoise;
        [SerializeField] private float stunDuration = RemakeStunDurationSeconds;
        [SerializeField] private float partialRecoveryDelay = RemakePartialPoiseRecoveryDelaySeconds;
        [SerializeField] private float poiseRecoveryPerSecond = RemakePoiseRecoveryPerSecond;
        [SerializeField] private float hitReactionRecoveryDuration = RemakeOrdinaryHitReactionRecoverySeconds;

        [Header("Legacy Adapter")]
        [SerializeField] private StaggerComponent staggerAdapter;

        float _stunRemaining;
        float _timeSincePoiseDamage;
        float _hitReactionRemaining;
        bool _poiseBrokenThisCycle;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public bool IsDead { get; private set; }
        public PoolLeaseId CurrentLeaseId { get; private set; }

        public EnemyPoisePresentation Presentation => presentation;
        public bool ShowsPoiseBar => showPoiseBar && presentation == EnemyPoisePresentation.EliteBossPoise;
        public float MaxPoise => maxPoise;
        public float CurrentPoise => currentPoise;
        public float PoiseNormalized => maxPoise > 0.0001f ? Mathf.Clamp01(currentPoise / maxPoise) : 0f;
        public bool IsStunned => _stunRemaining > 0f;
        public bool IsInHitReactionRecovery => _hitReactionRemaining > 0f;
        public bool PoiseReductionDisabled => IsStunned;
        public bool ResistsOrdinaryHitstunWhilePoiseAboveZero => resistsOrdinaryHitstunWhilePoiseAboveZero;

        public event Action<float, float> OnHealthChanged;
        public event Action OnDied;
        public event Action OnPoiseBroken;
        public event Action OnStunEnded;
        public event Action<float, float> OnPoiseChanged;
        public event Action OnHitReactionStarted;

        void Awake()
        {
            if (legacyHealthAdapter == null)
                legacyHealthAdapter = GetComponent<global::Health>();
            if (staggerAdapter == null)
                staggerAdapter = GetComponent<StaggerComponent>();

            if (currentHealth <= 0f)
                currentHealth = maxHealth;
            if (presentation == EnemyPoisePresentation.EliteBossPoise && currentPoise <= 0f && maxPoise > 0f)
                currentPoise = maxPoise;

            SyncLegacyHealth(mirrorCurrent: true);
            SyncStaggerAdapter();
        }

        void OnEnable()
        {
            legacyHealthAdapter?.BindEnemyHealthAuthority(this);
            staggerAdapter?.BindEnemyPoiseAuthority(this);
        }

        void OnDisable()
        {
            legacyHealthAdapter?.UnbindEnemyHealthAuthority(this);
            staggerAdapter?.UnbindEnemyPoiseAuthority(this);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsDead)
                return;

            if (_hitReactionRemaining > 0f)
                _hitReactionRemaining = Mathf.Max(0f, _hitReactionRemaining - dt);

            if (_stunRemaining > 0f)
            {
                _stunRemaining -= dt;
                if (_stunRemaining <= 0f)
                    EndStunRestorePoise();
                return;
            }

            if (presentation != EnemyPoisePresentation.EliteBossPoise || maxPoise <= 0f)
                return;

            if (currentPoise >= maxPoise)
            {
                _timeSincePoiseDamage = 0f;
                return;
            }

            _timeSincePoiseDamage += dt;
            if (_timeSincePoiseDamage < partialRecoveryDelay)
                return;

            float before = currentPoise;
            currentPoise = Mathf.Min(maxPoise, currentPoise + poiseRecoveryPerSecond * dt);
            if (!Mathf.Approximately(before, currentPoise))
            {
                RaisePoiseChanged();
                SyncStaggerAdapter();
            }
        }

        public void ConfigureFromDefinition(EnemyDefinitionSO definition)
        {
            if (definition == null)
                return;

            maxHealth = Mathf.Max(1f, definition.MaxHealth);
            bool eliteBoss = definition.IsEliteOrBoss
                             || definition.MaxPoise > 0f
                             || definition.RemakeRosterArchetype == EnemyRosterArchetype.EliteTank
                             || definition.RemakeRosterArchetype == EnemyRosterArchetype.Boss;

            presentation = eliteBoss
                ? EnemyPoisePresentation.EliteBossPoise
                : EnemyPoisePresentation.OrdinaryHitReaction;
            showPoiseBar = eliteBoss;
            maxPoise = Mathf.Max(0f, definition.MaxPoise);
            resistsOrdinaryHitstunWhilePoiseAboveZero = definition.ResistsOrdinaryHitstunWhilePoiseAboveZero;

            // §20.4 Rust Bear — Elite Tank always resists ordinary hitstun while Poise remains.
            if (definition.RemakeRosterArchetype == EnemyRosterArchetype.EliteTank && maxPoise > 0f)
            {
                presentation = EnemyPoisePresentation.EliteBossPoise;
                showPoiseBar = true;
                resistsOrdinaryHitstunWhilePoiseAboveZero = true;
                if (maxPoise < CombatTaxonomy.RustBearPoise * 0.5f)
                    maxPoise = CombatTaxonomy.RustBearPoise;
            }

            ResetCombatState(fillHealth: true);
            EnsureElitePoiseBarPresenter();
        }

        /// <summary>§17.3 / CombatCalculator — multiplier applied while <see cref="IsStunned"/>.</summary>
        public float StunDamageVulnerability =>
            IsStunned ? RemakeStunDamageVulnerability : 1f;

        /// <summary>
        /// True when ordinary HitReactionRecovery must be suppressed (§20.4 / §17.3).
        /// </summary>
        public bool ShouldResistOrdinaryHitstun =>
            presentation == EnemyPoisePresentation.EliteBossPoise
            && resistsOrdinaryHitstunWhilePoiseAboveZero
            && currentPoise > 0f
            && !IsStunned;

        void EnsureElitePoiseBarPresenter()
        {
            if (presentation != EnemyPoisePresentation.EliteBossPoise || maxPoise <= 0f)
                return;

            ElitePoiseBarPresenter presenter = GetComponent<ElitePoiseBarPresenter>();
            if (presenter == null)
                presenter = gameObject.AddComponent<ElitePoiseBarPresenter>();
            presenter.EnsurePresentation();
        }

        public void ConfigurePoise(
            EnemyPoisePresentation mode,
            float poiseMax,
            bool visibleBar,
            bool resistHitstunWhilePoiseUp = false)
        {
            presentation = mode;
            maxPoise = Mathf.Max(0f, poiseMax);
            showPoiseBar = visibleBar && mode == EnemyPoisePresentation.EliteBossPoise;
            resistsOrdinaryHitstunWhilePoiseAboveZero = resistHitstunWhilePoiseUp;
            currentPoise = maxPoise;
            RaisePoiseChanged();
            SyncStaggerAdapter();
        }

        public void Configure(float maxHp)
        {
            maxHealth = Mathf.Max(1f, maxHp);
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
            SyncLegacyHealth(mirrorCurrent: true);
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
            SyncLegacyHealth(mirrorCurrent: true);
        }

        public void ResetHealth()
        {
            IsDead = false;
            currentHealth = maxHealth;
            RaiseHealthChanged();
            SyncLegacyHealth(mirrorCurrent: true);
        }

        public void ResetCombatState(bool fillHealth)
        {
            IsDead = false;
            if (fillHealth)
                currentHealth = maxHealth;

            currentPoise = maxPoise;
            _stunRemaining = 0f;
            _timeSincePoiseDamage = 0f;
            _hitReactionRemaining = 0f;
            _poiseBrokenThisCycle = false;

            RaiseHealthChanged();
            RaisePoiseChanged();
            SyncLegacyHealth(mirrorCurrent: true);
            SyncStaggerAdapter();
        }

        public void OnRentFromPool(PoolLeaseId leaseId)
        {
            CurrentLeaseId = leaseId;
            ResetCombatState(fillHealth: true);
        }

        public void OnReturnToPool()
        {
            CurrentLeaseId = default;
            _stunRemaining = 0f;
            _hitReactionRemaining = 0f;
            _timeSincePoiseDamage = 0f;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return;

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            RaiseHealthChanged();
            SyncLegacyHealth(mirrorCurrent: true);
        }

        public DamageResult TakeDamage(DamageInfo damageInfo)
        {
            if (DamageResolver.ResolvingDepth <= 0 && !DamageResolver.AllowDirectTakeDamage)
            {
                if (DamageResolver.Instance != null)
                    return DamageResolver.Instance.Resolve(this, damageInfo);

                if (CombatSystem.Instance != null)
                    return CombatSystem.Instance.ApplyDamage(this, damageInfo);

                Debug.LogError($"[{nameof(EnemyHealthPoise)}] TakeDamage blocked — no DamageResolver (§11.1).", this);
                return DamageResult.Ignored;
            }

            if (IsDead)
                return DamageResult.Ignored;

            if (damageInfo.Amount <= 0f)
                return DamageResult.Ignored;

            // Ordinary HitReactionRecovery: first valid hit starts 0.45s; later hits still deal damage (§17.2).
            bool startedReaction = false;
            if (presentation == EnemyPoisePresentation.OrdinaryHitReaction)
            {
                if (_hitReactionRemaining <= 0f)
                {
                    _hitReactionRemaining = Mathf.Max(0.0001f, hitReactionRecoveryDuration);
                    startedReaction = true;
                    OnHitReactionStarted?.Invoke();
                }
            }
            else if (resistsOrdinaryHitstunWhilePoiseAboveZero && currentPoise > 0f && !IsStunned)
            {
                // Elite tank: no ordinary hitstun while Poise remains (§20.4) — HP still applies.
            }

            float applied = Mathf.Min(currentHealth, damageInfo.Amount);
            currentHealth = Mathf.Max(0f, currentHealth - damageInfo.Amount);

            DamageResult result;
            if (currentHealth <= 0f)
            {
                IsDead = true;
                ClearAllCombatStatesOnDeath();
                RaiseHealthChanged();
                SyncLegacyHealth(mirrorCurrent: true);
                if (legacyHealthAdapter != null)
                    GameEvents.RaiseEntityDied(legacyHealthAdapter);
                OnDied?.Invoke();
                result = DamageResult.Killed(applied);
            }
            else
            {
                RaiseHealthChanged();
                SyncLegacyHealth(mirrorCurrent: true);
                result = DamageResult.Applied(applied, currentHealth);
            }

            // Suppress unused warning for clarity in call sites that care about first reaction.
            _ = startedReaction;
            return result;
        }

        /// <summary>
        /// Independent Poise write (§12.1). Disabled during Stun. Ordinary presentation ignores Poise meter.
        /// </summary>
        public float ApplyPoiseDamage(float amount, bool bypassStunLock = false)
        {
            if (IsDead || amount <= 0f)
                return 0f;

            if (presentation != EnemyPoisePresentation.EliteBossPoise || maxPoise <= 0f)
                return 0f;

            if (!bypassStunLock && PoiseReductionDisabled)
                return 0f;

            float applied = Mathf.Min(currentPoise, amount);
            currentPoise = Mathf.Max(0f, currentPoise - amount);
            _timeSincePoiseDamage = 0f;
            RaisePoiseChanged();
            SyncStaggerAdapter();

            if (currentPoise <= 0f && !_poiseBrokenThisCycle)
                EnterStun();

            return applied;
        }

        public bool TryBeginOrdinaryHitReaction()
        {
            if (presentation != EnemyPoisePresentation.OrdinaryHitReaction || IsDead)
                return false;

            if (_hitReactionRemaining > 0f)
                return false;

            _hitReactionRemaining = Mathf.Max(0.0001f, hitReactionRecoveryDuration);
            OnHitReactionStarted?.Invoke();
            return true;
        }

        void EnterStun()
        {
            _poiseBrokenThisCycle = true;
            currentPoise = 0f;
            _stunRemaining = Mathf.Max(0.0001f, stunDuration);
            RaisePoiseChanged();
            SyncStaggerAdapter();
            OnPoiseBroken?.Invoke();

            EnemyBrain brain = GetComponent<EnemyBrain>();
            brain?.ResetBrain();
        }

        void EndStunRestorePoise()
        {
            _stunRemaining = 0f;
            currentPoise = maxPoise;
            _poiseBrokenThisCycle = false;
            _timeSincePoiseDamage = 0f;
            RaisePoiseChanged();
            SyncStaggerAdapter();
            OnStunEnded?.Invoke();
        }

        void ClearAllCombatStatesOnDeath()
        {
            _stunRemaining = 0f;
            _hitReactionRemaining = 0f;
            _timeSincePoiseDamage = 0f;
            _poiseBrokenThisCycle = false;
            currentPoise = 0f;
            RaisePoiseChanged();
            SyncStaggerAdapter();
        }

        void RaiseHealthChanged() => OnHealthChanged?.Invoke(currentHealth, maxHealth);

        void RaisePoiseChanged() => OnPoiseChanged?.Invoke(currentPoise, maxPoise);

        void SyncLegacyHealth(bool mirrorCurrent)
        {
            if (legacyHealthAdapter == null)
                return;

            legacyHealthAdapter.MirrorFromEnemyHealth(this, mirrorCurrent);
        }

        void SyncStaggerAdapter()
        {
            if (staggerAdapter == null)
                return;

            // Legacy StaggerComponent filled toward break; mirror as (Max - CurrentPoise) build-up.
            staggerAdapter.MirrorFromEnemyPoise(this);
        }
    }
}
