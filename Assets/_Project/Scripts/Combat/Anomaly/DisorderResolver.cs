using System;
using TheLastSasak.Data;
using TheLastSasak.Enemy.Combat;
using TheLastSasak.Player.Health;
using TheLastSasak.World.Spatial;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Disorder + Mark application authority after direct HP damage (Re-make §16.1–16.3 / T-62).
    /// Locked order: inspect → refresh-or-consume → Disorder AoE → lockout → leave independent DoTs.
    /// Explosions never auto-spread Marks. Damage routes through <see cref="DamageResolver"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DisorderResolver : MonoBehaviour
    {
        public static DisorderResolver Instance { get; private set; }

        [Header("Data (T-17)")]
        [SerializeField] DisorderDefinitionSO disorderDefinition;
        [SerializeField] AnomalyDefinitionSO baraDefinition;
        [SerializeField] AnomalyDefinitionSO petirDefinition;
        [SerializeField] AnomalyDefinitionSO belerangDefinition;
        [SerializeField] AnomalyDefinitionSO tirtaSuciDefinition;

        [Header("Query")]
        [SerializeField] LayerMask enemyMask = ~0;

        readonly SpatialGrid2D _aoeGrid = new SpatialGrid2D(1.5f);
        readonly System.Collections.Generic.Dictionary<int, GameObject> _aoeIdToTarget =
            new System.Collections.Generic.Dictionary<int, GameObject>(32);
        readonly System.Collections.Generic.List<SpatialQueryHit> _aoeHits =
            new System.Collections.Generic.List<SpatialQueryHit>(32);
        readonly Collider[] _overlapScratch = new Collider[48];

        float _nextTirtaHealAllowedAt = -1f;

        public DisorderDefinitionSO DisorderDefinition => disorderDefinition;
        public event Action<GameObject, AnomalyElement, AnomalyElement> OnDisorderTriggered;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void BindDefinitions(
            DisorderDefinitionSO disorder,
            AnomalyDefinitionSO bara,
            AnomalyDefinitionSO petir,
            AnomalyDefinitionSO belerang,
            AnomalyDefinitionSO tirtaSuci)
        {
            disorderDefinition = disorder;
            baraDefinition = bara;
            petirDefinition = petir;
            belerangDefinition = belerang;
            tirtaSuciDefinition = tirtaSuci;
        }

        public AnomalyDefinitionSO GetDefinition(AnomalyElement element)
        {
            switch (element)
            {
                case AnomalyElement.Bara:
                    return baraDefinition;
                case AnomalyElement.Petir:
                    return petirDefinition;
                case AnomalyElement.Belerang:
                    return belerangDefinition;
                case AnomalyElement.TirtaSuci:
                    return tirtaSuciDefinition;
                default:
                    return null;
            }
        }

        /// <summary>
        /// §16.3 entry after step 1 (direct HP already resolved by <see cref="DamageResolver"/>).
        /// </summary>
        public void ProcessMarkApplication(GameObject target, in DamageInfo info, float petirBaseDamage)
        {
            if (target == null)
                return;

            AnomalyElement incoming = info.AnomalyElementToApply;
            if (incoming == AnomalyElement.None || info.SkipAnomalyMarkProcessing)
                return;

            AnomalyMarkController mark = AnomalyMarkController.GetOrAdd(target);
            if (mark == null)
                return;

            // Step 2 — inspect existing Mark / lockout.
            if (mark.IsInDisorderLockout)
                return;

            AnomalyElement existing = mark.ActiveElement;
            AnomalyDefinitionSO incomingDef = GetDefinition(incoming);
            float markDuration = ResolveMarkDuration(incomingDef);

            // No existing Mark → apply fresh.
            if (existing == AnomalyElement.None)
            {
                if (!mark.TryApplyOrRefresh(incoming, incomingDef, markDuration))
                    return;
                ApplyElementOnMarkGain(target, incoming, incomingDef, info.Instigator, petirBaseDamage);
                return;
            }

            // Step 3 — same element refreshes.
            if (AnomalyDefinitionSO.WouldRefreshMark(existing, incoming))
            {
                mark.TryApplyOrRefresh(incoming, incomingDef != null ? incomingDef : mark.ActiveDefinition, markDuration);
                ApplyElementOnMarkGain(target, incoming, incomingDef, info.Instigator, petirBaseDamage);
                return;
            }

            // Steps 4–7 — different element → Disorder.
            if (!AnomalyDefinitionSO.WouldTriggerDisorder(existing, incoming))
                return;

            AnomalyElement consumedExisting = mark.ConsumeMark();
            // Incoming Mark is also consumed (never applied as the new active Mark).
            TriggerDisorder(target, consumedExisting, incoming, info.Instigator);
        }

        void TriggerDisorder(
            GameObject epicenter,
            AnomalyElement existingMark,
            AnomalyElement incomingElement,
            GameObject instigator)
        {
            OnDisorderTriggered?.Invoke(epicenter, existingMark, incomingElement);

            // Step 5–6 — area damage from explicit data definitions.
            float radius = disorderDefinition != null
                ? disorderDefinition.ExplosionRadiusMeters
                : CombatTaxonomy.DisorderExplosionRadiusMeters;
            float areaDamage = disorderDefinition != null
                ? disorderDefinition.ResolveAreaDamage(existingMark, incomingElement)
                : DisorderDefinitionSO.RemakeBaselineFlatAreaDamage;

            ApplyDisorderAreaDamage(epicenter, instigator, areaDamage, radius);

            // Step 7 — lockout on the epicenter target.
            AnomalyMarkController mark = AnomalyMarkController.FindOn(epicenter);
            float lockout = disorderDefinition != null
                ? disorderDefinition.LockoutSeconds
                : CombatTaxonomy.DisorderLockoutSeconds;
            mark?.StartDisorderLockout(lockout);

            // Tirta Suci Disorder heal (§16.2) — once / 2.0s.
            if (existingMark == AnomalyElement.TirtaSuci || incomingElement == AnomalyElement.TirtaSuci)
                TryApplyTirtaDisorderHeal(instigator);

            // Step 8 — independently scheduled DoTs continue (AnomalyTickScheduler does not cancel).
        }

        void ApplyDisorderAreaDamage(
            GameObject epicenter,
            GameObject instigator,
            float areaDamage,
            float radius)
        {
            if (epicenter == null || areaDamage <= 0f || radius <= 0f)
                return;

            AttackInstanceId attackId = AttackInstanceId.Next();
            RebuildAoeGrid();

            int excludeId = ResolveSpatialId(epicenter);
            Vector3 origin = epicenter.transform.position;
            _aoeHits.Clear();
            _aoeGrid.QueryRadiusSorted(origin, radius, _aoeHits);

            // Always include the epicenter itself.
            ApplyDisorderHit(epicenter, instigator, areaDamage, attackId);

            for (int i = 0; i < _aoeHits.Count; i++)
            {
                SpatialQueryHit hit = _aoeHits[i];
                if (hit.Id == excludeId)
                    continue;
                if (!_aoeIdToTarget.TryGetValue(hit.Id, out GameObject target) || target == null)
                    continue;
                ApplyDisorderHit(target, instigator, areaDamage, attackId);
            }

            // Physics fallback when spatial registry empty.
            if (_aoeIdToTarget.Count == 0)
            {
                int count = Physics.OverlapSphereNonAlloc(
                    origin, radius, _overlapScratch, enemyMask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; i++)
                {
                    Collider col = _overlapScratch[i];
                    if (col == null)
                        continue;
                    GameObject root = col.transform.root != null
                        ? col.transform.root.gameObject
                        : col.gameObject;
                    ApplyDisorderHit(root, instigator, areaDamage, attackId);
                }
            }

            AttackHitRegistry.Shared.ClearAttack(attackId);
        }

        void ApplyDisorderHit(
            GameObject target,
            GameObject instigator,
            float areaDamage,
            AttackInstanceId attackId)
        {
            if (target == null)
                return;

            EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(target);
            if (token.IsValid && !AttackHitRegistry.Shared.TryRegisterHit(attackId, token))
                return;

            // §16.3 — Disorder explosions never auto-spread new Marks.
            DamageInfo info = DamageInfo.Create(areaDamage, instigator, canBeParried: false);
            info.HasThreatClass = true;
            info.ThreatClass = AttackThreatClass.UnparryableAttack;
            info.SkipAnomalyMarkProcessing = true;
            info.AnomalyElementToApply = AnomalyElement.None;

            if (DamageResolver.Instance != null)
                DamageResolver.Instance.Resolve(target, info);
            else if (CombatSystem.Instance != null)
                CombatSystem.Instance.ApplyDamage(target, info);
        }

        void ApplyElementOnMarkGain(
            GameObject target,
            AnomalyElement element,
            AnomalyDefinitionSO definition,
            GameObject instigator,
            float petirBaseDamage)
        {
            AnomalyTickScheduler scheduler = AnomalyTickScheduler.Instance;

            switch (element)
            {
                case AnomalyElement.Bara:
                    scheduler?.TryScheduleBaraDot(target, definition ?? baraDefinition, instigator);
                    break;

                case AnomalyElement.Petir:
                    float chainDamage = petirBaseDamage > 0f
                        ? petirBaseDamage
                        : DisorderDefinitionSO.RemakeBaselineFlatAreaDamage * 0.5f;
                    scheduler?.ExecutePetirChain(
                        target,
                        definition ?? petirDefinition,
                        instigator,
                        chainDamage);
                    break;

                case AnomalyElement.Belerang:
                case AnomalyElement.TirtaSuci:
                    // Passive modifiers read by DamageResolver while Mark is active.
                    break;
            }
        }

        void TryApplyTirtaDisorderHeal(GameObject instigator)
        {
            float healAmount = tirtaSuciDefinition != null
                ? tirtaSuciDefinition.TirtaSuciDisorderHealAmount
                : CombatTaxonomy.TirtaSuciDisorderHealAmount;
            float cooldown = tirtaSuciDefinition != null
                ? tirtaSuciDefinition.TirtaSuciDisorderHealCooldownSeconds
                : CombatTaxonomy.TirtaSuciDisorderHealCooldownSeconds;

            if (healAmount <= 0f)
                return;

            if (Time.time < _nextTirtaHealAllowedAt)
                return;

            PlayerHealthComponent playerHealth = null;
            if (instigator != null)
                playerHealth = instigator.GetComponentInParent<PlayerHealthComponent>();

            if (playerHealth == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    playerHealth = player.GetComponentInParent<PlayerHealthComponent>();
            }

            if (playerHealth == null || playerHealth.IsDead)
                return;

            playerHealth.Heal(healAmount);
            _nextTirtaHealAllowedAt = Time.time + Mathf.Max(0f, cooldown);
        }

        float ResolveMarkDuration(AnomalyDefinitionSO definition)
        {
            if (definition != null && definition.MarkDurationSeconds > 0f)
                return definition.MarkDurationSeconds;
            if (disorderDefinition != null && disorderDefinition.MarkDurationSeconds > 0f)
                return disorderDefinition.MarkDurationSeconds;
            return CombatTaxonomy.AnomalyMarkDurationSeconds;
        }

        void RebuildAoeGrid()
        {
            _aoeGrid.Clear();
            _aoeIdToTarget.Clear();

            if (CombatDirector.Instance != null)
            {
                var enemies = CombatDirector.Instance.ActiveEnemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyBrain brain = enemies[i];
                    if (brain == null || !brain.isActiveAndEnabled)
                        continue;
                    RegisterAoeCandidate(brain.gameObject);
                }
            }

            if (_aoeIdToTarget.Count > 0)
                return;

            EnemyHealthPoise[] targets =
                FindObjectsByType<EnemyHealthPoise>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null)
                    continue;
                RegisterAoeCandidate(targets[i].gameObject);
            }
        }

        void RegisterAoeCandidate(GameObject target)
        {
            if (target == null || !target.activeInHierarchy)
                return;

            int id = ResolveSpatialId(target);
            if (_aoeIdToTarget.ContainsKey(id))
                return;

            _aoeIdToTarget[id] = target;
            _aoeGrid.Insert(id, target.transform.position);
        }

        static int ResolveSpatialId(GameObject target)
        {
            EntityRuntimeToken token = AttackHitRegistry.ResolveTargetToken(target);
            if (token.IsValid)
                return unchecked((int)token.ActorId);
            return target.GetInstanceID();
        }
    }
}
