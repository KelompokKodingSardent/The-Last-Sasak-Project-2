using System.Collections;
using System.Collections.Generic;
using TheLastSasak.Core;
using TheLastSasak.Data;
using UnityEngine;
namespace TheLastSasak.Presentation
{
    /// <summary>§33.2 hit-flash language kinds — color never sole threat cue (§2.5).</summary>
    public enum HitFlashKind : byte
    {
        HpDamage = 0,
        PoiseDamage = 1,
        CriticalHit = 2,
        GuardBreak = 3
    }

    /// <summary>Pooled / one-shot impact VFX categories owned by <see cref="VFXController"/>.</summary>
    public enum ImpactVfxKind : byte
    {
        Spark = 0,
        Shockwave = 1,
        GuardBreak = 2,
        CriticalBurst = 3,
        ParrySpark = 4,
        Muzzle = 5
    }

    /// <summary>
    /// Combat VFX presentation authority (Re-make §33.1–33.2 / §41.6 / T-100).
    /// Owns hit-flash color language + pooled impact lifetimes. Never writes
    /// <see cref="Time.timeScale"/>; hitstop → <see cref="TheLastSasak.Combat.HitstopScheduler"/>,
    /// trauma → <see cref="CameraFeedbackController"/> / <see cref="CameraEventManager"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-8)]
    public sealed class VFXController : MonoBehaviour
    {
        public const float DefaultImpactLifetimeSeconds = 2.2f;
        public const float DefaultMuzzleLifetimeSeconds = 1.2f;
        public const float GuardBreakImpactLifetimeSeconds = 2.6f;

        public static VFXController Instance { get; private set; }

        [Header("Presentation Configs (T-24)")]
        [SerializeField] TelegraphStyleConfigSO telegraphStyleConfig;
        [SerializeField] HitstopConfigSO hitstopConfig;
        [SerializeField] CameraTraumaConfigSO cameraTraumaConfig;

        [Header("Impact Prefabs")]
        [SerializeField] GameObject sparkPrefab;
        [SerializeField] GameObject shockwavePrefab;
        [SerializeField] GameObject guardBreakPrefab;
        [SerializeField] GameObject criticalBurstPrefab;
        [SerializeField] GameObject parrySparkPrefab;
        [SerializeField] GameObject muzzlePrefab;

        [Header("Lifetimes (unscaled)")]
        [SerializeField] float impactLifetimeSeconds = DefaultImpactLifetimeSeconds;
        [SerializeField] float muzzleLifetimeSeconds = DefaultMuzzleLifetimeSeconds;
        [SerializeField] float guardBreakLifetimeSeconds = GuardBreakImpactLifetimeSeconds;

        [Header("Optional Wiring")]
        [SerializeField] CameraFeedbackController cameraFeedback;
        [SerializeField] bool autoFindConfigsInResources;

        readonly Dictionary<GameObject, Coroutine> _despawnRoutines = new Dictionary<GameObject, Coroutine>(32);
        readonly List<GameObject> _activePooledFx = new List<GameObject>(32);

        public TelegraphStyleConfigSO TelegraphStyleConfig => telegraphStyleConfig;
        public HitstopConfigSO HitstopConfig => hitstopConfig;
        public CameraTraumaConfigSO CameraTraumaConfig => cameraTraumaConfig;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            ResolveOptionalWiring();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            CancelAllDespawnRoutines();
        }

        void OnDisable()
        {
            CancelAllDespawnRoutines();
            ReleaseAllActivePooledFx();
        }

        public void SetTelegraphStyleConfig(TelegraphStyleConfigSO config) => telegraphStyleConfig = config;
        public void SetHitstopConfig(HitstopConfigSO config) => hitstopConfig = config;
        public void SetCameraTraumaConfig(CameraTraumaConfigSO config) => cameraTraumaConfig = config;

        public void ImportLegacyImpactPrefabs(GameObject spark, GameObject shockwave)
        {
            if (spark != null)
                sparkPrefab = spark;
            if (shockwave != null)
                shockwavePrefab = shockwave;
        }

        /// <summary>Default combat impact burst (spark + shockwave) at a world point.</summary>
        public void PlayImpactAt(Vector3 worldPosition)
        {
            PlayImpact(ImpactVfxKind.Spark, worldPosition, Quaternion.identity);
            PlayImpact(ImpactVfxKind.Shockwave, worldPosition, Quaternion.identity);
        }

        public void PlayImpact(ImpactVfxKind kind, Vector3 worldPosition, Quaternion rotation)
        {
            GameObject prefab = ResolvePrefab(kind);
            if (prefab == null)
                return;

            float life = ResolveLifetime(kind);
            SpawnTimed(prefab, worldPosition, rotation, life);
        }

