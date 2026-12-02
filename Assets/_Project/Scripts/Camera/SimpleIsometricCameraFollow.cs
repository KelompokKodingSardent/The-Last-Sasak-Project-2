using UnityEngine;

/// <summary>Lightweight isometric camera follow for level/sandbox scenes.</summary>
public class SimpleIsometricCameraFollow : MonoBehaviour
{
    public Transform target;
    public float pitch = 50f;
    public float yaw = 45f;
    public float distance = 16f;
    public float smooth = 8f;
    public Vector3 lookAtOffset = new Vector3(0f, 1.1f, 0f);

    private void LateUpdate()
    {
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        if (target == null || Camera.main == null)
            return;

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = target.position + lookAtOffset + rotation * new Vector3(0f, 0f, -distance);
        float t = 1f - Mathf.Exp(-smooth * Time.deltaTime);
        Camera.main.transform.position = Vector3.Lerp(Camera.main.transform.position, desired, t);
        Camera.main.transform.rotation = rotation;
    }
}
