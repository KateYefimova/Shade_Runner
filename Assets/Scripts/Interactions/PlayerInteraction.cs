using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerInteraction : MonoBehaviour, IInteractionHintSource
{
    private const string InteractKeyLabel = "[E] ";
    private const float LineOfSightSkin = 0.05f;

    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 1.5f;
    [SerializeField] private LayerMask interactableLayers = ~0;
    [Tooltip("Стіни, крізь які не можна взаємодіяти (якщо пусто - rooms)")]
    [SerializeField] private LayerMask blockingLayers;

    [Header("Highlight")]
    [SerializeField] private Color highlightColor = new Color(1f, 1f, 0.5f, 1f);

    private Rigidbody2D playerRb;
    private PlayerMovement movement;
    private PlayerStatus status;
    private DraggableBox heldBox;
    private HidingSpot hidingSpot;
    private Vector2 positionBeforeHiding;
    private Renderer[] renderers;
    private Collider2D[] colliders;

    private readonly Collider2D[] hitBuffer = new Collider2D[16];
    private readonly RaycastHit2D[] losBuffer = new RaycastHit2D[8];
    private ContactFilter2D interactFilter;
    private ContactFilter2D blockFilter;

    private IInteractable currentTarget;
    private SpriteRenderer highlighted;
    private Color originalColor;

    public bool IsHoldingBox => heldBox != null;
    public bool IsHiding => hidingSpot != null;
    public bool IsCrawling => crawl != null;

    private Coroutine crawl;

    public string CurrentHint
    {
        get
        {
            if (hidingSpot != null)
                return GameManager.IsGameplayActive ? InteractKeyLabel + "Вийти зі схованки" : string.Empty;
            if (!movement.InputEnabled) return string.Empty;
            if (heldBox != null) return InteractKeyLabel + "Відпустити контейнер";
            if (currentTarget == null) return string.Empty;

            string hint = currentTarget.GetActionHint(this);
            return currentTarget.IsLocked(this) ? hint : InteractKeyLabel + hint;
        }
    }

    public Transform CurrentHintTarget
    {
        get
        {
            if (hidingSpot != null) return GameManager.IsGameplayActive ? hidingSpot.HintAnchor : null;
            if (!movement.InputEnabled) return null;
            if (heldBox != null) return heldBox.transform;
            return currentTarget?.HintAnchor;
        }
    }

    private void Awake()
    {
        playerRb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();
        status = GetComponent<PlayerStatus>();
        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider2D>();

        if (blockingLayers.value == 0)
            blockingLayers = LayerMask.GetMask("rooms");

        interactFilter = new ContactFilter2D();
        interactFilter.SetLayerMask(interactableLayers);
        interactFilter.useTriggers = true;

        blockFilter = new ContactFilter2D();
        blockFilter.SetLayerMask(blockingLayers);
        blockFilter.useTriggers = false;
    }

    private void Update()
    {
        if (heldBox != null && !heldBox.IsGrabbed)
            ReleaseHeld();

        bool ePressed = Keyboard.current != null &&
                        Keyboard.current.eKey.wasPressedThisFrame;

        if (hidingSpot != null)
        {
            if (ePressed && GameManager.IsGameplayActive)
                LeaveHiding();
            return;
        }

        if (!movement.InputEnabled)
        {
            currentTarget = null;
            ClearHighlight();
            return;
        }

        if (heldBox != null)
        {
            currentTarget = null;
            ClearHighlight();
            if (ePressed)
                ReleaseHeld();
            return;
        }

        FindNearestTarget();
        UpdateHighlight();

        if (ePressed && currentTarget != null)
            currentTarget.Interact(this);
    }

    public void StartHolding(DraggableBox box)
    {
        if (box == null || heldBox != null)
            return;

        box.Grab(playerRb);
        heldBox = box;
        movement.SetHoldingBox(true);
    }

    public void ReleaseHeld()
    {
        if (heldBox != null)
        {
            heldBox.Release();
            heldBox = null;
        }
        movement.SetHoldingBox(false);
    }

    public void EnterHiding(HidingSpot spot)
    {
        if (spot == null || hidingSpot != null || heldBox != null)
            return;

        hidingSpot = spot;
        positionBeforeHiding = playerRb.position;
        currentTarget = null;
        ClearHighlight();

        movement.ResetMotion();
        movement.InputEnabled = false;
        SetBodyVisible(false);
        MoveTo(spot.transform.position);
        status.SetHidden(true);
        spot.SetOccupied(true, true);
    }

    public void LeaveHiding(bool playSound = true)
    {
        if (hidingSpot == null)
            return;

        MoveTo(positionBeforeHiding);
        SetBodyVisible(true);
        movement.InputEnabled = true;
        status.SetHidden(false);
        hidingSpot.SetOccupied(false, playSound);
        hidingSpot = null;
    }

    // поки гравець у вентиляції, його не видно і він не керується
    public void CrawlTo(Vector2 exit, float duration)
    {
        if (crawl != null || hidingSpot != null || heldBox != null)
            return;

        crawl = StartCoroutine(Crawl(exit, duration));
    }

    private IEnumerator Crawl(Vector2 exit, float duration)
    {
        currentTarget = null;
        ClearHighlight();
        movement.ResetMotion();
        movement.InputEnabled = false;
        SetBodyVisible(false);
        status.SetHidden(true);

        yield return new WaitForSeconds(duration);

        MoveTo(exit);
        StopCrawl();
    }

    public void StopCrawl()
    {
        if (crawl == null)
            return;

        StopCoroutine(crawl);
        crawl = null;
        SetBodyVisible(true);
        movement.InputEnabled = true;
        status.SetHidden(false);
    }

    private void MoveTo(Vector2 position)
    {
        playerRb.position = position;
        playerRb.linearVelocity = Vector2.zero;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    private void SetBodyVisible(bool visible)
    {
        foreach (Renderer r in renderers)
            r.enabled = visible;
        foreach (Collider2D c in colliders)
            c.enabled = visible;
    }

    private void FindNearestTarget()
    {
        currentTarget = null;

        int count = Physics2D.OverlapCircle(
            transform.position, interactionDistance, interactFilter, hitBuffer);

        float minDistance = float.MaxValue;
        Vector2 pos = transform.position;

        for (int i = 0; i < count; i++)
        {
            Collider2D col = hitBuffer[i];
            IInteractable interactable = col.GetComponentInParent<IInteractable>();

            if (interactable == null || !interactable.CanInteract(this))
                continue;

            Vector2 closest = col.ClosestPoint(pos);
            float distance = Vector2.Distance(pos, closest);

            if (distance >= minDistance)
                continue;

            if (!HasLineOfSight(pos, col, closest, interactable))
                continue;

            minDistance = distance;
            currentTarget = interactable;
        }
    }

    private bool HasLineOfSight(Vector2 from, Collider2D col, Vector2 closest, IInteractable target)
    {
        return IsPathClear(from, closest, target) ||
               IsPathClear(from, col.bounds.center, target);
    }

    private bool IsPathClear(Vector2 from, Vector2 to, IInteractable target)
    {
        Vector2 delta = to - from;
        float length = delta.magnitude - LineOfSightSkin;
        if (length <= 0f)
            return true;

        int hits = Physics2D.Raycast(from, delta.normalized, blockFilter, losBuffer, length);
        for (int i = 0; i < hits; i++)
        {
            Collider2D hit = losBuffer[i].collider;
            if (hit.attachedRigidbody == playerRb)
                continue;
            if (hit.GetComponentInParent<IInteractable>() == target)
                continue;
            return false;
        }
        return true;
    }

    private void UpdateHighlight()
    {
        SpriteRenderer sr = currentTarget != null
            ? currentTarget.HintAnchor.GetComponentInChildren<SpriteRenderer>()
            : null;

        if (sr == highlighted)
            return;

        ClearHighlight();

        if (sr != null)
        {
            highlighted = sr;
            originalColor = sr.color;
            sr.color = highlightColor;
        }
    }

    private void ClearHighlight()
    {
        if (highlighted != null)
            highlighted.color = originalColor;

        highlighted = null;
    }

    private void OnDisable()
    {
        currentTarget = null;
        ClearHighlight();
        ReleaseHeld();
        LeaveHiding(false);
        StopCrawl();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
