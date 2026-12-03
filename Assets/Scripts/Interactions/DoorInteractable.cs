using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class DoorInteractable : MonoBehaviour, IInteractable, IResettable
{
    [SerializeField] private float openAngle = -90f;
    [SerializeField] private float rotationSpeed = 150f;
    [SerializeField] private bool startsOpen = false;
    [SerializeField] private KeycardPickup requiredCard;

    [Header("Guards")]
    [Tooltip("Охоронці самі відчиняють ці двері, коли йдуть крізь них (завдання №20). " +
             "Двері з терміналами чи карткою охоронці не відчиняють.")]
    [SerializeField] private bool guardsCanOpen = false;

    [Header("Sounds")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField] private AudioClip lockedSound;

    private static readonly List<DoorInteractable> allDoors = new List<DoorInteractable>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        allDoors.Clear();
    }

    public static IReadOnlyList<DoorInteractable> All => allDoors;

    private Rigidbody2D rb;
    private Collider2D doorCollider;
    private readonly DoorConditions conditions = new DoorConditions();

    private Rigidbody2D rb;
    private Transform player;
    private AudioSource audioSource;
    private float closedAngle;
    private float swingAngle;
    private bool isOpen;

    public Transform HintAnchor => transform;

    public bool IsOpen => isOpen;

    // Двері дійшли до цільового положення (повністю відчинені або зачинені)
    public bool IsSettled => rb != null && Mathf.Abs(Mathf.DeltaAngle(rb.rotation, TargetAngle)) < 1f;

    // Охоронець може відчинити: двері позначені й не залежать від терміналів чи картки
    public bool CanGuardOpen => guardsCanOpen && !IsControlled && requiredCard == null;

    // Найближча до точки from точка стулки (положення дверей змінюється під час відчинення)
    public Vector2 ClosestPoint(Vector2 from)
    {
        return doorCollider != null
            ? doorCollider.ClosestPoint(from)
            : (Vector2)transform.position;
    }
    private bool IsControlled => controllers.Count > 0;
    private bool NeedsCard => requiredCard != null && !requiredCard.IsCollected;

    private bool NeedsCard => !isOpen && requiredCard != null && !requiredCard.IsCollected;
    private float TargetAngle => isOpen ? closedAngle + swingAngle : closedAngle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        doorCollider = GetComponentInChildren<Collider2D>();
        audioSource = SfxSource.Create(gameObject);
        closedAngle = rb.rotation;
        swingAngle = openAngle;
        isOpen = startsOpen;
        SnapToTarget();

        PlayerStatus status = FindAnyObjectByType<PlayerStatus>();
        if (status != null)
            player = status.transform;
    }

    private void OnEnable()
    {
        if (!allDoors.Contains(this))
            allDoors.Add(this);
    }

    private void OnDisable()
    {
        allDoors.Remove(this);
    }

    public bool CanInteract(PlayerInteraction player) => true;

    public bool IsLocked(PlayerInteraction player) => conditions.Any || NeedsCard;

    public string GetActionHint(PlayerInteraction player)
    {
        if (NeedsCard)
            return "Зачинено: потрібна картка доступу";
        if (!conditions.Any)
            return isOpen ? "Зачинити двері" : "Відчинити двері";
        if (isOpen)
            return "Відчинено";

        IDoorController unmet = conditions.FirstUnmet();
        return unmet != null ? "Зачинено: " + unmet.Requirement : "Зачинено";
    }

    public void Interact(PlayerInteraction player)
    {
        if (IsLocked(player))
            audioSource.PlayClip(lockedSound);
        else if (isOpen)
            SetOpen(false);
        else
            SetOpen(true, player.transform.position);
    }

    // відчиняємо в бік від того, хто відчиняє, щоб стулка його не штовхала
    public void SetOpen(bool open, Vector2 opener)
    {
        if (open && !isOpen)
            swingAngle = SwingAwayFrom(opener);

        SetOpen(open);
    }

    public void SetOpen(bool open)
    {
        if (isOpen == open)
            return;

        isOpen = open;
        audioSource.PlayClip(isOpen ? openSound : closeSound);
    }

    // стартовий стан беремо з умов, щоб після рестарту двері і термінали не розходились
    public void AddController(IDoorController controller, bool activeOnStart)
    {
        if (!conditions.Add(controller, activeOnStart))
            return;

        startsOpen = conditions.AllMetAtStart;
        isOpen = startsOpen;

        if (rb != null)
            SnapToTarget();
    }

    public void SetControllerActive(IDoorController controller, bool isActive)
    {
        conditions.Set(controller, isActive);

        if (conditions.AllMet && player != null)
            SetOpen(true, player.position);
        else
            SetOpen(conditions.AllMet);
    }

    public void ResetState()
    {
        conditions.Reset();
        swingAngle = openAngle;
        isOpen = startsOpen;
        SnapToTarget();
    }

    private float SwingAwayFrom(Vector2 point)
    {
        float rad = closedAngle * Mathf.Deg2Rad;
        Vector2 along = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        Vector2 toPoint = point - (Vector2)transform.position;
        float side = along.x * toPoint.y - along.y * toPoint.x;
        return side > 0f ? -Mathf.Abs(openAngle) : Mathf.Abs(openAngle);
    }

    private void SnapToTarget()
    {
        float angle = TargetAngle;
        rb.angularVelocity = 0f;
        rb.rotation = angle;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void FixedUpdate()
    {
        float angle = Mathf.MoveTowardsAngle(rb.rotation, TargetAngle, rotationSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(angle);
    }
}