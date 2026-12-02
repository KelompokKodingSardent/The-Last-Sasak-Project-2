using System.Collections.Generic;
using TheLastSasak.Core;
using TheLastSasak.Data;
using UnityEngine;
using UnityEngine.Audio;

namespace TheLastSasak.Presentation
{
    /// <summary>§35.1 combat mix layers.</summary>
    public enum AudioCombatLayer : byte
    {
        Whoosh = 0,
        MaterialImpact = 1,
        CombatAccent = 2,
        DefensiveFeedback = 3,
        TelegraphAudio = 4
    }

    /// <summary>
    /// Combat audio concurrency authority (Re-make §35.1–35.3 / §2.5 / §41.6 / T-102).
    /// Five mix layers; Material Impact capped at 4 voices / 0.05s (5th replaces quietest);
    /// Cinematic Parry / Heavy Finisher duck ordinary horde layers by -6 dB; Telegraph stays identifiable.
    /// Never writes <see cref="Time.timeScale"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-7)]
    public sealed class AudioDirector : MonoBehaviour
    {
        public const int MaxMaterialImpactsPerWindow = 4;
        public const float MaterialImpactWindowSeconds = 0.05f;
        public const float CinematicDuckDecibels = -6f;
        public const float DefaultOneShotLifetimeFallback = 0.35f;

        public static AudioDirector Instance { get; private set; }

        [Header("Mixer Groups (§35.1)")]
        [SerializeField] AudioMixer audioMixer;
        [SerializeField] AudioMixerGroup whooshGroup;
        [SerializeField] AudioMixerGroup materialImpactGroup;
        [SerializeField] AudioMixerGroup combatAccentGroup;
        [SerializeField] AudioMixerGroup defensiveFeedbackGroup;
        [SerializeField] AudioMixerGroup telegraphAudioGroup;

        [Header("Concurrency (§35.2)")]
        [SerializeField] int maxMaterialImpactsPerWindow = MaxMaterialImpactsPerWindow;
        [SerializeField] float materialImpactWindowSeconds = MaterialImpactWindowSeconds;

        [Header("Priority Mixing (§35.3)")]
        [SerializeField] float cinematicDuckDecibels = CinematicDuckDecibels;
        [SerializeField] float duckReleaseSeconds = 0.18f;

        [Header("Source Pool")]
        [SerializeField] int sourcePoolSize = 24;
        [SerializeField] Transform sourceRoot;

        [Header("Default Cue Slots (optional placeholders)")]
        [SerializeField] AudioClip defaultWhoosh;
        [SerializeField] AudioClip defaultMaterialImpact;
        [SerializeField] AudioClip defaultCombatAccent;
        [SerializeField] AudioClip defaultDefensive;
        [SerializeField] AudioClip defaultParryableTelegraph;
        [SerializeField] AudioClip defaultCinematicTelegraph;
        [SerializeField] AudioClip defaultUnparryableTelegraph;
        [SerializeField] AudioClip cinematicParryAccent;
        [SerializeField] AudioClip heavyFinisherAccent;

        readonly List<ActiveVoice> _activeVoices = new List<ActiveVoice>(32);
        readonly List<float> _materialImpactTimestamps = new List<float>(8);
        readonly Queue<AudioSource> _idleSources = new Queue<AudioSource>(32);
        readonly List<AudioSource> _allSources = new List<AudioSource>(32);

        float _duckRemaining;
        float _duckTargetDb;
        bool _duckActive;
        float _sfxVolumeMul = 1f;
        float _dialogueVolumeMul = 1f;

        struct ActiveVoice
        {
            public AudioSource Source;
            public AudioCombatLayer Layer;
            public float StartUnscaledTime;
            public float EndUnscaledTime;
            public float Volume;
            public int Priority;
            public bool CountsAsMaterialImpact;
        }

        public bool IsDuckActive => _duckActive;
        public float CurrentDuckDecibels => _duckActive ? _duckTargetDb : 0f;
        public float SfxVolumeMultiplier => _sfxVolumeMul;
        public float DialogueVolumeMultiplier => _dialogueVolumeMul;

