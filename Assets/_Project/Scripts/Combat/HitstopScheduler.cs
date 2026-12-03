using System.Collections.Generic;
using TheLastSasak.Core;
using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>
    /// Per-actor hitstop authority (Re-make §32.1). Drives <see cref="Animator.speed"/> only —
    /// never writes global <see cref="Time.timeScale"/> (§9.3 / §46.3).
    /// Overlapping hits on the same actor keep the maximum remaining duration (not additive).
    /// Pool contract: call <see cref="ClearActor"/> / <see cref="NotifyReturnedToPool"/> so speed resets to 1.
    /// </summary>
    public sealed class HitstopScheduler : MonoBehaviour
    {
        public const float LightHitstopDuration = 0.035f;
        public const float FinisherHitstopDuration = 0.060f;
        public const float DefaultAnimatorSpeed = 0.05f;

        public static HitstopScheduler Instance { get; private set; }

        [SerializeField] private float minDuration = 0.01f;
        [SerializeField] private float maxDuration = 0.25f;
        [SerializeField] private float defaultAnimatorSpeed = DefaultAnimatorSpeed;

        private readonly Dictionary<int, ActorHitstopState> _states = new Dictionary<int, ActorHitstopState>(32);
        private readonly List<int> _expiredScratch = new List<int>(8);
        private readonly List<int> _keyScratch = new List<int>(32);
        private bool _bridgeRegistered;
        private System.Action<HitstopRequest> _legacyBridgeHandler;

        private struct ActorHitstopState
        {
            public GameObject Actor;
            public Animator Animator;
            public float Remaining;
            public float AppliedSpeed;
            public float BaselineSpeed;
            public EntityRuntimeToken Token;
            public uint InstanceGeneration;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            RegisterLegacyBridge(true);
        }

        private void OnDisable()
        {
            RegisterLegacyBridge(false);
            ClearAll();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            RegisterLegacyBridge(false);
        }

        private void Update()
        {
            if (_states.Count == 0)
                return;

            if (IsGlobalPauseActive())
            {
                ClearAll();
                return;
            }

            float dt = Time.unscaledDeltaTime;
            _expiredScratch.Clear();
            _keyScratch.Clear();

            // Snapshot keys so Update never mutates the Dictionary while enumerating it.
            foreach (int key in _states.Keys)
                _keyScratch.Add(key);

            for (int i = 0; i < _keyScratch.Count; i++)
            {
                int key = _keyScratch[i];
                if (!_states.TryGetValue(key, out ActorHitstopState state))
                    continue;

                if (state.Actor == null || state.Animator == null)
                {
                    _expiredScratch.Add(key);
                    continue;
                }

                state.Remaining -= dt;
                if (state.Remaining <= 0f)
                {
                    RestoreAnimator(ref state);
                    _expiredScratch.Add(key);
                }
                else
                {
                    _states[key] = state;
                }
            }

            for (int i = 0; i < _expiredScratch.Count; i++)
                _states.Remove(_expiredScratch[i]);
        }

        public void PlayLight(GameObject actor) => Play(actor, LightHitstopDuration, defaultAnimatorSpeed);

        public void PlayFinisher(GameObject actor) => Play(actor, FinisherHitstopDuration, defaultAnimatorSpeed);

        public void Play(GameObject actor, float duration, float animatorSpeed = -1f)
        {
            Play(EntityRuntimeToken.Invalid, actor, duration, animatorSpeed);
        }

        public void Play(EntityRuntimeToken token, GameObject actor, float duration, float animatorSpeed = -1f)
        {
            if (actor == null || duration <= 0f)
                return;

            if (IsGlobalPauseActive())
                return;

            float clampedDuration = Mathf.Clamp(duration, minDuration, maxDuration);
            float speed = animatorSpeed > 0f
                ? Mathf.Clamp(animatorSpeed, 0.01f, 1f)
                : defaultAnimatorSpeed;

            int key = ResolveKey(token, actor);
            if (_states.TryGetValue(key, out ActorHitstopState existing))
            {
                // Keep maximum remaining duration — never add (§32.1).
                if (clampedDuration <= existing.Remaining)
                    return;

                existing.Remaining = clampedDuration;
                existing.AppliedSpeed = Mathf.Min(existing.AppliedSpeed, speed);
                existing.Token = token.IsValid ? token : existing.Token;
                existing.Actor = actor;
                if (existing.Animator == null)
                    existing.Animator = ResolveAnimator(actor);

                if (existing.Animator != null)
                    existing.Animator.speed = existing.AppliedSpeed;

                _states[key] = existing;
                return;
            }

            Animator animator = ResolveAnimator(actor);
            if (animator == null)
                return;

            var state = new ActorHitstopState
            {
                Actor = actor,
                Animator = animator,
                Remaining = clampedDuration,
                AppliedSpeed = speed,
                BaselineSpeed = animator.speed > 0.01f ? animator.speed : 1f,
                Token = token,
                InstanceGeneration = token.IsValid ? token.SpawnGeneration : 0u
            };

            animator.speed = speed;
            _states[key] = state;
        }

        public void PlayOnActors(float duration, float animatorSpeed, params GameObject[] actors)
        {
            if (actors == null || actors.Length == 0)
                return;

            for (int i = 0; i < actors.Length; i++)
                Play(actors[i], duration, animatorSpeed);
        }

        /// <summary>Restore Animator.speed = 1 and drop tracking (pool return / despawn).</summary>
        public void ClearActor(GameObject actor)
        {
            if (actor == null)
                return;

            int instanceKey = actor.GetInstanceID();
            if (_states.TryGetValue(instanceKey, out ActorHitstopState byInstance))
            {
                RestoreAnimator(ref byInstance);
                _states.Remove(instanceKey);
            }

            // Also clear any token-keyed entry pointing at this actor.
            _expiredScratch.Clear();
            _keyScratch.Clear();
            foreach (int key in _states.Keys)
                _keyScratch.Add(key);

            for (int i = 0; i < _keyScratch.Count; i++)
            {
                int key = _keyScratch[i];
                if (!_states.TryGetValue(key, out ActorHitstopState state))
                    continue;
                if (state.Actor != actor)
                    continue;

                RestoreAnimator(ref state);
                _expiredScratch.Add(key);
            }

            for (int i = 0; i < _expiredScratch.Count; i++)
                _states.Remove(_expiredScratch[i]);
        }

        public void NotifyReturnedToPool(GameObject actor) => ClearActor(actor);

        public void ClearAll()
        {
            foreach (KeyValuePair<int, ActorHitstopState> pair in _states)
            {
                ActorHitstopState state = pair.Value;
                RestoreAnimator(ref state);
            }

            _states.Clear();
        }

        public bool IsActorInHitstop(GameObject actor)
        {
            if (actor == null)
                return false;

            if (_states.TryGetValue(actor.GetInstanceID(), out ActorHitstopState state))
                return state.Remaining > 0f && state.Actor == actor;

            foreach (KeyValuePair<int, ActorHitstopState> pair in _states)
            {
                if (pair.Value.Actor == actor && pair.Value.Remaining > 0f)
                    return true;
            }

            return false;
        }

        private static int ResolveKey(EntityRuntimeToken token, GameObject actor)
        {
            if (token.IsValid)
                return unchecked((int)token.ActorId);

            return actor.GetInstanceID();
        }

        private static Animator ResolveAnimator(GameObject actor)
        {
            Animator animator = actor.GetComponentInChildren<Animator>(true);
            return animator;
        }

        private static void RestoreAnimator(ref ActorHitstopState state)
        {
            if (state.Animator == null)
                return;

            state.Animator.speed = 1f;
        }

        private static bool IsGlobalPauseActive()
        {
            if (TimeScaleCoordinator.Instance != null)
                return TimeScaleCoordinator.Instance.IsGloballyPaused;

            return GameStateController.Instance != null && GameStateController.Instance.CurrentState == GameState.Paused;
        }

        private void RegisterLegacyBridge(bool enable)
        {
            if (enable)
            {
                if (_bridgeRegistered)
                    return;

                _legacyBridgeHandler = HandleLegacyHitstopRequest;
                TimeEffectController.HitstopBridge = _legacyBridgeHandler;
                _bridgeRegistered = true;
            }
            else if (_bridgeRegistered)
            {
                if (TimeEffectController.HitstopBridge == _legacyBridgeHandler)
                    TimeEffectController.HitstopBridge = null;

                _legacyBridgeHandler = null;
                _bridgeRegistered = false;
            }
        }

        /// <summary>
        /// Legacy Play* calls have no actor — apply to the Player as a best-effort presentation fallback.
        /// Prefer <see cref="Play(GameObject, float, float)"/> from combat feedback paths.
        /// </summary>
        private void HandleLegacyHitstopRequest(HitstopRequest request)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return;

            float speed = Mathf.Clamp(request.TimeScale, 0.01f, 1f);
            Play(player, request.Duration, speed);
        }
    }
}
