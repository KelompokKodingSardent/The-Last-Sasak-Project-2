using TheLastSasak.Enemy.Combat;
using UnityEngine;

/// <summary>
/// World-space Elite/Boss Poise bar (§12.3 / T-76). Shows remaining Poise (full = healthy guard).
/// Falls back to legacy <see cref="StaggerComponent"/> fill-toward-break when Poise authority is absent.
/// </summary>
public class BossStaggerBar : MonoBehaviour
{
    private EnemyHealthPoise poise;
    private StaggerComponent stagger;
    private Transform fill;

    void Awake()
    {
        if (poise == null)
            poise = GetComponent<EnemyHealthPoise>();
        if (stagger == null)
            stagger = GetComponent<StaggerComponent>();
    }

    public void Bind(EnemyHealthPoise source, Transform fillTransform)
    {
        poise = source;
        stagger = null;
        fill = fillTransform;
    }

    public void Bind(StaggerComponent source, Transform fillTransform)
    {
        stagger = source;
        poise = source != null ? source.GetComponent<EnemyHealthPoise>() : null;
        fill = fillTransform;
    }

    private void LateUpdate()
    {
        if (fill == null)
            return;

        float ratio;
        if (poise != null && poise.Presentation == EnemyPoisePresentation.EliteBossPoise && poise.MaxPoise > 0.01f)
        {
            if (!poise.ShowsPoiseBar || poise.IsDead)
            {
                fill.localScale = new Vector3(0.02f, fill.localScale.y, fill.localScale.z);
                return;
            }

            // Remaining Poise — bar empties as Poise is damaged.
            ratio = poise.PoiseNormalized;
        }
        else if (stagger != null && stagger.MaxStagger > 0.01f)
        {
            // Legacy: fill toward break.
            ratio = Mathf.Clamp01(stagger.Current / stagger.MaxStagger);
        }
        else
        {
            return;
        }

        Vector3 scale = fill.localScale;
        scale.x = Mathf.Max(0.02f, ratio);
        fill.localScale = scale;
    }
}
