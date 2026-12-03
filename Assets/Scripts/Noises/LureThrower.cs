using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Кидання приманки (додаткове завдання №15).
// Вішається на героя. Права кнопка миші кидає приманку в точку курсора.
// Приманка падає, створює шум (NoiseSystem), охоронець поблизу іде перевірити місце.
public class LureThrower : MonoBehaviour, IResettable
{
    [Header("Throw")]
    [Tooltip("Скільки приманок на спробу. Повтор відновлює кількість.")]
    [SerializeField] private int maxLures = 3;
    [SerializeField] private float maxThrowDistance = 7f;
    [Tooltip("Швидкість польоту приманки (юніти/с).")]
    [SerializeField] private float throwSpeed = 12f;
    [SerializeField] private float cooldown = 0.5f;
    [Tooltip("Шари стін/перешкод: приманка падає перед ними (той самий шар, що в GuardVision).")]
    [SerializeField] private LayerMask obstacleLayer;

    [Header("Noise")]
    [SerializeField] private float noiseRadius = 7f;

    [Header("Aim")]
    [Tooltip("Якщо порожньо - Camera.main.")]
    [SerializeField] private Camera aimCamera;

    [Header("UI (тимчасово, доки немає лічильника на Canvas)")]
    [SerializeField] private bool showDebugCounter = true;

    private int luresLeft;
    private float nextThrowTime;

    public int LuresLeft => luresLeft;
    public int MaxLures => maxLures;

    private void Awake()
    {
        luresLeft = maxLures;

        if (aimCamera == null)
            aimCamera = Camera.main;
    }

    private void Update()
    {
        if (!GameManager.IsGameplayActive)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.rightButton.wasPressedThisFrame)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        TryThrow(mouse.position.ReadValue());
    }

    private void TryThrow(Vector2 screenPosition)
    {
        if (luresLeft <= 0 || Time.time < nextThrowTime)
            return;

        if (aimCamera == null)
            aimCamera = Camera.main;

        if (aimCamera == null)
            return;

        Vector3 world = aimCamera.ScreenToWorldPoint(new Vector3(
            screenPosition.x,
            screenPosition.y,
            Mathf.Abs(aimCamera.transform.position.z)));

        Vector2 origin = transform.position;
        Vector2 target = world;
        Vector2 toTarget = target - origin;
        float distance = toTarget.magnitude;

        if (distance < 0.5f)
            return;

        Vector2 direction = toTarget / distance;

        if (distance > maxThrowDistance)
        {
            distance = maxThrowDistance;
            target = origin + direction * distance;
        }

        // Стіна на шляху: приманка падає перед нею
        RaycastHit2D hit = Physics2D.Raycast(origin, direction, distance, obstacleLayer);
        if (hit.collider != null)
            target = hit.point - direction * 0.2f;

        if (Vector2.Distance(origin, target) < 0.3f)
            return;

        luresLeft--;
        nextThrowTime = Time.time + cooldown;

        ThrownLure.Launch(origin, target, throwSpeed, noiseRadius);
    }

    public void ResetState()
    {
        luresLeft = maxLures;
        nextThrowTime = 0f;
    }

    private void OnGUI()
    {
        if (!showDebugCounter)
            return;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;

        GUI.Label(
            new Rect(20f, Screen.height - 44f, 320f, 32f),
            "Приманки (ПКМ): " + luresLeft + "/" + maxLures,
            style);
    }
}