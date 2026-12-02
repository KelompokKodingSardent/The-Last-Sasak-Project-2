using UnityEngine;

public class EndlessPickup : MonoBehaviour
{
    public enum Kind
    {
        Souls,
        Experience
    }

    public Kind kind = Kind.Souls;
    public int amount = 1;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null || !other.CompareTag("Player"))
            return;

        EndlessWaveDirector director = EndlessWaveDirector.Instance;
        if (director != null)
            director.Collect(kind, amount);

        Destroy(gameObject);
    }
}
