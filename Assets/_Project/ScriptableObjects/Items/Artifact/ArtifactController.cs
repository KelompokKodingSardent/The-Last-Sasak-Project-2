using System;
using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Modifiers;
using TheLastSasak.Player.Health;
using UnityEngine;

namespace TheLastSasak.Items.Artifact
{
    /// <summary>
    /// Two-slot Active Artifact runtime (§15.1–15.5 / T-61).
    /// Cooldown starts on successful activation. Effects: Gendang Beleq AoE + Perisai Sasak Shield.
    /// Damage routes through <see cref="DamageResolver"/>; Shield through <see cref="PlayerShieldRuntime"/>.
    /// </summary>
    public class ArtifactController : MonoBehaviour
    {
        private const float DefaultActivationPresentationSeconds = 0.35f;
        private static readonly Collider[] AoEScratch = new Collider[48];

        [Header("Slot Configuration")]
        [Range(1, 4)]
        [SerializeField] private int maxArtifactSlots = 2;

        [Header("Initial Loadout (Optional / Testing)")]
        [SerializeField] private List<ArtifactDefinitionSO> startingArtifacts = new List<ArtifactDefinitionSO>();

        [Header("Validation Options")]
        [SerializeField] private bool allowEquipWithoutInventoryInEditor = true;

        [Header("Combat Wiring")]
        [SerializeField] private LayerMask enemyMask;
        [SerializeField] private float activationPresentationSeconds = DefaultActivationPresentationSeconds;

        [Header("Runtime State (Read Only)")]
        [SerializeField] private ArtifactDefinitionSO[] equippedArtifacts;

        private IWeaponSwitchGate _actionGate;
        private IItemOwnershipQuery _ownershipQuery;
        private PlayerCombatController _combat;
        private PlayerShieldRuntime _shieldRuntime;
        private PlayerHealthComponent _playerHealth;
        private float[] _cooldownRemaining;
        private bool _activationInProgress;
        private float _activationRemaining;
        private int _activatingSlot = -1;

        public event Action<int, ArtifactDefinitionSO> OnArtifactEquipped;
        public event Action<int, ArtifactDefinitionSO> OnArtifactUnequipped;
        public event Action OnArtifactsChanged;
        /// <summary>
        /// Fired after a successful activation request passes cooldown + §15.5 gate (T-53 / T-61).
        /// </summary>
        public event Action<int, ArtifactDefinitionSO> OnActivationRequested;
        public event Action<int, ArtifactDefinitionSO> OnActivationCompleted;
        public event Action<int, float> OnCooldownChanged;

        public int SlotCount => maxArtifactSlots;
        public IReadOnlyList<ArtifactDefinitionSO> EquippedArtifacts => equippedArtifacts;
        public bool IsActivationInProgress => _activationInProgress;
        public int ActivatingSlotIndex => _activatingSlot;

        private void Awake()
        {
            EnsureArrayInitialized();
            EnsureCooldownArray();
            _actionGate = GetComponent<IWeaponSwitchGate>();
            _ownershipQuery = GetComponent<IItemOwnershipQuery>();
            _combat = GetComponent<PlayerCombatController>();
            _shieldRuntime = GetComponent<PlayerShieldRuntime>();
            _playerHealth = GetComponent<PlayerHealthComponent>();
            if (enemyMask == 0)
                enemyMask = GameplayLayers.EnemyMask;
            if (activationPresentationSeconds <= 0f)
                activationPresentationSeconds = DefaultActivationPresentationSeconds;
        }

        private void Start()
        {
            ApplyInitialArtifacts();
        }

        private void Update()
        {
            TickCooldowns(Time.deltaTime);
            TickActivationPresentation(Time.deltaTime);
        }

        private void EnsureArrayInitialized()
        {
            if (equippedArtifacts == null || equippedArtifacts.Length != maxArtifactSlots)
                equippedArtifacts = new ArtifactDefinitionSO[maxArtifactSlots];
        }