        public void PlayParryImpactAt(Vector3 worldPosition)
        {
            GameObject prefab = parrySparkPrefab != null ? parrySparkPrefab : sparkPrefab;
            if (prefab == null)
            {
                PlayImpactAt(worldPosition);
                return;
            }

            SpawnTimed(prefab, worldPosition, Quaternion.identity, impactLifetimeSeconds);
            if (shockwavePrefab != null)
                SpawnTimed(shockwavePrefab, worldPosition, Quaternion.identity, impactLifetimeSeconds);
        }

        public void PlayGuardBreakAt(Vector3 worldPosition)
        {
            GameObject prefab = guardBreakPrefab != null ? guardBreakPrefab : shockwavePrefab;
            if (prefab == null)
            {
                PlayImpactAt(worldPosition);
                return;
            }

            SpawnTimed(prefab, worldPosition, Quaternion.identity, guardBreakLifetimeSeconds);

            if (UsesDedicatedGuardBreakEffect() && sparkPrefab != null)
                SpawnTimed(sparkPrefab, worldPosition, Quaternion.identity, impactLifetimeSeconds);

            // Trauma through camera authority only — never local shake math.
            if (cameraFeedback != null)
                cameraFeedback.AddGuardBreakTrauma();
            else
                CameraEventManager.TriggerGuardBreakTrauma();
        }

        public void PlayMuzzle(Vector3 worldPosition, Vector3 direction)
        {
            PlayMuzzle(worldPosition, direction, null);
        }

        public void PlayMuzzle(Vector3 worldPosition, Vector3 direction, GameObject muzzleOverride)
        {
            GameObject prefab = muzzleOverride != null ? muzzleOverride : muzzlePrefab;
            if (prefab == null)
                return;

            Quaternion rotation = direction.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(direction.normalized, Vector3.up)
                : Quaternion.identity;
            SpawnTimed(prefab, worldPosition, rotation, muzzleLifetimeSeconds);
        }

        /// <summary>
        /// Routes §33.2 flash language onto the damaged actor. Prefer calling from combat feedback
        /// so Critical / Poise / Guard Break are authoritative.
        /// </summary>
        public void PlayHitFlash(GameObject target, HitFlashKind kind)
        {
            if (target == null)
                return;

            EnemyVisualFeedback feedback = target.GetComponentInParent<EnemyVisualFeedback>();
            if (feedback == null)
                feedback = target.GetComponentInChildren<EnemyVisualFeedback>(true);

            if (feedback != null)
            {
                feedback.PlayHitFlash(kind);
                return;
            }

            // No visual feedback component — still emit Guard Break world VFX when requested.
            if (kind == HitFlashKind.GuardBreak)
                PlayGuardBreakAt(target.transform.position + Vector3.up * 1.0f);
        }

        /// <summary>
        /// Single entry for damage presentation: impact VFX + §33.2 flash selection.
        /// Hitstop / trauma remain on their exclusive owners (already fired by CombatFeedbackRouter).
        /// </summary>
        public void NotifyCombatHit(in DamageInfo info, in DamageResult result, GameObject targetObject)
        {
            if (targetObject == null)
                return;

            Vector3 point = targetObject.transform.position + Vector3.up * 1.0f;

            HitFlashKind flash = ResolveHitFlashKind(in info, in result, targetObject);
            PlayHitFlash(targetObject, flash);

            if (flash == HitFlashKind.GuardBreak)
            {
                PlayGuardBreakAt(point);
                return;
            }

            if (flash == HitFlashKind.CriticalHit && criticalBurstPrefab != null)
            {
                PlayImpact(ImpactVfxKind.CriticalBurst, point, Quaternion.identity);
                return;
            }

            PlayImpactAt(point);
        }

        public void NotifyParry(GameObject defender)
        {
            Vector3 point = defender != null
                ? defender.transform.position + Vector3.up * 1.1f
                : Vector3.up;
            PlayParryImpactAt(point);
        }