        /// <summary>§38 / T-113 — SFX vs Dialogue volume splits from AccessibilitySettings.</summary>
        public void SetAccessibilityVolumes(float sfxLinear, float dialogueLinear)
        {
            _sfxVolumeMul = Mathf.Clamp01(sfxLinear);
            _dialogueVolumeMul = Mathf.Clamp01(dialogueLinear);
            ApplyDuckToAllActive();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            EnsureSourcePool();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            PruneFinishedVoices(now);
            PruneMaterialImpactWindow(now);
            TickDuck(Time.unscaledDeltaTime);

            if (IsGloballyPaused())
                PauseActiveSources(true);
            else
                PauseActiveSources(false);
        }

        public void SetMixerGroups(
            AudioMixerGroup whoosh,
            AudioMixerGroup impact,
            AudioMixerGroup accent,
            AudioMixerGroup defense,
            AudioMixerGroup telegraph)
        {
            whooshGroup = whoosh;
            materialImpactGroup = impact;
            combatAccentGroup = accent;
            defensiveFeedbackGroup = defense;
            telegraphAudioGroup = telegraph;
        }

        /// <summary>Generic one-shot on a combat layer with deterministic steal rules.</summary>
        public bool Play(
            AudioCombatLayer layer,
            AudioClip clip,
            Vector3 worldPosition,
            float volume = 1f,
            float pitch = 1f)
        {
            if (clip == null)
                return false;

            volume = Mathf.Clamp01(volume) * ResolveLayerVolumeMul(layer);
            int priority = ResolveLayerPriority(layer);

            if (layer == AudioCombatLayer.MaterialImpact)
            {
                if (!TryAuthorizeMaterialImpact(volume, priority, out int replaceIndex))
                    return false;

                if (replaceIndex >= 0)
                    StopVoiceAt(replaceIndex);
            }

            AudioSource source = RentSource();
            if (source == null)
            {
                int steal = FindLowestPriorityVoiceIndex(priority, volume);
                if (steal < 0)
                    return false;
                StopVoiceAt(steal);
                source = RentSource();
                if (source == null)
                    return false;
            }

            ConfigureSource(source, layer, worldPosition, volume, pitch);
            source.clip = clip;
            source.Play();

            float duration = clip.length / Mathf.Max(0.01f, Mathf.Abs(pitch));
            if (duration <= 0.01f)
                duration = DefaultOneShotLifetimeFallback;

            _activeVoices.Add(new ActiveVoice
            {
                Source = source,
                Layer = layer,
                StartUnscaledTime = Time.unscaledTime,
                EndUnscaledTime = Time.unscaledTime + duration,
                Volume = volume,
                Priority = priority,
                CountsAsMaterialImpact = layer == AudioCombatLayer.MaterialImpact
            });

            if (layer == AudioCombatLayer.MaterialImpact)
                _materialImpactTimestamps.Add(Time.unscaledTime);

            ApplyDuckToSource(source, layer);
            return true;
        }

        public bool PlayWhoosh(AudioClip clip, Vector3 worldPosition, float volume = 0.8f) =>
            Play(AudioCombatLayer.Whoosh, clip != null ? clip : defaultWhoosh, worldPosition, volume);

        public bool PlayMaterialImpact(AudioClip clip, Vector3 worldPosition, float volume = 1f) =>
            Play(AudioCombatLayer.MaterialImpact, clip != null ? clip : defaultMaterialImpact, worldPosition, volume);

        public bool PlayCombatAccent(AudioClip clip, Vector3 worldPosition, float volume = 1f) =>
            Play(AudioCombatLayer.CombatAccent, clip != null ? clip : defaultCombatAccent, worldPosition, volume);

        public bool PlayDefensive(AudioClip clip, Vector3 worldPosition, float volume = 1f) =>
            Play(AudioCombatLayer.DefensiveFeedback, clip != null ? clip : defaultDefensive, worldPosition, volume);