        private void EnsureCooldownArray()
        {
            if (_cooldownRemaining != null && _cooldownRemaining.Length == maxArtifactSlots)
                return;

            float[] next = new float[maxArtifactSlots];
            if (_cooldownRemaining != null)
            {
                int copy = Mathf.Min(_cooldownRemaining.Length, next.Length);
                for (int i = 0; i < copy; i++)
                    next[i] = _cooldownRemaining[i];
            }

            _cooldownRemaining = next;
        }

        public void SetActionGate(IWeaponSwitchGate actionGate) => _actionGate = actionGate;

        public void SetOwnershipQuery(IItemOwnershipQuery ownershipQuery) => _ownershipQuery = ownershipQuery;

        public void ApplyInitialArtifacts()
        {
            EnsureArrayInitialized();
            EnsureCooldownArray();
            Array.Clear(equippedArtifacts, 0, equippedArtifacts.Length);
            for (int i = 0; i < _cooldownRemaining.Length; i++)
                _cooldownRemaining[i] = 0f;

            if (startingArtifacts != null)
            {
                int count = Mathf.Min(startingArtifacts.Count, maxArtifactSlots);
                for (int i = 0; i < count; i++)
                {
                    ArtifactDefinitionSO artifact = startingArtifacts[i];
                    if (artifact != null && !IsArtifactEquipped(artifact))
                    {
                        equippedArtifacts[i] = artifact;
                        OnArtifactEquipped?.Invoke(i, artifact);
                    }
                }
            }

            OnArtifactsChanged?.Invoke();
        }

        public bool TryEquipArtifact(int slotIndex, ArtifactDefinitionSO artifact)
        {
            EnsureArrayInitialized();
            EnsureCooldownArray();

            if (!IsValidSlotIndex(slotIndex))
            {
                Debug.LogWarning($"[ArtifactController] Index slot artefak tidak valid: {slotIndex}.", this);
                return false;
            }

            if (artifact == null)
            {
                Debug.LogWarning("[ArtifactController] Gagal equip: ArtifactDefinitionSO null.", this);
                return false;
            }

            if (!CanModifyArtifacts())
                return false;

            if (!VerifyOwnership(artifact))
            {
                Debug.LogWarning($"[ArtifactController] Artefak '{artifact.ItemId}' tidak dimiliki di Inventory.", this);
                return false;
            }

            int existingSlot = FindSlotOfArtifact(artifact);
            if (existingSlot != -1 && existingSlot != slotIndex)
            {
                Debug.LogWarning($"[ArtifactController] Artefak '{artifact.ItemId}' sudah terpasang di slot {existingSlot}.", this);
                return false;
            }

            if (equippedArtifacts[slotIndex] == artifact)
                return true;

            ArtifactDefinitionSO previous = equippedArtifacts[slotIndex];
            if (previous != null)
            {
                equippedArtifacts[slotIndex] = null;
                OnArtifactUnequipped?.Invoke(slotIndex, previous);
            }

            equippedArtifacts[slotIndex] = artifact;
            _cooldownRemaining[slotIndex] = 0f;
            OnArtifactEquipped?.Invoke(slotIndex, artifact);
            OnArtifactsChanged?.Invoke();
            return true;
        }

        public bool TryEquipArtifactAuto(ArtifactDefinitionSO artifact)
        {
            if (artifact == null)
                return false;

            int existingSlot = FindSlotOfArtifact(artifact);
            if (existingSlot != -1)
                return true;

            int emptySlot = FindFirstEmptySlot();
            int targetSlot = emptySlot != -1 ? emptySlot : 0;
            return TryEquipArtifact(targetSlot, artifact);
        }

        public bool TryUnequipArtifact(int slotIndex)
        {
            EnsureArrayInitialized();
            EnsureCooldownArray();

            if (!IsValidSlotIndex(slotIndex))
                return false;

            ArtifactDefinitionSO current = equippedArtifacts[slotIndex];
            if (current == null)
                return false;

            if (!CanModifyArtifacts())
                return false;

            equippedArtifacts[slotIndex] = null;
            _cooldownRemaining[slotIndex] = 0f;
            OnArtifactUnequipped?.Invoke(slotIndex, current);
            OnArtifactsChanged?.Invoke();
            return true;
        }

