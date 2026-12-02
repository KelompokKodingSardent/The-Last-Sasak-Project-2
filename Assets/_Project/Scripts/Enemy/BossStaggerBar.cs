using UnityEngine;

/// <summary>World-space stagger bar. Fills as stagger builds and empties after a break.</summary>
public class BossStaggerBar : MonoBehaviour
{
    private StaggerComponent stagger;
    private Transform fill;

    public void Bind(StaggerComponent source, Transform fillTransform)
    {
        stagger = source;
        fill = fillTransform;
    }

    private void LateUpdate()
    {
        if (stagger == null || fill == null || stagger.MaxStagger <= 0.01f)
            return;

        float ratio = Mathf.Clamp01(stagger.Current / stagger.MaxStagger);
        Vector3 scale = fill.localScale;
        scale.x = Mathf.Max(0.02f, ratio);
        fill.localScale = scale;
    }
}
