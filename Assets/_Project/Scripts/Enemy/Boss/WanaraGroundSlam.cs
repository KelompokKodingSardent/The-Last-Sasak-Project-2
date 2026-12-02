using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Enemy;
using UnityEngine;

namespace TheLastSasak.Enemy.Boss
{
    /// <summary>
    /// Patih Wanara Ground Slam executor (Re-make §21.3 / T-77).
    /// Unparryable expanding ring — collision band must match the visual shockwave.
    /// Damage only during the authored collision window via <see cref="DamageResolver"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WanaraGroundSlam : MonoBehaviour
    {
        [SerializeField] private BossPatternSO patternOverride;
        [SerializeField] private EnemyAttackController attackController;
        [SerializeField] private TelegraphIndicator telegraph;
        [SerializeField] private GroundTelegraphView groundTelegraph;

        BossPatternSO _pattern;
        Transform _player;
        Vector3 _waveOrigin;
        float _telegraphRemaining;
        float _activeElapsed;
        float _recoveryRemaining;
        bool _hitPlayerThisWave;
        Phase _phase = Phase.Idle;
        AttackInstanceId _attackId;

        enum Phase : byte { Idle, Telegraph, Active, Recovery }

        public bool IsRunning => _phase != Phase.Idle;
        public BossPatternSO ActivePattern => _pattern;

        void Awake()
        {
            if (attackController == null)
                attackController = GetComponent<EnemyAttackController>();
            if (telegraph == null)
                telegraph = GetComponentInChildren<TelegraphIndicator>(true);
            if (groundTelegraph == null)
                groundTelegraph = GetComponentInChildren<GroundTelegraphView>(true);
        }

        public bool TryBegin(BossPatternSO pattern, Transform player)
        {
            if (IsRunning || pattern == null || pattern.PatternKind != BossPatternKind.ExpandingRingShockwave)
                return false;

            _pattern = patternOverride != null ? patternOverride : pattern;
            _player = player;
            _waveOrigin = transform.position + _pattern.WaveOriginOffset;
            _telegraphRemaining = Mathf.Max(0.01f, _pattern.TelegraphDuration);
            _activeElapsed = 0f;
            _recoveryRemaining = Mathf.Max(0f, _pattern.RecoveryDuration);
            _hitPlayerThisWave = false;
            _phase = Phase.Telegraph;
            _attackId = AttackInstanceId.Next();

            attackController?.BeginBossPatternWindow(_attackId);
            ShowTelegraph();
            return true;
        }

        public void ForceAbort()
        {
            if (_phase == Phase.Idle)
                return;

            HideTelegraphs();
            attackController?.EndBossPatternWindow();
            attackController?.ExecuteInterruptCleanup();
            _phase = Phase.Idle;
            _pattern = null;
        }

        void Update()
        {
            if (_phase == Phase.Idle || _pattern == null)
                return;

            float dt = Time.deltaTime;
            switch (_phase)
            {
                case Phase.Telegraph:
                    _telegraphRemaining -= dt;
                    if (_telegraphRemaining <= 0f)
                    {
                        HideTelegraphs();
                        _phase = Phase.Active;
                        _activeElapsed = 0f;
                        _hitPlayerThisWave = false;
                    }
                    break;

                case Phase.Active:
                    _activeElapsed += dt;
                    TickExpandingRingCollision();
                    UpdateExpandingVisual();
                    if (_activeElapsed >= _pattern.ActiveDuration)
                    {
                        HideTelegraphs();
                        _phase = Phase.Recovery;
                        _recoveryRemaining = Mathf.Max(0.01f, _pattern.RecoveryDuration);
                        attackController?.EndBossPatternWindow();
                    }
                    break;

                case Phase.Recovery:
                    _recoveryRemaining -= dt;
                    if (_recoveryRemaining <= 0f)
                    {
                        _phase = Phase.Idle;
                        _pattern = null;
                    }
                    break;
            }
        }

        void TickExpandingRingCollision()
        {
            if (_hitPlayerThisWave || _player == null || attackController == null)
                return;

            // §21.3 — only the ring band deals damage; interior / exterior / visual-only overlap do not.
            if (!_pattern.IsPointInsideExpandingRingCollision(_waveOrigin, _player.position, _activeElapsed))
                return;

            _hitPlayerThisWave = true;
            attackController.DeliverBossPatternDamage(
                _player.gameObject,
                _pattern.Damage,
                canBeParried: false,
                AttackThreatClass.UnparryableAttack,
                isCinematicBossAttack: false,
                _attackId);
        }

        void ShowTelegraph()
        {
            float radius = _pattern.MaxRadius;
            telegraph?.ShowClassified(
                TelegraphClass.Unparryable,
                TelegraphShapeType.ExpandingRing,
                _waveOrigin,
                Vector3.forward,
                radius,
                360f,
                _pattern.TelegraphDuration);

            groundTelegraph?.ShowExpandingRing(_waveOrigin, radius, _pattern.TelegraphDuration + _pattern.ActiveDuration);
        }

        void UpdateExpandingVisual()
        {
            float radius = _pattern.EvaluateExpandingRingRadius(_activeElapsed);
            groundTelegraph?.UpdateExpandingRingRadius(radius);
        }

        void HideTelegraphs()
        {
            telegraph?.ForceHideForInterrupt();
            groundTelegraph?.Hide();
        }
    }
}