        public void ForceUnequipArtifact(ArtifactDefinitionSO artifact)
        {
            int slotIndex = FindSlotOfArtifact(artifact);
            if (slotIndex == -1)
                return;

            ArtifactDefinitionSO previous = equippedArtifacts[slotIndex];
            equippedArtifacts[slotIndex] = null;
            if (_cooldownRemaining != null && slotIndex < _cooldownRemaining.Length)
                _cooldownRemaining[slotIndex] = 0f;
            OnArtifactUnequipped?.Invoke(slotIndex, previous);
            OnArtifactsChanged?.Invoke();
        }

        public ArtifactDefinitionSO GetArtifactInSlot(int slotIndex)
        {
            EnsureArrayInitialized();
            return IsValidSlotIndex(slotIndex) ? equippedArtifacts[slotIndex] : null;
        }

        public float GetCooldownRemaining(int slotIndex)
        {
            EnsureCooldownArray();
            return IsValidSlotIndex(slotIndex) ? Mathf.Max(0f, _cooldownRemaining[slotIndex]) : 0f;
        }

        public bool IsSlotReady(int slotIndex)
        {
            return GetCooldownRemaining(slotIndex) <= 0f && GetArtifactInSlot(slotIndex) != null;
        }

        /// <summary>
        /// Activates an equipped Active Artifact when cooldown + §15.5 gate allow it.
        /// Cooldown starts immediately on success (§15.1).
        /// </summary>
        public bool TryRequestActivation(int slotIndex)
        {
            EnsureArrayInitialized();
            EnsureCooldownArray();
            if (!IsValidSlotIndex(slotIndex))
                return false;

            if (_activationInProgress)
                return false;

            ArtifactDefinitionSO definition = equippedArtifacts[slotIndex];
            if (definition == null)
                return false;

            if (_cooldownRemaining[slotIndex] > 0f)
                return false;

            ArtifactActivationContext context = ResolveActivationContext();
            if (!ArtifactDefinitionSO.IsActivationPermitted(context))
                return false;

            if (_combat != null && !_combat.CanActivateArtifact())
                return false;

            // Approved Light-Attack cancel transition: clear the attack timeline before effect (§15.5).
            if (context == ArtifactActivationContext.LightAttack &&
                ArtifactDefinitionSO.RequiresAuthorizedCancelTransition(context))
            {
                _combat?.CancelAttack();
            }

            if (!ExecuteActiveEffect(definition))
                return false;

            float cooldown = ResolveCooldownSeconds(definition);
            _cooldownRemaining[slotIndex] = cooldown;
            OnCooldownChanged?.Invoke(slotIndex, cooldown);

            BeginActivationPresentation(slotIndex, definition);
            OnActivationRequested?.Invoke(slotIndex, definition);
            return true;
        }

        public IReadOnlyList<ArtifactDefinitionSO> GetActiveArtifacts()
        {
            EnsureArrayInitialized();
            List<ArtifactDefinitionSO> active = new List<ArtifactDefinitionSO>(maxArtifactSlots);
            for (int i = 0; i < equippedArtifacts.Length; i++)
            {
                if (equippedArtifacts[i] != null)
                    active.Add(equippedArtifacts[i]);
            }

            return active;
        }

        public IEnumerable<StatModifier> GetArtifactModifiers()
        {
            EnsureArrayInitialized();
            for (int i = 0; i < equippedArtifacts.Length; i++)
            {
                ArtifactDefinitionSO artifact = equippedArtifacts[i];
                if (artifact == null)
                    continue;

                foreach (StatModifier mod in artifact.GetScopedModifiers())
                    yield return mod;
            }
        }

        public bool IsArtifactEquipped(ArtifactDefinitionSO artifact) => FindSlotOfArtifact(artifact) != -1;

        public int FindSlotOfArtifact(ArtifactDefinitionSO artifact)
        {
            EnsureArrayInitialized();
            if (artifact == null)
                return -1;

            for (int i = 0; i < equippedArtifacts.Length; i++)
            {
                if (equippedArtifacts[i] == artifact)
                    return i;
            }

            return -1;
        }

        public int FindFirstEmptySlot()
        {
            EnsureArrayInitialized();
            for (int i = 0; i < equippedArtifacts.Length; i++)
            {
                if (equippedArtifacts[i] == null)
                    return i;
            }

            return -1;
        }

