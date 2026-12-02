using System.Collections;
using System.Collections.Generic;
using TheLastSasak.Combat;
using TheLastSasak.Data;
using UnityEngine;

namespace TheLastSasak.Presentation
{
    /// <summary>
    /// Localized Cinematic Boss Parry presentation owner (Re-make §9.1–9.3 / §41.6 / T-57).
    /// Slows only the player + affected boss (Animator + player action timeline). Never writes
    /// <see cref="Time.timeScale"/> — that remains <see cref="TheLastSasak.Core.TimeScaleCoordinator"/> only.
    /// Horde AI / WaveDirector / AttackTokenDirector / UI keep normal speed.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-5)]
    public sealed class CinematicActionController : MonoBehaviour
    {
        public static CinematicActionController Instance { get; private set; }

        [Header("§9.1 Baseline")]
        [SerializeField] float localTimeScale = CombatTaxonomy.CinematicBossParryLocalTimeScale;
        [SerializeField] float realtimeDurationSeconds = CombatTaxonomy.CinematicBossParryRealtimeDurationSeconds;
        [SerializeField] float cameraZoomPercent = CombatTaxonomy.CinematicBossParryCameraZoomPercent;

        [Header("Optional Wiring")]
        [SerializeField] CameraManager cameraManager;
        [SerializeField] IsometricCameraShake cameraShake;

        readonly List<AnimatorSpeedRecord> _animatorRecords = new List<AnimatorSpeedRecord>(8);
        Coroutine _routine;
        PlayerCombatController _playerCombat;
        PlayerMotor _playerMotor;
        float _cachedPlayerActionScale = 1f;
        bool _cachedMotorEnabled = true;

        struct AnimatorSpeedRecord
        {
            public Animator Animator;
            public float BaselineSpeed;
        }

        public bool IsPlaying { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            if (cameraManager == null)
                cameraManager = FindFirstObjectByType<CameraManager>();
            if (cameraShake == null)
                cameraShake = IsometricCameraShake.Instance != null
                    ? IsometricCameraShake.Instance
                    : FindFirstObjectByType<IsometricCameraShake>();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>Static entry used by <see cref="ParryDodgeController"/> cinematic success.</summary>
        public static bool TryPlayBossParry(GameObject player, GameObject boss)
        {
            CinematicActionController controller = Instance;
            if (controller == null)
                controller = FindFirstObjectByType<CinematicActionController>();

            if (controller == null)
            {
                GameObject host = player != null ? player : boss;
                if (host == null)
                    return false;
                controller = host.AddComponent<CinematicActionController>();
            }

            controller.PlayBossParry(player, boss);
            return true;
        }

        public void PlayBossParry(GameObject player, GameObject boss)
        {
            if (_routine != null)
                StopCoroutine(_routine);

            _routine = StartCoroutine(BossParryRoutine(player, boss));
        }

        IEnumerator BossParryRoutine(GameObject player, GameObject boss)
        {
            IsPlaying = true;

            _playerCombat = player != null ? player.GetComponent<PlayerCombatController>() : null;
            _playerMotor = player != null ? player.GetComponent<PlayerMotor>() : null;

            // Lock non-cinematic inputs for the presentation window (§10.2 #3).
            _playerCombat?.SetCinematicBossParryActive(true);

            _cachedPlayerActionScale = _playerCombat != null ? _playerCombat.GetLocalActionTimeScale() : 1f;
            _playerCombat?.SetLocalActionTimeScale(localTimeScale);

            if (_playerMotor != null)
            {
                _cachedMotorEnabled = _playerMotor.CanMove;
                _playerMotor.SetMovementEnabled(false);
            }

            CaptureAndSlowAnimators(player, boss, localTimeScale);

            cameraManager?.PlayCinematicZoom(cameraZoomPercent, realtimeDurationSeconds);
            cameraShake?.PlayCinematicParry();

            Vector3 audioPoint = player != null ? player.transform.position : transform.position;
            AudioDirector.Instance?.NotifyCinematicParry(audioPoint);

            // Real-time wait — never depend on Time.timeScale (§9.3).
            float elapsed = 0f;
            while (elapsed < realtimeDurationSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            RestoreAnimators();
            _playerCombat?.SetLocalActionTimeScale(_cachedPlayerActionScale);
            if (_playerMotor != null)
                _playerMotor.SetMovementEnabled(_cachedMotorEnabled);

            _playerCombat?.SetCinematicBossParryActive(false);

            IsPlaying = false;
            _routine = null;
        }

        void CaptureAndSlowAnimators(GameObject player, GameObject boss, float speed)
        {
            RestoreAnimators();
            AddAnimator(player, speed);
            AddAnimator(boss, speed);
        }

        void AddAnimator(GameObject root, float speed)
        {
            if (root == null)
                return;

            Animator[] animators = root.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                Animator anim = animators[i];
                if (anim == null)
                    continue;

                _animatorRecords.Add(new AnimatorSpeedRecord
                {
                    Animator = anim,
                    BaselineSpeed = anim.speed > 0.01f ? anim.speed : 1f
                });
                anim.speed = Mathf.Clamp(speed, 0.01f, 1f);
            }
        }

        void RestoreAnimators()
        {
            for (int i = 0; i < _animatorRecords.Count; i++)
            {
                AnimatorSpeedRecord record = _animatorRecords[i];
                if (record.Animator != null)
                    record.Animator.speed = record.BaselineSpeed;
            }

            _animatorRecords.Clear();
        }
    }
}