        public bool PlayTelegraph(TelegraphClass telegraphClass, AudioClip clipOverride, Vector3 worldPosition)
        {
            AudioClip clip = clipOverride;
            if (clip == null)
            {
                switch (telegraphClass)
                {
                    case TelegraphClass.CinematicBossOpportunity:
                        clip = defaultCinematicTelegraph;
                        break;
                    case TelegraphClass.Unparryable:
                        clip = defaultUnparryableTelegraph;
                        break;
                    default:
                        clip = defaultParryableTelegraph;
                        break;
                }
            }

            float volume = telegraphClass == TelegraphClass.CinematicBossOpportunity ? 1f : 0.85f;
            return Play(AudioCombatLayer.TelegraphAudio, clip, worldPosition, volume);
        }

        /// <summary>§35.3 — Cinematic Parry ducks ordinary horde layers by -6 dB.</summary>
        public void NotifyCinematicParry(Vector3 worldPosition)
        {
            BeginDuck(cinematicDuckDecibels, duckReleaseSeconds);
            PlayCombatAccent(cinematicParryAccent, worldPosition, 1f);
            PlayDefensive(defaultDefensive, worldPosition, 0.9f);
        }

        /// <summary>§35.3 — Heavy Finisher may duck ordinary horde layers by -6 dB.</summary>
        public void NotifyHeavyFinisher(Vector3 worldPosition)
        {
            BeginDuck(cinematicDuckDecibels, duckReleaseSeconds);
            PlayCombatAccent(heavyFinisherAccent != null ? heavyFinisherAccent : defaultCombatAccent, worldPosition, 1f);
            PlayWhoosh(defaultWhoosh, worldPosition, 0.75f);
        }

        public void NotifyPerfectParry(Vector3 worldPosition)
        {
            PlayDefensive(defaultDefensive, worldPosition, 1f);
            PlayCombatAccent(defaultCombatAccent, worldPosition, 0.85f);
        }

        public void NotifyLightAttackWhoosh(Vector3 worldPosition) =>
            PlayWhoosh(defaultWhoosh, worldPosition, 0.7f);

        public void BeginDuck(float decibels, float durationSeconds)
        {
            _duckTargetDb = Mathf.Min(0f, decibels);
            _duckRemaining = Mathf.Max(_duckRemaining, Mathf.Max(0.01f, durationSeconds));
            _duckActive = true;
            ApplyDuckToAllActive();
        }

        public void EndDuckImmediate()
        {
            _duckActive = false;
            _duckRemaining = 0f;
            _duckTargetDb = 0f;
            ApplyDuckToAllActive();
        }

        static int ResolveLayerPriority(AudioCombatLayer layer)
        {
            // Deterministic: Telegraph > Defense > Accent > Whoosh > Impact.
            switch (layer)
            {
                case AudioCombatLayer.TelegraphAudio:
                    return 100;
                case AudioCombatLayer.DefensiveFeedback:
                    return 80;
                case AudioCombatLayer.CombatAccent:
                    return 60;
                case AudioCombatLayer.Whoosh:
                    return 40;
                case AudioCombatLayer.MaterialImpact:
                default:
                    return 20;
            }
        }

        float ResolveLayerVolumeMul(AudioCombatLayer layer)
        {
            // Dialogue-adjacent accents use dialogue bus; combat SFX use SFX bus.
            switch (layer)
            {
                case AudioCombatLayer.CombatAccent:
                case AudioCombatLayer.DefensiveFeedback:
                    return Mathf.Max(_sfxVolumeMul, _dialogueVolumeMul * 0.85f);
                default:
                    return _sfxVolumeMul;
            }
        }

