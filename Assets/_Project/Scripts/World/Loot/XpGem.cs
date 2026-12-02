using TheLastSasak.Data;
using TheLastSasak.Progression;
using TheLastSasak.World.Budgets;
using UnityEngine;

namespace TheLastSasak.World.Loot
{
    /// <summary>
    /// Dynamic XP gem pickup (Re-make §28.3–28.4 / T-90). Stores exact integer <see cref="XpValue"/>.
    /// Visual tier: Green 1–9 / Blue 10–49 / Gold 50+. Overflow merge adds into this value.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class XpGem : MonoBehaviour, IPoolable
    {
        public const float DefaultCollectRadiusMeters = 1.1f;
        public const float DefaultMagnetRadiusMeters = 3.5f;
        public const float DefaultMagnetSpeed = 14f;

        [SerializeField] private int xpValue = 1;
        [SerializeField] private float magnetRadiusMeters = DefaultMagnetRadiusMeters;
        [SerializeField] private float magnetSpeed = DefaultMagnetSpeed;
        [SerializeField] private bool magnetEnabled = true;

        [Header("Optional Visual")]
        [SerializeField] private Renderer tintRenderer;
        [SerializeField] private TrailRenderer trail;

        Transform _player;
        bool _pooled;
        bool _collected;
        bool _registered;
        int _spatialId;
        Collider _trigger;

        public int XpValue => xpValue;
        public int SpatialId => _spatialId != 0 ? _spatialId : gameObject.GetInstanceID();
        public XpGemVisualTier VisualTier => XpProgressionConfigSO.ResolveGemVisualTier(xpValue);
        public bool IsCollected => _collected;

        void Awake()
        {
            EnsureTrigger();
            if (tintRenderer == null)
                tintRenderer = GetComponentInChildren<Renderer>();
            if (trail == null)
                trail = GetComponentInChildren<TrailRenderer>();
            _spatialId = gameObject.GetInstanceID();
        }

        void OnEnable()
        {
            _spatialId = gameObject.GetInstanceID();
            _collected = false;
        }

        void OnDisable()
        {
            UnregisterIfNeeded();
        }

        void OnDestroy()
        {
            UnregisterIfNeeded();
            LootSpawnBudget.ReleaseStatic(gameObject);
        }

        void Update()
        {
            if (_collected || !magnetEnabled)
                return;

            if (!TryResolvePlayer(out Transform player))
                return;

            Vector3 delta = player.position - transform.position;
            delta.y = 0f;
            float sqr = delta.sqrMagnitude;
            float magnetR = Mathf.Max(0.1f, magnetRadiusMeters);
            if (sqr > magnetR * magnetR)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            Vector3 next = Vector3.MoveTowards(transform.position, player.position, magnetSpeed * dt);
            transform.position = next;
            ExperienceSystem.Instance?.NotifyGemMoved(this);
        }

        void OnTriggerEnter(Collider other)
        {
            if (_collected || other == null || !other.CompareTag("Player"))
                return;

            ExperienceSystem system = ExperienceSystem.Instance;
            if (system != null)
            {
                system.CollectGem(this);
                return;
            }

            // Fail-open when ExperienceSystem is missing (edit-mode / incomplete scene).
            ConsumeForCollection();
            LootSpawnBudget.ReleaseStatic(gameObject);
            ForceDespawn();
        }

        public void Initialize(int exactXpValue, bool fromPool)
        {
            xpValue = Mathf.Max(0, exactXpValue);
            _pooled = fromPool;
            _collected = false;
            _registered = false;
            _spatialId = gameObject.GetInstanceID();
            EnsureTrigger();
            if (trail != null)
                trail.Clear();
            RefreshVisualTier();
            gameObject.SetActive(true);
        }

        public void AddXpValue(int amount)
        {
            if (amount <= 0 || _collected)
                return;

            // §28.4 — overflow merge must preserve integer accuracy; no XP may be lost.
            long sum = (long)xpValue + amount;
            xpValue = sum >= int.MaxValue ? int.MaxValue : (int)sum;
            RefreshVisualTier();
        }

        public void SetXpValueExact(int exactXpValue)
        {
            xpValue = Mathf.Max(0, exactXpValue);
            RefreshVisualTier();
        }

        public void RefreshVisualTier()
        {
            XpGemVisualTier tier = VisualTier;
            if (tintRenderer == null)
                return;

            Color color = ResolveTierColor(tier);
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            tintRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            tintRenderer.SetPropertyBlock(block);

            if (trail != null)
            {
                trail.startColor = color;
                trail.endColor = new Color(color.r, color.g, color.b, 0f);
            }
        }

        public void ConsumeForCollection()
        {
            _collected = true;
            xpValue = 0;
        }

        public void MarkRegistered()
        {
            _registered = true;
        }

        public void DespawnAfterCollect()
        {
            ForceDespawn();
        }

        public void ForceDespawn()
        {
            UnregisterIfNeeded();
            if (_pooled && PoolManager.Instance != null)
            {
                PoolManager.Instance.Release(gameObject);
                return;
            }

            Destroy(gameObject);
        }

        public void OnRentFromPool(PoolLeaseId leaseId)
        {
            _pooled = true;
            _collected = false;
            _registered = false;
            xpValue = 0;
            _spatialId = gameObject.GetInstanceID();
            if (trail != null)
                trail.Clear();
            EnsureTrigger();
        }

        public void OnReturnToPool()
        {
            UnregisterIfNeeded();
            _collected = true;
            xpValue = 0;
            if (trail != null)
                trail.Clear();
        }

        public static Color ResolveTierColor(XpGemVisualTier tier)
        {
            switch (tier)
            {
                case XpGemVisualTier.Blue:
                    return new Color(0.25f, 0.55f, 1f, 1f);
                case XpGemVisualTier.Gold:
                    return new Color(1f, 0.78f, 0.15f, 1f);
                case XpGemVisualTier.Green:
                    return new Color(0.25f, 0.95f, 0.35f, 1f);
                default:
                    return new Color(0.7f, 0.7f, 0.7f, 1f);
            }
        }

        /// <summary>Runtime greybox gem (M_Yellow_Item scale) when no prefab is assigned.</summary>
        public static GameObject CreateRuntimeGreybox(Vector3 position, int exactXpValue)
        {
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "XpGem";
            orb.transform.position = position + Vector3.up * 0.55f;
            float scale = ResolveGreyboxScale(exactXpValue);
            orb.transform.localScale = Vector3.one * scale;

            Collider col = orb.GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;

            Rigidbody body = orb.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            XpGem gem = orb.AddComponent<XpGem>();
            gem.Initialize(exactXpValue, fromPool: false);
            return orb;
        }

        static float ResolveGreyboxScale(int exactXpValue)
        {
            XpGemVisualTier tier = XpProgressionConfigSO.ResolveGemVisualTier(exactXpValue);
            switch (tier)
            {
                case XpGemVisualTier.Gold:
                    return 0.42f;
                case XpGemVisualTier.Blue:
                    return 0.34f;
                default:
                    return 0.26f;
            }
        }

        void EnsureTrigger()
        {
            if (_trigger == null)
                _trigger = GetComponent<Collider>();
            if (_trigger == null)
            {
                SphereCollider sphere = gameObject.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = DefaultCollectRadiusMeters;
                _trigger = sphere;
            }
            else
            {
                _trigger.isTrigger = true;
            }
        }

        bool TryResolvePlayer(out Transform player)
        {
            if (_player != null)
            {
                player = _player;
                return true;
            }

            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go == null)
            {
                player = null;
                return false;
            }

            _player = go.transform;
            player = _player;
            return true;
        }

        void UnregisterIfNeeded()
        {
            if (!_registered && ExperienceSystem.Instance == null)
                return;

            ExperienceSystem.Instance?.UnregisterActiveGem(this);
            _registered = false;
        }
    }
}
