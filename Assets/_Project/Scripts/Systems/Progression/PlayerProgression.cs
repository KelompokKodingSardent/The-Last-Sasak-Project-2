using UnityEngine;
using TheLastSasak.Player.Stats;

/// <summary>
/// Applies per-level run bonuses when <see cref="ExperienceSystem"/> levels up (T-90).
/// </summary>
public class PlayerProgression : MonoBehaviour
{
    public float HealthPerLevel = 8f;

    private Health _health;
    private PlayerStatController _statController;
    private int _appliedLevel = 1;

    private void Awake()
    {
        _health = GetComponent<Health>();
        _statController = GetComponent<PlayerStatController>();
    }

    private void OnEnable()
    {
        GameEvents.OnExperienceChanged += HandleExperienceChanged;
        ExperienceSystem.OnLevelUp += HandleLevelUp;
    }

    private void OnDisable()
    {
        GameEvents.OnExperienceChanged -= HandleExperienceChanged;
        ExperienceSystem.OnLevelUp -= HandleLevelUp;
    }

    private void Start()
    {
        if (ExperienceSystem.Instance != null)
        {
            HandleExperienceChanged(ExperienceSystem.Instance.CurrentExp, ExperienceSystem.Instance.Level);
        }
    }

    private void HandleLevelUp(int newLevel)
    {
        ApplyLevel(newLevel);
    }

    private void HandleExperienceChanged(int exp, int level)
    {
        ApplyLevel(level);
    }

    private void ApplyLevel(int level)
    {
        int clampedLevel = Mathf.Max(1, level);

        // Reset bonus when a new run restarts at level 1.
        if (clampedLevel < _appliedLevel)
        {
            _appliedLevel = clampedLevel;
            float resetBonus = HealthPerLevel * (_appliedLevel - 1);
            if (_statController != null)
                _statController.SetRunLevelHealthBonus(resetBonus);
            return;
        }

        if (clampedLevel == _appliedLevel)
            return;

        int levelDiff = clampedLevel - _appliedLevel;
        _appliedLevel = clampedLevel;
        float totalLevelBonus = HealthPerLevel * (_appliedLevel - 1);

        if (_statController != null)
            _statController.SetRunLevelHealthBonus(totalLevelBonus);
        else if (_health != null)
            _health.SetMaxHealth(_health.MaxHealth + (HealthPerLevel * levelDiff), healDifference: false);
    }
}