        public void RestoreArtifactState(IReadOnlyList<ArtifactDefinitionSO> artifacts)
        {
            EnsureArrayInitialized();
            EnsureCooldownArray();
            Array.Clear(equippedArtifacts, 0, equippedArtifacts.Length);
            for (int i = 0; i < _cooldownRemaining.Length; i++)
                _cooldownRemaining[i] = 0f;

            if (artifacts != null)
            {
                int count = Mathf.Min(artifacts.Count, maxArtifactSlots);
                for (int i = 0; i < count; i++)
                {
                    ArtifactDefinitionSO artifact = artifacts[i];
                    if (artifact != null && !IsArtifactEquipped(artifact))
                    {
                        equippedArtifacts[i] = artifact;
                        OnArtifactEquipped?.Invoke(i, artifact);
                    }
                }
            }

            OnArtifactsChanged?.Invoke();
        }

        public void NotifyDodgeSuccess()
        {
        }

        public void NotifyDodgeSuccess(object context) => NotifyDodgeSuccess();

        public void NotifyParrySuccess()
        {
        }

        public void NotifyParrySuccess(object context) => NotifyParrySuccess();

        public float EvaluateContextualDamage(float baseDamage, GameObject target = null) => baseDamage;

        private bool ExecuteActiveEffect(ArtifactDefinitionSO definition)
        {
            if (definition == null)
                return false;

            switch (definition.ActiveKind)
            {
                case ActiveArtifactKind.GendangBeleq:
                    return ExecuteGendangBeleq(definition);
                case ActiveArtifactKind.PerisaiSasak:
                    return ExecutePerisaiSasak(definition);
                case ActiveArtifactKind.None:
                    // Legacy passive-only artifact — treat as successful no-op activation for cooldown UX.
                    return true;
                default:
                    return false;
            }
        }

        private bool ExecuteGendangBeleq(ArtifactDefinitionSO definition)
        {
            float radius = definition.AoeRadiusMeters > 0f
                ? definition.AoeRadiusMeters
                : ArtifactDefinitionSO.RemakeGendangBeleqRadiusMeters;
            float hpDamage = definition.AoeHpDamage > 0f
                ? definition.AoeHpDamage
                : ArtifactDefinitionSO.RemakeGendangBeleqHpDamage;
            float ordinaryStop = definition.ResolveOrdinaryEnemyStopSeconds();
            float eliteBossPoise = definition.ResolveEliteBossPoiseDamage();

            AttackInstanceId attackId = AttackInstanceId.Next();
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            int count = Physics.OverlapSphereNonAlloc(
                origin,
                radius,
                AoEScratch,
                enemyMask,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                Collider col = AoEScratch[i];
                if (col == null || col.transform.IsChildOf(transform))
                    continue;

                EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(col);
                if (token.IsValid && !AttackHitRegistry.Shared.TryRegisterHit(attackId, token))
                    continue;

                EnemyBrain brain = col.GetComponentInParent<EnemyBrain>();
                bool eliteOrBoss = brain != null && brain.IsEliteOrBoss;

                DamageInfo info = DamageInfo.Create(hpDamage, gameObject, canBeParried: false);
                info.AttackId = (int)attackId.Value;
                info.PoiseDamage = eliteOrBoss ? eliteBossPoise : 0f;
                info.Stagger = info.PoiseDamage;
                info.HasThreatClass = true;
                info.ThreatClass = AttackThreatClass.UnparryableAttack;

                if (DamageResolver.Instance != null)
                    DamageResolver.Instance.Resolve(col, info);
                else if (CombatSystem.Instance != null)
                    CombatSystem.Instance.ApplyDamage(col, info);

                // §15.2 — ordinary stop only; never auto-grant free Boss Stun.
                if (!eliteOrBoss && ordinaryStop > 0f && brain != null && !definition.WouldGrantFreeBossStun())
                    brain.ApplyExternalStun(ordinaryStop);
            }

            AttackHitRegistry.Shared.ClearAttack(attackId);

            if (HitstopScheduler.Instance != null)
                HitstopScheduler.Instance.PlayFinisher(gameObject);

            return true;
        }