        bool TryAuthorizeMaterialImpact(float incomingVolume, int incomingPriority, out int replaceIndex)
        {
            replaceIndex = -1;
            float now = Time.unscaledTime;
            PruneMaterialImpactWindow(now);

            int activeInWindow = 0;
            int quietestIndex = -1;
            float quietestVolume = float.MaxValue;

            for (int i = 0; i < _activeVoices.Count; i++)
            {
                ActiveVoice voice = _activeVoices[i];
                if (!voice.CountsAsMaterialImpact)
                    continue;
                if (now - voice.StartUnscaledTime > materialImpactWindowSeconds)
                    continue;

                activeInWindow++;
                if (voice.Volume < quietestVolume - 0.0001f ||
                    (Mathf.Approximately(voice.Volume, quietestVolume) &&
                     (quietestIndex < 0 || voice.StartUnscaledTime < _activeVoices[quietestIndex].StartUnscaledTime)))
                {
                    quietestVolume = voice.Volume;
                    quietestIndex = i;
                }
            }

            if (activeInWindow < Mathf.Max(1, maxMaterialImpactsPerWindow))
                return true;

            // §35.2 — fifth impact replaces the quietest active impact (deterministic tie → oldest).
            replaceIndex = quietestIndex;
            if (replaceIndex < 0)
                return false;

            // Prefer replacing quieter / lower-priority; if incoming is quieter and equal priority, still replace quietest.
            ActiveVoice victim = _activeVoices[replaceIndex];
            if (incomingPriority < victim.Priority && incomingVolume + 0.001f < victim.Volume)
                return false;

            return true;
        }

        int FindLowestPriorityVoiceIndex(int incomingPriority, float incomingVolume)
        {
            int best = -1;
            int bestPriority = int.MaxValue;
            float bestVolume = float.MaxValue;
            float bestStart = float.MaxValue;

            for (int i = 0; i < _activeVoices.Count; i++)
            {
                ActiveVoice voice = _activeVoices[i];
                // Never steal Telegraph for lower-priority layers.
                if (voice.Layer == AudioCombatLayer.TelegraphAudio && incomingPriority < voice.Priority)
                    continue;

                bool better =
                    voice.Priority < bestPriority ||
                    (voice.Priority == bestPriority && voice.Volume < bestVolume - 0.0001f) ||
                    (voice.Priority == bestPriority &&
                     Mathf.Approximately(voice.Volume, bestVolume) &&
                     voice.StartUnscaledTime < bestStart);

                if (!better)
                    continue;

                best = i;
                bestPriority = voice.Priority;
                bestVolume = voice.Volume;
                bestStart = voice.StartUnscaledTime;
            }

            if (best < 0)
                return -1;
            if (_activeVoices[best].Priority > incomingPriority)
                return -1;
            return best;
        }

        void StopVoiceAt(int index)
        {
            if (index < 0 || index >= _activeVoices.Count)
                return;

            ActiveVoice voice = _activeVoices[index];
            if (voice.Source != null)
            {
                voice.Source.Stop();
                voice.Source.clip = null;
                ReturnSource(voice.Source);
            }

            _activeVoices.RemoveAt(index);
        }

        void PruneFinishedVoices(float now)
        {
            for (int i = _activeVoices.Count - 1; i >= 0; i--)
            {
                ActiveVoice voice = _activeVoices[i];
                bool finished = voice.Source == null ||
                                !voice.Source.isPlaying ||
                                now >= voice.EndUnscaledTime;
                if (!finished)
                    continue;

                if (voice.Source != null)
                {
                    voice.Source.Stop();
                    voice.Source.clip = null;
                    ReturnSource(voice.Source);
                }

                _activeVoices.RemoveAt(i);
            }
        }

        void PruneMaterialImpactWindow(float now)
        {
            float window = Mathf.Max(0.01f, materialImpactWindowSeconds);
            for (int i = _materialImpactTimestamps.Count - 1; i >= 0; i--)
            {
                if (now - _materialImpactTimestamps[i] > window)
                    _materialImpactTimestamps.RemoveAt(i);
            }
        }

        void TickDuck(float unscaledDt)
        {
            if (!_duckActive)
                return;

            // Hold duck while cinematic presentation is live.
            if (CinematicActionController.Instance != null && CinematicActionController.Instance.IsPlaying)
            {
                _duckRemaining = Mathf.Max(_duckRemaining, 0.05f);
                return;
            }

            _duckRemaining -= unscaledDt;
            if (_duckRemaining > 0f)
                return;

            EndDuckImmediate();
        }

