using TheLastSasak.Enemy.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastSasak.UI.HUD
{
    /// <summary>Elite/Boss HP + Poise + phase indicator (§37 / T-111). Does not obscure telegraphs (anchor top).</summary>
    public sealed class BossPhaseUI : MonoBehaviour
    {
        [SerializeField] GameObject rootVisual;
        [SerializeField] Slider hpSlider;
        [SerializeField] Slider poiseSlider;
        [SerializeField] Text nameLabel;
        [SerializeField] Text phaseLabel;
        [SerializeField] StaggerBarUI staggerBar;
        [SerializeField] float retargetIntervalSeconds = 0.35f;

        EnemyHealthPoise _poise;
        BossPhaseController _phase;
        Health _legacyHealth;
        float _retargetTimer;

        public void Bind(EnemyHealthPoise poise, BossPhaseController phase = null)
        {
            Unbind();
            _poise = poise;
            _phase = phase != null ? phase : (poise != null ? poise.GetComponent<BossPhaseController>() : null);
            _legacyHealth = poise != null ? poise.GetComponent<Health>() : null;

            if (_poise != null)
                _poise.OnHealthChanged += HandleHp;
            if (_legacyHealth != null && _poise == null)
                _legacyHealth.OnHealthChanged += HandleHp;
            if (_phase != null)
                _phase.OnPhaseChanged += HandlePhase;

            staggerBar?.Bind(_poise, poiseSlider);
            RefreshAll();
        }

        void OnDisable() => Unbind();

        void Update()
        {
            _retargetTimer -= Time.unscaledDeltaTime;
            if (_retargetTimer <= 0f)
            {
                _retargetTimer = Mathf.Max(0.1f, retargetIntervalSeconds);
                TryAutoBindNearestEliteBoss();
            }

            if (_poise != null)
            {
                HandleHp(_poise.CurrentHealth, _poise.MaxHealth);
                if (poiseSlider != null && staggerBar == null)
                {
                    poiseSlider.maxValue = Mathf.Max(0.01f, _poise.MaxPoise);
                    poiseSlider.value = _poise.CurrentPoise;
                }
            }
        }

        void TryAutoBindNearestEliteBoss()
        {
            if (_poise != null && !_poise.IsDead)
                return;

            BossPhaseController boss = FindFirstObjectByType<BossPhaseController>();
            if (boss != null)
            {
                EnemyHealthPoise poise = boss.GetComponent<EnemyHealthPoise>();
                if (poise != null && !poise.IsDead)
                {
                    Bind(poise, boss);
                    return;
                }
            }

            EnemyHealthPoise[] all = FindObjectsByType<EnemyHealthPoise>(FindObjectsSortMode.None);
            EnemyHealthPoise best = null;
            float bestDist = float.MaxValue;
            Transform player = null;
            GameObject playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null)
                player = playerGo.transform;

            for (int i = 0; i < all.Length; i++)
            {
                EnemyHealthPoise p = all[i];
                if (p == null || p.IsDead || p.Presentation != EnemyPoisePresentation.EliteBossPoise)
                    continue;
                float d = player != null
                    ? (p.transform.position - player.position).sqrMagnitude
                    : 0f;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }

            if (best != null)
                Bind(best, best.GetComponent<BossPhaseController>());
            else
                SetVisible(false);
        }

        void HandleHp(float current, float max)
        {
            SetVisible(true);
            if (hpSlider != null)
            {
                hpSlider.maxValue = Mathf.Max(0.01f, max);
                hpSlider.value = current;
            }

            if (nameLabel != null && _poise != null)
                nameLabel.text = _poise.name.Replace("(Clone)", string.Empty).Trim();
        }

        void HandlePhase(int phase, BossStageConfig cfg)
        {
            if (phaseLabel == null)
                return;
            string cfgName = cfg != null ? cfg.stageName : string.Empty;
            phaseLabel.text = string.IsNullOrEmpty(cfgName)
                ? $"Phase {phase}"
                : $"Phase {phase} · {cfgName}";
        }

        void RefreshAll()
        {
            if (_poise == null)
            {
                SetVisible(false);
                return;
            }

            HandleHp(_poise.CurrentHealth, _poise.MaxHealth);
            if (_phase != null)
                HandlePhase(_phase.CurrentPhase, null);
            SetVisible(!_poise.IsDead);
        }

        void Unbind()
        {
            if (_poise != null)
                _poise.OnHealthChanged -= HandleHp;
            if (_legacyHealth != null)
                _legacyHealth.OnHealthChanged -= HandleHp;
            if (_phase != null)
                _phase.OnPhaseChanged -= HandlePhase;
            _poise = null;
            _phase = null;
            _legacyHealth = null;
        }

        void SetVisible(bool visible)
        {
            if (rootVisual != null)
                rootVisual.SetActive(visible);
        }
    }
}