        public Color GetHitFlashColor(HitFlashKind kind)
        {
            if (telegraphStyleConfig != null)
            {
                switch (kind)
                {
                    case HitFlashKind.PoiseDamage:
                        return telegraphStyleConfig.GetHitFlashColorForPoiseDamage();
                    case HitFlashKind.CriticalHit:
                        return telegraphStyleConfig.GetHitFlashColorForCritical();
                    case HitFlashKind.GuardBreak:
                        // Stronger break uses critical-adjacent gold-white with poise accent.
                        return Color.Lerp(
                            telegraphStyleConfig.GetHitFlashColorForCritical(),
                            telegraphStyleConfig.GetHitFlashColorForPoiseDamage(),
                            0.35f);
                    case HitFlashKind.HpDamage:
                    default:
                        return telegraphStyleConfig.GetHitFlashColorForHpDamage();
                }
            }

            switch (kind)
            {
                case HitFlashKind.PoiseDamage:
                    return TelegraphStyleConfigSO.RemakePoiseDamageFlashColor;
                case HitFlashKind.CriticalHit:
                    return TelegraphStyleConfigSO.RemakeCriticalHitFlashColor;
                case HitFlashKind.GuardBreak:
                    return Color.Lerp(
                        TelegraphStyleConfigSO.RemakeCriticalHitFlashColor,
                        TelegraphStyleConfigSO.RemakePoiseDamageFlashColor,
                        0.35f);
                default:
                    return TelegraphStyleConfigSO.RemakeHpDamageFlashColor;
            }
        }

        public float GetHitFlashDurationSeconds(HitFlashKind kind)
        {
            float hp = telegraphStyleConfig != null
                ? telegraphStyleConfig.HpHitFlashDurationSeconds
                : TelegraphStyleConfigSO.RemakeHpHitFlashDurationSeconds;

            switch (kind)
            {
                case HitFlashKind.GuardBreak:
                    return hp * 2.0f;
                case HitFlashKind.CriticalHit:
                    return hp * 1.35f;
                case HitFlashKind.PoiseDamage:
                    return hp * 1.15f;
                default:
                    return hp;
            }
        }

        public Color GetTelegraphColor(TelegraphClass telegraphClass)
        {
            if (telegraphStyleConfig != null)
                return telegraphStyleConfig.GetPrimaryColor(telegraphClass);

            switch (telegraphClass)
            {
                case TelegraphClass.CinematicBossOpportunity:
                    return TelegraphStyleConfigSO.RemakeCinematicBossColor;
                case TelegraphClass.Unparryable:
                    return TelegraphStyleConfigSO.RemakeUnparryableColor;
                default:
                    return TelegraphStyleConfigSO.RemakeParryableColor;
            }
        }

        /// <summary>Resolved light hitstop from CFG-VS_Hitstop (presentation reference only).</summary>
        public float ResolveLightHitstopSeconds()
        {
            return hitstopConfig != null
                ? hitstopConfig.LightHitstopSeconds
                : HitstopConfigSO.RemakeLightHitstopSeconds;
        }

        /// <summary>Resolved finisher hitstop from CFG-VS_Hitstop (presentation reference only).</summary>
        public float ResolveFinisherHitstopSeconds()
        {
            return hitstopConfig != null
                ? hitstopConfig.FinisherHitstopSeconds
                : HitstopConfigSO.RemakeFinisherHitstopSeconds;
        }

        public static HitFlashKind ResolveHitFlashKind(
            in DamageInfo info,
            in DamageResult result,
            GameObject targetObject)
        {
            TheLastSasak.Enemy.Combat.EnemyHealthPoise poise =
                targetObject != null
                    ? targetObject.GetComponentInParent<TheLastSasak.Enemy.Combat.EnemyHealthPoise>()
                    : null;

            bool guardBreak = poise != null && poise.IsStunned && result.AppliedPoiseDamage > 0f;
            if (guardBreak)
                return HitFlashKind.GuardBreak;

            if (info.IsCritical)
                return HitFlashKind.CriticalHit;

            if (result.AppliedAmount <= 0.0001f && result.AppliedPoiseDamage > 0f)
                return HitFlashKind.PoiseDamage;

            if (result.AppliedPoiseDamage > 0f && result.AppliedAmount <= 0.0001f && result.AbsorbedByShield <= 0f)
                return HitFlashKind.PoiseDamage;

            return HitFlashKind.HpDamage;
        }

        bool UsesDedicatedGuardBreakEffect()
        {
            return telegraphStyleConfig == null || telegraphStyleConfig.GuardBreakUsesDedicatedStrongerEffect;
        }

        GameObject ResolvePrefab(ImpactVfxKind kind)
        {
            switch (kind)
            {
                case ImpactVfxKind.Shockwave:
                    return shockwavePrefab;
                case ImpactVfxKind.GuardBreak:
                    return guardBreakPrefab != null ? guardBreakPrefab : shockwavePrefab;
                case ImpactVfxKind.CriticalBurst:
                    return criticalBurstPrefab != null ? criticalBurstPrefab : sparkPrefab;
                case ImpactVfxKind.ParrySpark:
                    return parrySparkPrefab != null ? parrySparkPrefab : sparkPrefab;
                case ImpactVfxKind.Muzzle:
                    return muzzlePrefab;
                case ImpactVfxKind.Spark:
                default:
                    return sparkPrefab;
            }
        }

