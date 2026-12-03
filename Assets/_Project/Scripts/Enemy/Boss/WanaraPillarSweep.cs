using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Enemy;
using UnityEngine;

namespace TheLastSasak.Enemy.Boss
{
    /// <summary>
    /// Patih Wanara Pillar Sweep executor (Re-make §21.5 / T-77).
    /// Phase 2 only (HP &lt; 50%). Unparryable 180° arc. 1.6s Exhausted Roar recovery is a
    /// guaranteed punish window and does <b>not</b> consume another Attack Token.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WanaraPillarSweep : MonoBehaviour
    {
        [SerializeField] private BossPatternSO patternOverride;
        [SerializeField] private EnemyAttackController attackController;
        [SerializeField] private TelegraphIndicator telegraph;
        [SerializeField] private string pillarTag = "Pillar";
        [SerializeField] private float pillarSearchRadius = 14f;

        BossPatternSO _pattern;
        Transform _player;
        Vector3 _sweepForward;
        float _telegraphRemaining;
        float _activeRemaining;
        float _recoveryRemaining;
        bool _hitPlayer;
        bool _holdsToken;
        Phase _phase = Phase.Idle;
        AttackInstanceId _attackId;
        Transform _claimedPillar;

        enum Phase : byte { Idle, Telegraph, Active, Recovery }

        public bool IsRunning => _phase != Phase.Idle;
        /// <summary>§21.5 — true during Exhausted Roar punish window.</summary>
        public bool IsInPunishRecovery => _phase == Phase.Recovery;

        void Awake()
        {
            if (attackController == null)
                attackController = GetComponent<EnemyAttackController>();
            if (telegraph == null)
                telegraph = GetComponentInChildren<TelegraphIndicator>(true);
        }

        public bool TryBegin(BossPatternSO pattern, Transform player, bool alreadyHoldsAttackToken)
        {
            if (IsRunning || pattern == null || pattern.PatternKind != BossPatternKind.ArcSweep)
                return false;

            _pattern = patternOverride != null ? patternOverride : pattern;
            _player = player;
            _holdsToken = alreadyHoldsAttackToken;
            _telegraphRemaining = Mathf.Max(0.01f, _pattern.TelegraphDuration);
            _activeRemaining = Mathf.Max(0.01f, _pattern.ActiveDuration);
            _recoveryRemaining = Mathf.Max(0.01f, _pattern.RecoveryDuration);
            _hitPlayer = false;
            _phase = Phase.Telegraph;
            _attackId = AttackInstanceId.Next();

            FacePlayer();
            _sweepForward = transform.forward;
            ClaimNearestTeakPillar();

            attackController?.BeginBossPatternWindow(_attackId);
            telegraph?.ShowClassified(
                TelegraphClass.Unparryable,
                TelegraphShapeType.Arc,
                transform.position,
                _sweepForward,
                _pattern.SweepRangeMeters,
                _pattern.SweepArcDegrees,
                _pattern.TelegraphDuration);

            return true;
        }

        public void ForceAbort()
        {
            if (_phase == Phase.Idle)
                return;

            telegraph?.ForceHideForInterrupt();
            attackController?.EndBossPatternWindow();
            attackController?.ExecuteInterruptCleanup();
            ReleaseTokenIfHeld();
            RestoreClaimedPillar();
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
                        telegraph?.ForceHideForInterrupt();
                        DetachClaimedPillarVisual();
                        _phase = Phase.Active;
                        _activeRemaining = Mathf.Max(0.01f, _pattern.ActiveDuration);
                        _hitPlayer = false;
                    }
                    break;

                case Phase.Active:
                    _activeRemaining -= dt;
                    TickArcCollision();
                    if (_activeRemaining <= 0f)
                    {
                        attackController?.EndBossPatternWindow();
                        // §21.5 — enter Exhausted Roar punish; do not request/consume another token.
                        ReleaseTokenIfHeld();
                        _phase = Phase.Recovery;
                        _recoveryRemaining = Mathf.Max(0.01f, _pattern.RecoveryDuration);
                    }
                    break;

                case Phase.Recovery:
                    _recoveryRemaining -= dt;
                    if (_recoveryRemaining <= 0f)
                    {
                        RestoreClaimedPillar();
                        _phase = Phase.Idle;
                        _pattern = null;
                    }
                    break;
            }
        }

        void TickArcCollision()
        {
            if (_hitPlayer || _player == null || attackController == null)
                return;

            float elapsed = _pattern.ActiveDuration - _activeRemaining;
            if (!_pattern.IsPointInsideArcSweepCollision(
                    transform.position,
                    _sweepForward,
                    _player.position,
                    elapsed))
                return;

            _hitPlayer = true;
            attackController.DeliverBossPatternDamage(
                _player.gameObject,
                _pattern.Damage,
                canBeParried: false,
                AttackThreatClass.UnparryableAttack,
                isCinematicBossAttack: false,
                _attackId);
        }

        void ClaimNearestTeakPillar()
        {
            _claimedPillar = null;
            Collider[] hits = Physics.OverlapSphere(transform.position, pillarSearchRadius, ~0, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];
                if (col == null)
                    continue;
                if (!IsTeakPillar(col))
                    continue;

                float d = (col.transform.position - transform.position).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    _claimedPillar = col.transform;
                }
            }
        }

        bool IsTeakPillar(Collider col)
        {
            if (col == null || col.gameObject == null)
                return false;

            if (col.GetComponentInParent<ChargePillarMarker>() != null)
                return true;

            if (!string.IsNullOrEmpty(pillarTag))
            {
                try
                {
                    // Prefer CompareTag only when the tag exists in TagManager.
                    GameObject.FindGameObjectsWithTag(pillarTag);
                    if (col.CompareTag(pillarTag))
                        return true;
                }
                catch (UnityException)
                {
                    // Tag missing from TagManager — fall through to name / marker checks.
                }
            }

            string n = col.gameObject.name;
            return !string.IsNullOrEmpty(n) &&
                   (n.IndexOf("Pillar", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Teak", System.StringComparison.OrdinalIgnoreCase) >= 0);
        }

        void DetachClaimedPillarVisual()
        {
            if (_claimedPillar == null)
                return;
            // Presentation: hide pillar mesh for the sweep (arena prop "removed").
            _claimedPillar.gameObject.SetActive(false);
        }

        void RestoreClaimedPillar()
        {
            if (_claimedPillar != null)
                _claimedPillar.gameObject.SetActive(true);
            _claimedPillar = null;
        }

        void ReleaseTokenIfHeld()
        {
            if (!_holdsToken)
                return;
            AttackTokenDirector.TryRelease(GetComponent<EnemyBrain>());
            _holdsToken = false;
        }

        void FacePlayer()
        {
            if (_player == null)
                return;
            Vector3 to = _player.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
        }
    }
}
