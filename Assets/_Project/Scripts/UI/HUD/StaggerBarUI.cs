using TheLastSasak.Enemy.Combat;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// HUD Poise / Stagger bar. Prefers remake <see cref="EnemyHealthPoise"/> remaining Poise (§12.3 / T-76 / T-111);
/// falls back to legacy <see cref="StaggerComponent"/> fill-toward-break.
/// </summary>
public class StaggerBarUI : MonoBehaviour
{
    [FormerlySerializedAs("Target")]
    public StaggerComponent Target;
    public EnemyHealthPoise PoiseTarget;

    Slider slider;

    public void Bind(StaggerComponent stagger, Slider ui)
    {
        Target = stagger;
        PoiseTarget = stagger != null ? stagger.GetComponent<EnemyHealthPoise>() : null;
        slider = ui;
        ApplyImmediate();
    }

    public void Bind(EnemyHealthPoise poise, Slider ui)
    {
        PoiseTarget = poise;
        Target = poise != null ? poise.GetComponent<StaggerComponent>() : null;
        slider = ui;
        ApplyImmediate();
    }

    void Update()
    {
        ApplyImmediate();
    }

    void ApplyImmediate()
    {
        if (slider == null)
            return;

        if (PoiseTarget != null &&
            PoiseTarget.Presentation == EnemyPoisePresentation.EliteBossPoise &&
            PoiseTarget.MaxPoise > 0.01f)
        {
            if (PoiseTarget.IsDead)
            {
                slider.value = 0f;
                return;
            }

            slider.maxValue = PoiseTarget.MaxPoise;
            slider.value = PoiseTarget.CurrentPoise;
            return;
        }

        if (Target == null)
            return;

        slider.maxValue = Target.MaxStagger;
        slider.value = Target.Current;
    }
}
