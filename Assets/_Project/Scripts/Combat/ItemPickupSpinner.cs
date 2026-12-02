using UnityEngine;

namespace TheLastSasak.Combat
{
    /// <summary>Presentation-only spin/bob for ItemPickup Visual child.</summary>
    public class ItemPickupSpinner : MonoBehaviour
    {
        public float spinSpeed = 90f;
        public float bobAmplitude = 0.15f;
        public float bobSpeed = 2f;
        Vector3 _origin;

        void Awake() => _origin = transform.localPosition;

        void Update()
        {
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            transform.localPosition = _origin + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobAmplitude);
        }
    }
}
