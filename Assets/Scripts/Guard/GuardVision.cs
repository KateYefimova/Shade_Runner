using UnityEngine;

[RequireComponent(typeof(GuardAI))]
public class GuardVision : MonoBehaviour, IResettable
{
    [Header("Player Detection")]
    [Tooltip("Якщо порожньо - знайдеться об'єкт з PlayerStatus або тегом Player")]
    [SerializeField] private Transform playerTarget;

    [Header("Vision Settings")]
    [SerializeField] private float viewDistance = 5f;
    [SerializeField] private float viewAngle = 90f;
    [Tooltip("Скільки секунд guard вважає героя виявленим після того, як той зник із поля зору (проти мерехтіння на краю конуса).")]
    [SerializeField] private float loseSightDelay = 0.3f;

    [Header("Alert")]
    [Tooltip("Скільки секунд у світлі до Game Over")]
    [SerializeField] private float timeToEscape = 5f;
    [Tooltip("Скільки секунд таймера відновлюється за секунду поза світлом")]
    [SerializeField] private float recoverSpeed = 1f;

    [Header("Obstacles")]
    [SerializeField] private LayerMask obstacleLayer;

    private GuardAI guardAI;
    private PlayerStatus playerStatus;
    private bool playerDetected = false;
    private float alertTimeLeft;
    private float lostSightTimer;
    private bool detectionEnabled = true;

    public bool DetectionEnabled => detectionEnabled;
    public bool IsPlayerDetected => playerDetected;
    public Transform PlayerTarget => playerTarget;
    public Vector2 LastSeenPosition { get; private set; }

    public float ViewDistance => viewDistance;
    public float ViewAngle => viewAngle;
    public LayerMask ObstacleLayer => obstacleLayer;

    public float TimeToEscape => timeToEscape;
    public float AlertTimeLeft => alertTimeLeft;

    private void Awake()
    {
        guardAI = GetComponent<GuardAI>();
        alertTimeLeft = timeToEscape;

        if (playerTarget == null)
        {
            PlayerStatus found = FindFirstObjectByType<PlayerStatus>();

            if (found != null)
            {
                playerTarget = found.transform;
            }
            else
            {
                GameObject tagged = GameObject.FindWithTag("Player");
                if (tagged != null) playerTarget = tagged.transform;
            }
        }

        if (playerTarget != null)
            playerStatus = playerTarget.GetComponent<PlayerStatus>();

        if (playerTarget == null)
            Debug.LogWarning("GuardVision: гравця не знайдено (поле Player Target)!", this);
    }

    private void Update()
    {
        // Пауза, перемога, поразка: виявлення, тривога й остання позиція заморожені.
        if (!GameManager.IsGameplayActive)
            return;

        if (playerTarget == null)
            return;

        if (playerStatus != null && (playerStatus.IsCaught || playerStatus.HasWon))
            return;

        // Оглушений охоронець нікого не бачить: тривога лише спадає.
        if (!detectionEnabled)
        {
            alertTimeLeft = Mathf.Min(
                timeToEscape,
                alertTimeLeft + recoverSpeed * Time.deltaTime);
            return;
        }

        bool seen = CanSeePlayer();

        if (seen)
        {
            lostSightTimer = loseSightDelay;
            LastSeenPosition = playerTarget.position;
        }
        else if (lostSightTimer > 0f)
        {
            lostSightTimer -= Time.deltaTime;
        }

        // Стан виявлення тримається ще loseSightDelay після втрати видимості.
        // LastSeenPosition оновлюється лише при реальній видимості (прихований рух її не змінює).
        SetDetection(seen || lostSightTimer > 0f);

        if (seen)
        {
            alertTimeLeft -= Time.deltaTime;

            if (alertTimeLeft <= 0f)
            {
                alertTimeLeft = 0f;

                if (playerStatus != null)
                    playerStatus.Caught();
                else
                    Debug.LogWarning("На гравці немає PlayerStatus - Game Over не спрацює!", this);
            }
        }
        else
        {
            alertTimeLeft = Mathf.Min(
                timeToEscape,
                alertTimeLeft + recoverSpeed * Time.deltaTime);
        }
    }

    // false: виявлення вимкнене (оглушення). Стан виявлення скидається одразу.
    public void SetDetectionEnabled(bool value)
    {
        detectionEnabled = value;

        if (!value)
        {
            playerDetected = false;
            lostSightTimer = 0f;
        }
    }

    private bool CanSeePlayer()
    {
        if (playerStatus != null && playerStatus.IsInShadow)
            return false;

        Vector2 origin = transform.position;
        Vector2 toPlayer = (Vector2)playerTarget.position - origin;
        float distance = toPlayer.magnitude;

        if (distance > viewDistance)
            return false;

        Vector2 directionToPlayer = toPlayer / Mathf.Max(distance, 0.0001f);

        float angle = Vector2.Angle(
            guardAI.FacingDirection,
            directionToPlayer
        );
        if (angle > viewAngle / 2f)
            return false;

        RaycastHit2D hit = Physics2D.Raycast(
            origin, directionToPlayer, distance, obstacleLayer);

        return hit.collider == null;
    }

    private void SetDetection(bool detected)
    {
        if (playerDetected == detected)
            return;

        playerDetected = detected;
        Debug.Log(detected ? "Guard detected the player!" : "Guard lost sight of the player.");
    }

    private void OnDrawGizmosSelected()
    {
        GuardAI ai = GetComponent<GuardAI>();
        if (ai == null) return;

        Vector2 facing = ai.FacingDirection;
        if (facing.sqrMagnitude < 0.001f) return;

        float halfAngle = viewAngle / 2f;

        Vector2 left = Quaternion.Euler(0, 0, halfAngle) * facing;
        Vector2 right = Quaternion.Euler(0, 0, -halfAngle) * facing;

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, left * viewDistance);
        Gizmos.DrawRay(transform.position, right * viewDistance);
        Gizmos.DrawRay(transform.position, facing * viewDistance);
    }

    public void ResetState()
    {
        alertTimeLeft = timeToEscape;
        playerDetected = false;
        lostSightTimer = 0f;
        detectionEnabled = true;
        LastSeenPosition = Vector2.zero;

        Debug.Log("GuardVision: стан успішно скинуто.");
    }
}