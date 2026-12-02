using TheLastSasak.Combat;
using TheLastSasak.Data;
using TheLastSasak.Enemy;
using UnityEngine;

namespace TheLastSasak.Enemy.Boss
{
    /// <summary>
    /// Patih Wanara Triple Claw executor (Re-make §21.4 / T-77).
    /// Claw 1–2 Standard Parryable; Claw 3 = Cinematic Boss Parry Opportunity
    /// (<see cref="DamageInfo.IsCinematicBossAttack"/> / <see cref="AttackThreatClass.CinematicBossAttack"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WanaraTripleClaw : MonoBehaviour
    {
        [SerializeField] private BossPatternSO patternOverride;
        [SerializeField] private EnemyAttackController attackController;
        [SerializeField] private TelegraphIndicator telegraph;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip claw3HighPitchCue;

        BossPatternSO _pattern;
        Transform _player;
        int _strikeIndex;
        float _phaseTimer;
        StrikePhase _strikePhase;
        bool _hitThisStrike;
        bool _running;
        AttackInstanceId _attackId;
        BossPatternStrikeStep _step;

        enum StrikePhase : byte { Telegraph, Active, Recovery }

        public bool IsRunning => _running;
        public int CurrentStrikeIndex => _strikeIndex;
        public bool IsOnCinematicClaw =>
            _running && _step != null && _step.isCinematicBossParryOpportunity;

        void Awake()
        {
            if (attackController == null)
                attackController = GetComponent<EnemyAttackController>();
            if (telegraph == null)
                telegraph = GetComponentInChildren<TelegraphIndicator>(true);
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();
        }

        public bool TryBegin(BossPatternSO pattern, Transform player)
        {
            if (_running || pattern == null || pattern.PatternKind != BossPatternKind.MeleeCombo)
                return false;
            if (pattern.ComboSteps == null || pattern.ComboSteps.Count == 0)
                return false;

            _pattern = patternOverride != null ? patternOverride : pattern;
            _player = player;
            _strikeIndex = 1;
            _running = true;
            if (!BeginStrike(1))
            {
                _running = false;
                return false;
            }

            return true;
        }

        public void ForceAbort()
        {
            if (!_running)
                return;

            telegraph?.ForceHideForInterrupt();
            attackController?.EndBossPatternWindow();
            attackController?.ExecuteInterruptCleanup();
            _running = false;
            _pattern = null;
            _step = null;
        }

        void Update()
        {
            if (!_running || _pattern == null || _step == null)
                return;

            FacePlayer();
            _phaseTimer -= Time.deltaTime;

            switch (_strikePhase)
            {
                case StrikePhase.Telegraph:
                    if (_phaseTimer <= 0f)
                        EnterActive();
                    break;

                case StrikePhase.Active:
                    TickActiveHit();
                    if (_phaseTimer <= 0f)
                        EnterRecovery();
                    break;

                case StrikePhase.Recovery:
                    if (_phaseTimer <= 0f)
                    {
                        int next = _strikeIndex + 1;
                        if (!_pattern.TryGetComboStep(next, out _))
                        {
                            FinishCombo();
                            return;
                        }

                        _strikeIndex = next;
                        BeginStrike(next);
                    }
                    break;
            }
        }

        bool BeginStrike(int index)
        {
            if (!_pattern.TryGetComboStep(index, out _step) || _step == null)
                return false;

            _strikeIndex = index;
            _strikePhase = StrikePhase.Telegraph;
            _phaseTimer = Mathf.Max(0.01f, _step.telegraphDuration);
            _hitThisStrike = false;
            _attackId = AttackInstanceId.Next();
            attackController?.BeginBossPatternWindow(_attackId);

            FacePlayer();
            ShowStrikeTelegraph();

            if (_step.isCinematicBossParryOpportunity && claw3HighPitchCue != null)
            {
                if (audioSource != null)
                    audioSource.PlayOneShot(claw3HighPitchCue);
                else
                    AudioSource.PlayClipAtPoint(claw3HighPitchCue, transform.position);
            }

            return true;
        }

        void EnterActive()
        {
            telegraph?.ForceHideForInterrupt();
            _strikePhase = StrikePhase.Active;
            _phaseTimer = Mathf.Max(0.01f, _step.activeDuration);
            _hitThisStrike = false;
        }

        void EnterRecovery()
        {
            attackController?.EndBossPatternWindow();
            _strikePhase = StrikePhase.Recovery;
            _phaseTimer = Mathf.Max(0.01f, _step.recoveryDuration);
        }

        void FinishCombo()
        {
            telegraph?.ForceHideForInterrupt();
            attackController?.EndBossPatternWindow();
            _running = false;
            _pattern = null;
            _step = null;
        }

        void TickActiveHit()
        {
            if (_hitThisStrike || _player == null || attackController == null || _step == null)
                return;

            Vector3 origin = transform.position;
            Vector3 forward = transform.forward;
            Vector3 toPlayer = _player.position - origin;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (dist > _step.rangeMeters)
                return;

            float angle = Vector3.Angle(forward, toPlayer.normalized);
            if (angle > _step.arcDegrees * 0.5f)
                return;

            _hitThisStrike = true;
            bool cinematic = _step.isCinematicBossParryOpportunity
                             || _step.threatClass == AttackThreatClass.CinematicBossAttack;

            attackController.DeliverBossPatternDamage(
                _player.gameObject,
                _step.damage,
                canBeParried: CombatTaxonomy.CanPerfectParry(_step.threatClass),
                _step.threatClass,
                isCinematicBossAttack: cinematic,
                _attackId);
        }

        void ShowStrikeTelegraph()
        {
            TelegraphClass cls = _step.telegraphClass;
            if (_step.isCinematicBossParryOpportunity)
                cls = TelegraphClass.CinematicBossOpportunity;

            // §21.4 Claw 3 — bright gold + resonance ring.
            TelegraphShapeType shape = _step.isCinematicBossParryOpportunity
                ? TelegraphShapeType.ExpandingRing
                : _step.telegraphShape;

            float size = _step.isCinematicBossParryOpportunity
                ? Mathf.Max(1.2f, _step.rangeMeters * 0.55f)
                : _step.rangeMeters;

            telegraph?.ShowClassified(
                cls,
                shape,
                transform.position,
                transform.forward,
                size,
                _step.arcDegrees,
                _step.telegraphDuration);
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
