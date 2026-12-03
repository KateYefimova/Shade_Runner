using UnityEngine;

// Шумна поверхня (додаткове завдання №14).
// Об'єкт із Collider2D (Is Trigger). Поки герой іде по ній і НЕ підкрадається (Shift),
// кожні noiseInterval секунд виникає шум. Підкрадання проходить тихо.
[RequireComponent(typeof(Collider2D))]
public class NoisySurface : MonoBehaviour
{
    [Header("Noise")]
    [Tooltip("У межах цієї відстані охоронці чують шум.")]
    [SerializeField] private float noiseRadius = 6f;
    [Tooltip("Як часто виникає шум, поки герой рухається по поверхні (сек).")]
    [SerializeField] private float noiseInterval = 0.6f;

    [Header("Movement")]
    [Tooltip("Мінімальна швидкість героя (юніти/с), щоб рух вважався кроками. " +
             "Відсікає інерцію після відпускання клавіш. Має бути нижче sneakSpeed героя (2.5).")]
    [SerializeField] private float minNoisySpeed = 2f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    private float nextNoiseTime;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.isTrigger = true;
    }

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();

        if (!col.isTrigger)
        {
            Debug.LogWarning("NoisySurface: колайдер не Is Trigger, виправляю.", this);
            col.isTrigger = true;
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!GameManager.IsGameplayActive)
            return;

        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player == null)
            return;

        float speed = player.Velocity.magnitude;

        if (debugLogs)
            Debug.Log($"NoisySurface: швидкість {speed:F2}, підкрадання: {player.IsSneaking}.", this);

        // Підкрадання (Shift) = тихо
        if (player.IsSneaking)
            return;

        if (speed < minNoisySpeed)
            return;

        if (Time.time < nextNoiseTime)
            return;

        nextNoiseTime = Time.time + noiseInterval;
        NoiseSystem.Emit(player.transform.position, noiseRadius);
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.6f);
        Gizmos.DrawWireSphere(col.bounds.center, noiseRadius);
    }
}