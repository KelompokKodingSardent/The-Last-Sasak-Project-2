using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Enemy.Combat
{
    /// <summary>
    /// Ensures Elite/Boss (Rust Bear §20.4 / §12.3) have a visible world-space Poise bar.
    /// Presentation only — Poise authority remains <see cref="EnemyHealthPoise"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ElitePoiseBarPresenter : MonoBehaviour
    {
        public const float DefaultBarHeight = 1.55f;
        public const float EliteBarHeight = 1.75f;

        [SerializeField] private EnemyHealthPoise poise;
        [SerializeField] private BossStaggerBar staggerBarView;
        [SerializeField] private Transform fillTransform;
        [SerializeField] private bool autoBuildIfMissing = true;
        [SerializeField] private float barLocalHeight = EliteBarHeight;
        [SerializeField] private Vector3 barLocalScale = new Vector3(1.35f, 0.09f, 0.09f);

        Transform _barRoot;
        bool _built;

        public BossStaggerBar StaggerBarView => staggerBarView;
        public bool HasVisibleBar =>
            poise != null && poise.ShowsPoiseBar && _barRoot != null && _barRoot.gameObject.activeSelf;

        void Awake()
        {
            if (poise == null)
                poise = GetComponent<EnemyHealthPoise>();
            if (staggerBarView == null)
                staggerBarView = GetComponent<BossStaggerBar>();
        }

        void OnEnable()
        {
            EnsurePresentation();
        }

        void LateUpdate()
        {
            if (poise == null)
                return;

            bool show = poise.ShowsPoiseBar && !poise.IsDead && poise.MaxPoise > 0.01f;
            if (_barRoot != null && _barRoot.gameObject.activeSelf != show)
                _barRoot.gameObject.SetActive(show);
        }

        /// <summary>
        /// Call after <see cref="EnemyHealthPoise.ConfigureFromDefinition"/> so the bar mirrors Elite Poise.
        /// </summary>
        public void EnsurePresentation()
        {
            if (poise == null)
                poise = GetComponent<EnemyHealthPoise>();
            if (poise == null)
                return;

            if (poise.Presentation != EnemyPoisePresentation.EliteBossPoise || poise.MaxPoise <= 0.01f)
            {
                if (_barRoot != null)
                    _barRoot.gameObject.SetActive(false);
                return;
            }

            if (fillTransform == null && autoBuildIfMissing && !_built)
                BuildWorldBar();

            if (staggerBarView == null)
                staggerBarView = GetComponent<BossStaggerBar>();
            if (staggerBarView == null)
                staggerBarView = gameObject.AddComponent<BossStaggerBar>();

            if (fillTransform != null)
                staggerBarView.Bind(poise, fillTransform);

            if (_barRoot != null)
                _barRoot.gameObject.SetActive(poise.ShowsPoiseBar);
        }

        public void ConfigureForRoster(EnemyRosterArchetype roster)
        {
            barLocalHeight = roster == EnemyRosterArchetype.Boss ? 2.35f : EliteBarHeight;
            if (_barRoot != null)
                _barRoot.localPosition = new Vector3(0f, barLocalHeight, 0f);
            EnsurePresentation();
        }

        void BuildWorldBar()
        {
            _built = true;

            Transform existing = transform.Find("StaggerBar");
            if (existing != null)
            {
                _barRoot = existing;
                Transform existingFill = existing.Find("Fill");
                if (existingFill != null)
                    fillTransform = existingFill;
                return;
            }

            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(bar.GetComponent<Collider>());
            bar.name = "StaggerBar";
            bar.transform.SetParent(transform, false);
            bar.transform.localPosition = new Vector3(0f, barLocalHeight, 0f);
            bar.transform.localScale = barLocalScale;
            _barRoot = bar.transform;

            GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(fill.GetComponent<Collider>());
            fill.name = "Fill";
            fill.transform.SetParent(bar.transform, false);
            fill.transform.localPosition = Vector3.zero;
            fill.transform.localScale = new Vector3(0.98f, 0.7f, 0.7f);
            fillTransform = fill.transform;
        }
    }
}