        void ApplyDuckToAllActive()
        {
            for (int i = 0; i < _activeVoices.Count; i++)
            {
                ActiveVoice voice = _activeVoices[i];
                if (voice.Source != null)
                    ApplyDuckToSource(voice.Source, voice.Layer);
            }
        }

        void ApplyDuckToSource(AudioSource source, AudioCombatLayer layer)
        {
            if (source == null)
                return;

            float baseVolume = 1f;
            for (int i = 0; i < _activeVoices.Count; i++)
            {
                if (_activeVoices[i].Source == source)
                {
                    baseVolume = _activeVoices[i].Volume;
                    break;
                }
            }

            bool duckable = layer == AudioCombatLayer.Whoosh ||
                            layer == AudioCombatLayer.MaterialImpact ||
                            layer == AudioCombatLayer.CombatAccent;

            // Telegraph + Defense remain identifiable during crowded / cinematic mixes (§35.3).
            float duckMul = (_duckActive && duckable) ? DbToLinear(_duckTargetDb) : 1f;
            source.volume = Mathf.Clamp01(baseVolume * duckMul);
        }

        static float DbToLinear(float db) => Mathf.Pow(10f, db / 20f);

        void ConfigureSource(
            AudioSource source,
            AudioCombatLayer layer,
            Vector3 worldPosition,
            float volume,
            float pitch)
        {
            source.transform.position = worldPosition;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.maxDistance = 28f;
            source.loop = false;
            source.playOnAwake = false;
            source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            source.volume = volume;
            source.outputAudioMixerGroup = ResolveMixerGroup(layer);
            source.mute = false;
            source.enabled = true;
        }

        AudioMixerGroup ResolveMixerGroup(AudioCombatLayer layer)
        {
            switch (layer)
            {
                case AudioCombatLayer.Whoosh:
                    return whooshGroup;
                case AudioCombatLayer.MaterialImpact:
                    return materialImpactGroup;
                case AudioCombatLayer.CombatAccent:
                    return combatAccentGroup;
                case AudioCombatLayer.DefensiveFeedback:
                    return defensiveFeedbackGroup;
                case AudioCombatLayer.TelegraphAudio:
                    return telegraphAudioGroup;
                default:
                    return null;
            }
        }

        void EnsureSourcePool()
        {
            if (sourceRoot == null)
            {
                GameObject root = new GameObject("AudioDirector_Sources");
                root.transform.SetParent(transform, false);
                sourceRoot = root.transform;
            }

            int target = Mathf.Max(8, sourcePoolSize);
            while (_allSources.Count < target)
            {
                GameObject go = new GameObject($"SFX_{_allSources.Count:00}");
                go.transform.SetParent(sourceRoot, false);
                AudioSource src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 1f;
                go.SetActive(false);
                _allSources.Add(src);
                _idleSources.Enqueue(src);
            }
        }

        AudioSource RentSource()
        {
            EnsureSourcePool();
            if (_idleSources.Count == 0)
                return null;

            AudioSource src = _idleSources.Dequeue();
            if (src == null)
                return RentSource();

            src.gameObject.SetActive(true);
            return src;
        }

        void ReturnSource(AudioSource source)
        {
            if (source == null)
                return;

            source.Stop();
            source.clip = null;
            source.outputAudioMixerGroup = null;
            source.gameObject.SetActive(false);
            _idleSources.Enqueue(source);
        }

        void PauseActiveSources(bool pause)
        {
            for (int i = 0; i < _activeVoices.Count; i++)
            {
                AudioSource src = _activeVoices[i].Source;
                if (src == null)
                    continue;
                if (pause && src.isPlaying)
                    src.Pause();
                else if (!pause)
                    src.UnPause();
            }
        }

        static bool IsGloballyPaused()
        {
            return TimeScaleCoordinator.Instance != null && TimeScaleCoordinator.Instance.IsGloballyPaused;
        }
    }
}

