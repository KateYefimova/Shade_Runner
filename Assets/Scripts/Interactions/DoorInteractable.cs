using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class DoorInteractable : MonoBehaviour, IInteractable, IResettable
{
    [SerializeField] private float openAngle = -90f;
    [SerializeField] private float rotationSpeed = 150f;
    [SerializeField] private bool startsOpen = false;
    [SerializeField] private KeycardPickup requiredCard;

    [Header("Sounds")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField] private AudioClip lockedSound;

    private Rigidbody2D rb;
    private Transform player;
    private AudioSource audioSource;
    private float closedAngle;
    private bool isOpen;
    private float swingAngle;

    private readonly List<IDoorController> controllers = new List<IDoorController>();
    private readonly HashSet<IDoorController> active = new HashSet<IDoorController>();
    private readonly HashSet<IDoorController> activeAtStart = new HashSet<IDoorController>();

    public Transform HintAnchor => transform;
    private bool IsControlled => controllers.Count > 0;
    private bool NeedsCard => requiredCard != null && !requiredCard.IsCollected;

    private float TargetAngle => isOpen ? closedAngle + swingAngle : closedAngle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = SfxSource.Create(gameObject);
        closedAngle = rb.rotation;
        swingAngle = openAngle;
        isOpen = startsOpen;
        SnapToTarget();

        PlayerStatus status = FindAnyObjectByType<PlayerStatus>();
        if (status != null)
            player = status.transform;
    }

    public bool CanInteract(PlayerInteraction player) => true;

    public bool IsLocked(PlayerInteraction player) => IsControlled || NeedsCard;

    public string GetActionHint(PlayerInteraction player)
    {
        if (NeedsCard && !isOpen)
            return "Зачинено: потрібна картка доступу";

        if (!IsControlled)
            return isOpen ? "Зачинити двері" : "Відчинити двері";

        if (isOpen)
            return "Відчинено";

        foreach (IDoorController controller in controllers)
            if (!active.Contains(controller))
                return "Зачинено: " + controller.Requirement;

        return "Зачинено";
    }

    public void Interact(PlayerInteraction player)
    {
        if (IsControlled || (NeedsCard && !isOpen))
        {
            Play(lockedSound);
            return;
        }

        if (isOpen)
            SetOpen(false);
        else
            SetOpen(true, player.transform.position);
    }

    // відчиняємо в бік від того, хто відчиняє, щоб стулка його не штовхала
    public void SetOpen(bool open, Vector2 opener)
    {
        if (open && !isOpen)
        {
            float rad = closedAngle * Mathf.Deg2Rad;
            Vector2 along = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Vector2 toOpener = opener - (Vector2)transform.position;
            float side = along.x * toOpener.y - along.y * toOpener.x;
            swingAngle = side > 0f ? -Mathf.Abs(openAngle) : Mathf.Abs(openAngle);
        }

        SetOpen(open);
    }

    // стартовий стан беремо з умов, щоб після рестарту двері і термінали не розходились
    public void AddController(IDoorController controller, bool activeOnStart)
    {
        if (controllers.Contains(controller))
            return;

        controllers.Add(controller);
        if (activeOnStart)
        {
            active.Add(controller);
            activeAtStart.Add(controller);
        }

        startsOpen = activeAtStart.Count == controllers.Count;
        isOpen = startsOpen;

        if (rb != null)
            SnapToTarget();
    }

    public void SetControllerActive(IDoorController controller, bool isActive)
    {
        if (isActive)
            active.Add(controller);
        else
            active.Remove(controller);

        bool open = active.Count == controllers.Count;
        if (open && player != null)
            SetOpen(true, player.position);
        else
            SetOpen(open);
    }

    public void SetOpen(bool open)
    {
        if (isOpen == open)
            return;

        isOpen = open;
        Play(isOpen ? openSound : closeSound);
    }

    private void Play(AudioClip clip)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip);
    }

    public void ResetState()
    {
        active.Clear();
        active.UnionWith(activeAtStart);
        swingAngle = openAngle;
        isOpen = startsOpen;
        SnapToTarget();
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
        float newAngle = Mathf.MoveTowardsAngle(
            rb.rotation,
            TargetAngle,
            rotationSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(newAngle);
    }
}
