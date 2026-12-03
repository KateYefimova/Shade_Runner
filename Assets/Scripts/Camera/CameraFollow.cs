using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("Межі камери")]
    [SerializeField] private float minX;
    [SerializeField] private float maxX;
    [SerializeField] private float minY;
    [SerializeField] private float maxY;

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 wanted = target.position + offset;
        Vector3 bounded = new Vector3(
            Mathf.Clamp(wanted.x, minX, maxX),
            Mathf.Clamp(wanted.y, minY, maxY),
            offset.z);

        transform.position = Vector3.Lerp(transform.position, bounded, smoothSpeed * Time.deltaTime);
    }
}
