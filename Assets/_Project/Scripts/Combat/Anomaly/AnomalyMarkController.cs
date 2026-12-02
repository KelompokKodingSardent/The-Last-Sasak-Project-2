using System;
using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Per-target Anomaly Mark state (Re-make §16.1 / T-62).
    /// Max one active Mark; same element refreshes; Disorder Lockout blocks new Marks.
    /// Cleared on pool spawn/return (§42.3). Does not own DoT/chain tick execution —
    /// that belongs to <see cref="AnomalyTickScheduler"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnomalyMarkController : MonoBehaviour, IPoolable
    {
        [SerializeField] AnomalyElement activeElement = AnomalyElement.None;
        [SerializeField] AnomalyDefinitionSO activeDefinition;
        [SerializeField] float markExpiresAt = -1f;
        [SerializeField] float disorderLockoutEndsAt = -1f;

        EntityRuntimeToken _boundToken;

        public AnomalyElement ActiveElement => HasActiveMark ? activeElement : AnomalyElement.None;
        public AnomalyDefinitionSO ActiveDefinition => HasActiveMark ? activeDefinition : null;
        public bool HasActiveMark =>
            activeElement != AnomalyElement.None && Time.time < markExpiresAt;
        public bool IsInDisorderLockout => Time.time < disorderLockoutEndsAt;
        public float MarkTimeRemaining =>
            HasActiveMark ? Mathf.Max(0f, markExpiresAt - Time.time) : 0f;
        public float DisorderLockoutRemaining =>
            IsInDisorderLockout ? Mathf.Max(0f, disorderLockoutEndsAt - Time.time) : 0f;
        public EntityRuntimeToken BoundToken => _boundToken;

        public event Action<AnomalyMarkController, AnomalyElement> OnMarkApplied;
        public event Action<AnomalyMarkController, AnomalyElement> OnMarkCleared;
        public event Action<AnomalyMarkController> OnDisorderLockoutStarted;

        void Awake()
        {
            RefreshBoundToken();
        }

        void Update()
        {
            if (activeElement == AnomalyElement.None)
                return;

            if (Time.time < markExpiresAt)
                return;

            AnomalyElement expired = activeElement;
            ClearMarkInternal(raiseEvent: true, expired);
        }

        public void OnRentFromPool(PoolLeaseId leaseId)
        {
            ClearAllState();
            RefreshBoundToken();
        }

        public void OnReturnToPool()
        {
            ClearAllState();
        }

        /// <summary>§42.3 — clear Marks without requiring the component to already exist.</summary>
        public static void ClearOnPooledActor(GameObject actor)
        {
            if (actor == null)
                return;

            AnomalyMarkController mark = actor.GetComponent<AnomalyMarkController>();
            if (mark == null)
                mark = actor.GetComponentInChildren<AnomalyMarkController>(true);
            mark?.ClearAllState();
        }

        public static AnomalyMarkController FindOn(GameObject actor)
        {
            if (actor == null)
                return null;

            AnomalyMarkController mark = actor.GetComponent<AnomalyMarkController>();
            if (mark != null)
                return mark;

            return actor.GetComponentInParent<AnomalyMarkController>();
        }

        public static AnomalyMarkController GetOrAdd(GameObject actor)
        {
            if (actor == null)
                return null;

            AnomalyMarkController mark = FindOn(actor);
            if (mark != null)
            {
                mark.RefreshBoundToken();
                return mark;
            }

            Transform root = actor.transform.root != null ? actor.transform.root : actor.transform;
            mark = root.gameObject.AddComponent<AnomalyMarkController>();
            mark.RefreshBoundToken();
            return mark;
        }

        public void RefreshBoundToken()
        {
            _boundToken = AttackHitRegistry.ResolveTargetToken(gameObject);
        }

        public bool TryGetActiveMark(out AnomalyElement element, out AnomalyDefinitionSO definition)
        {
            if (!HasActiveMark)
            {
                element = AnomalyElement.None;
                definition = null;
                return false;
            }

            element = activeElement;
            definition = activeDefinition;
            return true;
        }

        public bool HasElement(AnomalyElement element)
        {
            return HasActiveMark && activeElement == element;
        }

        /// <summary>§11.3 / §16.2 — Tirta Suci Mark active on this target.</summary>
        public bool HasTirtaSuciMark => HasElement(AnomalyElement.TirtaSuci);

        /// <summary>§16.2 — Belerang Mark active (poise bonus, no separate Armor Break).</summary>
        public bool HasBelerangMark => HasElement(AnomalyElement.Belerang);

        /// <summary>
        /// Poise MarkModifier for §12.1. Belerang → 1 + bonus (baseline 1.35); else 1.
        /// </summary>
        public float GetBelerangPoiseModifier()
        {
            if (!HasBelerangMark)
                return 1f;

            if (activeDefinition != null)
                return 1f + Mathf.Max(0f, activeDefinition.BelerangPoiseDamageBonus);

            return 1f + CombatTaxonomy.BelerangPoiseDamageBonus;
        }

        /// <summary>
        /// Applies or refreshes a Mark when not in Disorder Lockout.
        /// Returns false when blocked by lockout or invalid element.
        /// </summary>
        public bool TryApplyOrRefresh(AnomalyElement element, AnomalyDefinitionSO definition, float durationSeconds)
        {
            if (element == AnomalyElement.None)
                return false;

            if (IsInDisorderLockout)
                return false;

            float duration = durationSeconds > 0f
                ? durationSeconds
                : (definition != null
                    ? definition.MarkDurationSeconds
                    : CombatTaxonomy.AnomalyMarkDurationSeconds);

            activeElement = element;
            activeDefinition = definition;
            markExpiresAt = Time.time + Mathf.Max(0f, duration);
            RefreshBoundToken();
            OnMarkApplied?.Invoke(this, element);
            return true;
        }

        /// <summary>Consumes the active Mark (Disorder step 4). Returns the consumed element.</summary>
        public AnomalyElement ConsumeMark()
        {
            if (!HasActiveMark && activeElement == AnomalyElement.None)
                return AnomalyElement.None;

            AnomalyElement consumed = activeElement;
            ClearMarkInternal(raiseEvent: true, consumed);
            return consumed;
        }

        public void ClearMark()
        {
            if (activeElement == AnomalyElement.None && !HasActiveMark)
                return;

            AnomalyElement cleared = activeElement;
            ClearMarkInternal(raiseEvent: true, cleared);
        }

        /// <summary>§16.1 / §16.3 step 7 — start Disorder Lockout (baseline 3.0s).</summary>
        public void StartDisorderLockout(float lockoutSeconds)
        {
            float duration = lockoutSeconds > 0f
                ? lockoutSeconds
                : CombatTaxonomy.DisorderLockoutSeconds;
            disorderLockoutEndsAt = Time.time + duration;
            OnDisorderLockoutStarted?.Invoke(this);
        }

        /// <summary>Full lifetime wipe for pool reset (§42.3 steps 4 / 9–10).</summary>
        public void ClearAllState()
        {
            AnomalyElement previous = activeElement;
            activeElement = AnomalyElement.None;
            activeDefinition = null;
            markExpiresAt = -1f;
            disorderLockoutEndsAt = -1f;

            if (previous != AnomalyElement.None)
                OnMarkCleared?.Invoke(this, previous);
        }

        void ClearMarkInternal(bool raiseEvent, AnomalyElement cleared)
        {
            activeElement = AnomalyElement.None;
            activeDefinition = null;
            markExpiresAt = -1f;

            if (raiseEvent && cleared != AnomalyElement.None)
                OnMarkCleared?.Invoke(this, cleared);
        }
    }
}
