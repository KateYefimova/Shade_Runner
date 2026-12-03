using UnityEngine;
using UnityEngine.InputSystem;

// Оглушення охоронця (додаткове завдання №17). Вішається на героя.
// Клавіша stunKey: герой, що непомітно підійшов ззаду, одним прийомом оглушує охоронця.
// Коли оглушення можливе, охоронця підсвічує кільце. Оглушений охоронець стоїть,
// нічого не бачить і не вбиває дотиком, потім повертається до маршруту.
public class GuardStunner : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private Key stunKey = Key.F;

    [Header("Stun")]
    [Tooltip("Максимальна відстань до охоронця (центр до центра).")]
    [SerializeField] private float stunRange = 2f;
    [Tooltip("Ширина заднього сектора охоронця, у градусах. 120 = герой має бути в межах ±60° від напрямку за спиною.")]
    [SerializeField, Range(30f, 180f)] private float behindArc = 120f;
    [Tooltip("На скільки секунд оглушується охоронець.")]
    [SerializeField] private float stunDuration = 4f;

    [Header("Debug")]
    [Tooltip("Пише в консоль готовність, натискання й причини відмови.")]
    [SerializeField] private bool debugLogs = true;

    private const float RefreshInterval = 2f;

    private GuardChase[] guards = new GuardChase[0];
    private float nextRefreshTime;
    private GuardChase highlighted;

    private void Awake()
    {
        if (debugLogs)
            Debug.Log($"GuardStunner: готовий на '{name}', клавіша {stunKey}, радіус {stunRange:F1}.", this);
    }

    private void OnDisable()
    {
        SetHighlight(null);
    }

    private void Update()
    {
        if (!GameManager.IsGameplayActive)
        {
            SetHighlight(null);
            return;
        }

        RefreshGuards();

        // Кого можна оглушити просто зараз: його ж і підсвічуємо
        GuardChase target = FindTarget(false);
        SetHighlight(target);

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard[stunKey].wasPressedThisFrame)
            return;

        if (debugLogs)
            Debug.Log($"GuardStunner: натиснуто {stunKey}.", this);

        if (target == null)
        {
            // Повторний пошук із логами причин відмови
            FindTarget(true);
            Log("немає охоронця, якого можна оглушити (потрібно підійти ззаду непомітно).");
            return;
        }

        if (target.TryStun(stunDuration))
        {
            SetHighlight(null);
            Log($"оглушено '{target.name}' на {stunDuration:F1} с.");
        }
        else
        {
            Log($"'{target.name}': TryStun повернув false.");
        }
    }

    private void RefreshGuards()
    {
        if (Time.time < nextRefreshTime && guards.Length > 0)
            return;

        nextRefreshTime = Time.time + RefreshInterval;
        guards = FindObjectsByType<GuardChase>(FindObjectsSortMode.None);
    }

    // Найближчий охоронець, якого герой може оглушити зараз (або null)
    private GuardChase FindTarget(bool logReasons)
    {
        Vector2 playerPosition = transform.position;

        GuardChase best = null;
        float bestDistance = float.MaxValue;

        foreach (GuardChase guard in guards)
        {
            if (guard == null)
                continue;

            Vector2 guardPosition = guard.Position;
            float distance = Vector2.Distance(playerPosition, guardPosition);

            if (!guard.CanBeStunned)
            {
                if (logReasons)
                    Log($"'{guard.name}': не можна оглушити (стан {guard.CurrentStateName}).");
                continue;
            }

            if (distance > stunRange)
            {
                if (logReasons)
                    Log($"'{guard.name}': задалеко ({distance:F2} > {stunRange:F2}).");
                continue;
            }

            if (distance >= bestDistance)
                continue;

            if (!IsBehind(guard, playerPosition, guardPosition, distance, out float angle))
            {
                if (logReasons)
                    Log($"'{guard.name}': герой не ззаду (кут {angle:F0}°, потрібно від {180f - behindArc / 2f:F0}°).");
                continue;
            }

            // Стіна між героєм і охоронцем: прийом неможливий
            if (Physics2D.Linecast(playerPosition, guardPosition, guard.ObstacleLayer).collider != null)
            {
                if (logReasons)
                    Log($"'{guard.name}': між вами перешкода.");
                continue;
            }

            best = guard;
            bestDistance = distance;
        }

        return best;
    }

    private bool IsBehind(GuardChase guard, Vector2 playerPosition, Vector2 guardPosition, float distance, out float angle)
    {
        angle = 180f;

        Vector2 facing = guard.FacingDirection;

        if (facing.sqrMagnitude < 0.001f || distance < 0.0001f)
            return true;

        Vector2 guardToPlayer = (playerPosition - guardPosition) / distance;
        angle = Vector2.Angle(facing, guardToPlayer);

        // Позаду: кут між напрямком охоронця і напрямком до героя близький до 180°
        return angle >= 180f - behindArc / 2f;
    }

    private void SetHighlight(GuardChase target)
    {
        if (highlighted == target)
            return;

        if (highlighted != null)
            highlighted.SetStunHint(false);

        highlighted = target;

        if (highlighted != null)
            highlighted.SetStunHint(true);
    }

    private void Log(string message)
    {
        if (debugLogs)
            Debug.Log("GuardStunner: " + message, this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.6f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, stunRange);
    }
}