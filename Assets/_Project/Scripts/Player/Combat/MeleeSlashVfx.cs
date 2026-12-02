using System.Collections;
using UnityEngine;

/// <summary>Sword trail during the Keris combo and a muzzle flash for the bow.</summary>
public class MeleeSlashVfx : MonoBehaviour
{
    [SerializeField] private TrailRenderer slashTrail;
    [SerializeField] private GameObject muzzlePrefab;

    private Coroutine trailRoutine;

    public void BeginSlash(int comboStep)
    {
        if (slashTrail == null)
            return;

        slashTrail.emitting = true;
        slashTrail.time = comboStep >= 3 ? 0.18f : 0.1f;
        if (trailRoutine != null)
            StopCoroutine(trailRoutine);
        trailRoutine = StartCoroutine(StopTrail(0.16f));
    }

    public void PlayMuzzle(Vector3 position, Vector3 direction)
    {
        if (muzzlePrefab == null)
            return;

        Quaternion rotation = direction.sqrMagnitude > 0.01f
            ? Quaternion.LookRotation(direction)
            : Quaternion.identity;
        GameObject fx = Instantiate(muzzlePrefab, position, rotation);
        Destroy(fx, 1.2f);
    }

    private IEnumerator StopTrail(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (slashTrail != null)
            slashTrail.emitting = false;
        trailRoutine = null;
    }
}