        private bool ExecutePerisaiSasak(ArtifactDefinitionSO definition)
        {
            if (_shieldRuntime == null)
                _shieldRuntime = GetComponent<PlayerShieldRuntime>();
            if (_shieldRuntime == null)
                _shieldRuntime = gameObject.AddComponent<PlayerShieldRuntime>();

            _shieldRuntime.ActivateFromArtifact(definition);

            if (_playerHealth == null)
                _playerHealth = GetComponent<PlayerHealthComponent>();
            _playerHealth?.ActivateShield(definition);

            return true;
        }

        private ArtifactActivationContext ResolveActivationContext()
        {
            if (_combat == null)
                _combat = GetComponent<PlayerCombatController>();
            if (_combat == null)
                return ArtifactActivationContext.Locomotion;

            if (_combat.State == PlayerActionState.Dead)
                return ArtifactActivationContext.Death;

            if (_combat.IsMandatoryHitReactionActive)
                return ArtifactActivationContext.MandatoryHitReaction;

            if (_combat.IsCinematicBossParryActive)
                return ArtifactActivationContext.CinematicBossParry;

            PlayerInputBuffer buffer = GetComponent<PlayerInputBuffer>();
            if (buffer != null && buffer.IsKnockdownLocked)
                return ArtifactActivationContext.Knockdown;

            switch (_combat.State)
            {
                case PlayerActionState.Idle:
                    return ArtifactActivationContext.Locomotion;
                case PlayerActionState.Attacking:
                    if (_combat.CurrentCombo != null &&
                        _combat.CurrentCombo.AttackCategory == AttackCategory.Heavy)
                        return ArtifactActivationContext.HeavyFinisher;
                    return ArtifactActivationContext.LightAttack;
                case PlayerActionState.Dodging:
                    return ArtifactActivationContext.Dash;
                case PlayerActionState.Parrying:
                    return ArtifactActivationContext.Parry;
                default:
                    return ArtifactActivationContext.Locomotion;
            }
        }

        private static float ResolveCooldownSeconds(ArtifactDefinitionSO definition)
        {
            if (definition == null)
                return 0f;

            if (definition.ActiveKind != ActiveArtifactKind.None)
                return ArtifactDefinitionSO.GetCanonicalCooldownSeconds(definition.ActiveKind);

            return Mathf.Max(0f, definition.Cooldown);
        }

        private void BeginActivationPresentation(int slotIndex, ArtifactDefinitionSO definition)
        {
            _activationInProgress = true;
            _activatingSlot = slotIndex;
            _activationRemaining = Mathf.Max(0.05f, activationPresentationSeconds);
            // Explicit activation state flag for §15.5 — gameplay timing owned here, not Animator.
            _ = definition;
        }

        private void TickActivationPresentation(float dt)
        {
            if (!_activationInProgress)
                return;

            _activationRemaining -= dt;
            if (_activationRemaining > 0f)
                return;

            int slot = _activatingSlot;
            ArtifactDefinitionSO definition = GetArtifactInSlot(slot);
            _activationInProgress = false;
            _activatingSlot = -1;
            _activationRemaining = 0f;
            if (definition != null)
                OnActivationCompleted?.Invoke(slot, definition);
        }

        private void TickCooldowns(float dt)
        {
            EnsureCooldownArray();
            if (dt <= 0f)
                return;

            for (int i = 0; i < _cooldownRemaining.Length; i++)
            {
                if (_cooldownRemaining[i] <= 0f)
                    continue;

                _cooldownRemaining[i] = Mathf.Max(0f, _cooldownRemaining[i] - dt);
                OnCooldownChanged?.Invoke(i, _cooldownRemaining[i]);
            }
        }

        private bool IsValidSlotIndex(int index) => index >= 0 && index < maxArtifactSlots;

        private bool CanModifyArtifacts()
        {
            if (_actionGate == null)
                return true;
            return _actionGate.CanChangeEquipment() && _actionGate.CanSwitchWeapon();
        }

        private bool VerifyOwnership(ItemDefinitionSO item)
        {
            if (_ownershipQuery != null)
                return _ownershipQuery.HasItem(item);

            return allowEquipWithoutInventoryInEditor;
        }
    }
}