        float ResolveLifetime(ImpactVfxKind kind)
        {
            switch (kind)
            {
                case ImpactVfxKind.Muzzle:
                    return Mathf.Max(0.05f, muzzleLifetimeSeconds);
                case ImpactVfxKind.GuardBreak:
                    return Mathf.Max(0.05f, guardBreakLifetimeSeconds);
                default:
                    return Mathf.Max(0.05f, impactLifetimeSeconds);
            }
        }

        void SpawnTimed(GameObject prefab, Vector3 position, Quaternion rotation, float lifetimeSeconds)
        {
            GameObject fx = null;
            bool pooled = false;

            if (PoolManager.Instance != null)
            {
                fx = PoolManager.Instance.Get(prefab, position, rotation);
                pooled = fx != null;
            }

            if (fx == null)
            {
                fx = Instantiate(prefab, position, rotation);
                pooled = false;
            }

            if (fx == null)
                return;

            // Ensure no leftover trails from a prior pooled lifetime.
            ClearTrails(fx);

            if (_despawnRoutines.TryGetValue(fx, out Coroutine existing) && existing != null)
                StopCoroutine(existing);

            Coroutine routine = StartCoroutine(DespawnAfterUnscaled(fx, lifetimeSeconds, pooled));
            _despawnRoutines[fx] = routine;
            if (pooled && !_activePooledFx.Contains(fx))
                _activePooledFx.Add(fx);
        }

        IEnumerator DespawnAfterUnscaled(GameObject fx, float lifetimeSeconds, bool pooled)
        {
            float remaining = Mathf.Max(0.01f, lifetimeSeconds);
            while (remaining > 0f)
            {
                // Pause policy: freeze lifetime while TimeScaleCoordinator holds global pause.
                if (!IsGloballyPaused())
                    remaining -= Time.unscaledDeltaTime;
                yield return null;
            }

            _despawnRoutines.Remove(fx);

            if (fx == null)
                yield break;

            ClearTrails(fx);

            if (pooled && PoolManager.Instance != null)
            {
                _activePooledFx.Remove(fx);
                PoolManager.Instance.Release(fx);
            }
            else
            {
                Destroy(fx);
            }
        }

        void CancelAllDespawnRoutines()
        {
            foreach (KeyValuePair<GameObject, Coroutine> pair in _despawnRoutines)
            {
                if (pair.Value != null)
                    StopCoroutine(pair.Value);
            }

            _despawnRoutines.Clear();
        }

        void ReleaseAllActivePooledFx()
        {
            if (PoolManager.Instance == null)
            {
                _activePooledFx.Clear();
                return;
            }

            for (int i = _activePooledFx.Count - 1; i >= 0; i--)
            {
                GameObject fx = _activePooledFx[i];
                if (fx != null)
                {
                    ClearTrails(fx);
                    PoolManager.Instance.Release(fx);
                }
            }

            _activePooledFx.Clear();
        }

        static void ClearTrails(GameObject go)
        {
            if (go == null)
                return;

            TrailRenderer[] trails = go.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++)
            {
                if (trails[i] == null)
                    continue;
                trails[i].Clear();
                trails[i].emitting = false;
            }
        }

        static bool IsGloballyPaused()
        {
            return TimeScaleCoordinator.Instance != null && TimeScaleCoordinator.Instance.IsGloballyPaused;
        }

        void ResolveOptionalWiring()
        {
            if (cameraFeedback == null)
                cameraFeedback = CameraFeedbackController.Instance != null
                    ? CameraFeedbackController.Instance
                    : FindFirstObjectByType<CameraFeedbackController>();

            if (!autoFindConfigsInResources)
                return;

#if UNITY_EDITOR
            if (telegraphStyleConfig == null)
                telegraphStyleConfig = UnityEditor.AssetDatabase.LoadAssetAtPath<TelegraphStyleConfigSO>(
                    "Assets/_Project/Data/Presentation/CFG-VS_TelegraphStyle.asset");
            if (hitstopConfig == null)
                hitstopConfig = UnityEditor.AssetDatabase.LoadAssetAtPath<HitstopConfigSO>(
                    "Assets/_Project/Data/Combat/CFG-VS_Hitstop.asset");
            if (cameraTraumaConfig == null)
                cameraTraumaConfig = UnityEditor.AssetDatabase.LoadAssetAtPath<CameraTraumaConfigSO>(
                    "Assets/_Project/Data/Presentation/CFG-VS_CameraTrauma.asset");
#endif
        }
    }
}
