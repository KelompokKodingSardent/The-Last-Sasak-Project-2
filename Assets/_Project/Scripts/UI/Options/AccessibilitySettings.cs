using System;
using TheLastSasak.Presentation;
using TheLastSasak.Systems.Save;
using UnityEngine;
using UnityEngine.Audio;

namespace TheLastSasak.UI.Options
{
    /// <summary>
    /// Accessibility + audio options authority (Re-make §38 / T-113).
    /// Persists via <see cref="SaveService"/> SettingsSaveData. Applies to CameraFeedback /
    /// EnemyVisualFeedback / AudioDirector / DialogueDirector without owning those systems.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AccessibilitySettings : MonoBehaviour, ISaveableSystem
    {
        public static AccessibilitySettings Instance { get; private set; }

        public static event Action OnSettingsChanged;

        [Header("§38 Defaults")]
        [SerializeField] [Range(0f, 1f)] float cameraShakeIntensity = 1f;
        [SerializeField] bool hitFlashEnabled = true;
        [SerializeField] bool reducedFlash = false;
        [SerializeField] bool subtitlesEnabled = true;
        [SerializeField] bool colorIndependentTelegraphs = true;

        [Header("Volumes")]
        [SerializeField] [Range(0f, 1f)] float masterVolume = 1f;
        [SerializeField] [Range(0f, 1f)] float sfxVolume = 1f;
        [SerializeField] [Range(0f, 1f)] float musicVolume = 1f;
        [SerializeField] [Range(0f, 1f)] float dialogueVolume = 1f;

        [Header("Optional Mixer")]
        [SerializeField] AudioMixer audioMixer;
        [SerializeField] string masterParam = "MasterVolume";
        [SerializeField] string sfxParam = "SFXVolume";
        [SerializeField] string musicParam = "MusicVolume";
        [SerializeField] string dialogueParam = "DialogueVolume";

        [Header("Consumers")]
        [SerializeField] CameraFeedbackController cameraFeedback;
        [SerializeField] AudioDirector audioDirector;
        [SerializeField] DialogueDirector dialogueDirector;

        public float CameraShakeIntensity => cameraShakeIntensity;
        public bool HitFlashEnabled => hitFlashEnabled;
        public bool ReducedFlash => reducedFlash;
        public bool SubtitlesEnabled => subtitlesEnabled;
        public bool ColorIndependentTelegraphs => colorIndependentTelegraphs;
        public float MasterVolume => masterVolume;
        public float SfxVolume => sfxVolume;
        public float MusicVolume => musicVolume;
        public float DialogueVolume => dialogueVolume;

        /// <summary>Effective flash intensity: 0 if disabled, 0.45 if reduced, else 1.</summary>
        public float EffectiveHitFlashIntensity
        {
            get
            {
                if (!hitFlashEnabled)
                    return 0f;
                return reducedFlash ? 0.45f : 1f;
            }
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            ResolveConsumers();
        }

        void Start()
        {
            SaveService.Instance?.RegisterSaveable(this);
            if (SaveService.Instance != null && SaveService.Instance.HasLoadedData)
                ReadFromSave(SaveService.Instance.CurrentSaveData);
            ApplyAll();
        }

        void OnDestroy()
        {
            SaveService.Instance?.UnregisterSaveable(this);
            if (Instance == this)
                Instance = null;
        }

        public void SetCameraShakeIntensity(float value)
        {
            cameraShakeIntensity = Mathf.Clamp01(value);
            ApplyCamera();
            NotifyChanged();
        }

        public void SetHitFlashEnabled(bool enabled)
        {
            hitFlashEnabled = enabled;
            NotifyChanged();
        }

        public void SetReducedFlash(bool enabled)
        {
            reducedFlash = enabled;
            NotifyChanged();
        }

        public void SetSubtitlesEnabled(bool enabled)
        {
            subtitlesEnabled = enabled;
            ApplySubtitles();
            NotifyChanged();
        }

        public void SetColorIndependentTelegraphs(bool enabled)
        {
            colorIndependentTelegraphs = enabled;
            NotifyChanged();
        }

        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            ApplyVolumes();
            NotifyChanged();
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            ApplyVolumes();
            NotifyChanged();
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            ApplyVolumes();
            NotifyChanged();
        }

        public void SetDialogueVolume(float value)
        {
            dialogueVolume = Mathf.Clamp01(value);
            ApplyVolumes();
            NotifyChanged();
        }

        public void ApplyAll()
        {
            ResolveConsumers();
            ApplyCamera();
            ApplyVolumes();
            ApplySubtitles();
            if (audioDirector != null)
                audioDirector.SetAccessibilityVolumes(sfxVolume * masterVolume, dialogueVolume * masterVolume);
        }

        public void PersistNow()
        {
            SaveService.Instance?.SaveGame();
        }

        public void WriteToSave(TLS_SaveData data)
        {
            if (data == null)
                return;
            data.SettingsData ??= new SettingsSaveData();
            SettingsSaveData s = data.SettingsData;
            s.MasterVolume = masterVolume;
            s.SfxVolume = sfxVolume;
            s.MusicVolume = musicVolume;
            s.DialogueVolume = dialogueVolume;
            s.CameraShakeIntensity = cameraShakeIntensity;
            s.HitFlashEnabled = hitFlashEnabled;
            s.ReducedFlash = reducedFlash;
            s.SubtitlesEnabled = subtitlesEnabled;
            s.ColorIndependentTelegraphs = colorIndependentTelegraphs;
            s.EnsureInitialized();
        }

        public void ReadFromSave(TLS_SaveData data)
        {
            if (data?.SettingsData == null)
                return;

            SettingsSaveData s = data.SettingsData;
            s.EnsureInitialized();
            masterVolume = s.MasterVolume;
            sfxVolume = s.SfxVolume;
            musicVolume = s.MusicVolume;
            dialogueVolume = s.DialogueVolume;
            cameraShakeIntensity = s.CameraShakeIntensity;
            hitFlashEnabled = s.HitFlashEnabled;
            reducedFlash = s.ReducedFlash;
            subtitlesEnabled = s.SubtitlesEnabled;
            colorIndependentTelegraphs = s.ColorIndependentTelegraphs;
            ApplyAll();
        }

        void ApplyCamera()
        {
            if (cameraFeedback == null)
                cameraFeedback = CameraFeedbackController.Instance;
            cameraFeedback?.SetShakeIntensityMultiplier(cameraShakeIntensity);
        }

        void ApplyVolumes()
        {
            AudioListener.volume = masterVolume;
            SetMixerDb(masterParam, masterVolume);
            SetMixerDb(sfxParam, sfxVolume * masterVolume);
            SetMixerDb(musicParam, musicVolume * masterVolume);
            SetMixerDb(dialogueParam, dialogueVolume * masterVolume);

            if (audioDirector == null)
                audioDirector = AudioDirector.Instance;
            audioDirector?.SetAccessibilityVolumes(sfxVolume * masterVolume, dialogueVolume * masterVolume);
        }

        void ApplySubtitles()
        {
            if (dialogueDirector == null)
                dialogueDirector = DialogueDirector.Instance;
            dialogueDirector?.SetSubtitlesEnabled(subtitlesEnabled);
        }

        void SetMixerDb(string param, float linear01)
        {
            if (audioMixer == null || string.IsNullOrEmpty(param))
                return;

            float clamped = Mathf.Clamp(linear01, 0.0001f, 1f);
            float db = linear01 <= 0.0001f ? -80f : Mathf.Log10(clamped) * 20f;
            audioMixer.SetFloat(param, db);
        }

        void ResolveConsumers()
        {
            if (cameraFeedback == null)
                cameraFeedback = CameraFeedbackController.Instance;
            if (audioDirector == null)
                audioDirector = AudioDirector.Instance;
            if (dialogueDirector == null)
                dialogueDirector = DialogueDirector.Instance;
        }

        void NotifyChanged()
        {
            OnSettingsChanged?.Invoke();
        }
    }
}
