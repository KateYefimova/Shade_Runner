using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerInteraction : MonoBehaviour, IInteractionHintSource
{
    private const string InteractKeyLabel = "[E] ";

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
    private Renderer[] renderers;
    private Collider2D[] colliders;
    private InteractionScanner scanner;
    private TargetHighlighter highlighter;

    private IInteractable currentTarget;
    private DraggableBox heldBox;
    private HidingSpot hidingSpot;
    private Vector2 positionBeforeHiding;
    private Coroutine crawl;

    public bool IsHoldingBox => heldBox != null;
    public bool IsCrawling => crawl != null;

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

        scanner = new InteractionScanner(playerRb, interactableLayers, blockingLayers);
        highlighter = new TargetHighlighter(highlightColor);
    }

    private void Update()
    {
        if (heldBox != null && !heldBox.IsGrabbed)
            ReleaseHeld();

        bool ePressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

        if (hidingSpot != null)
        {
            if (ePressed && GameManager.IsGameplayActive)
                LeaveHiding();
            return;
        }

        if (!movement.InputEnabled || heldBox != null)
        {
            ClearTarget();
            if (ePressed && heldBox != null)
                ReleaseHeld();
            return;
        }

        currentTarget = scanner.FindNearest(this, interactionDistance);
        highlighter.Highlight(currentTarget);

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
        SetConcealed(true);
        MoveTo(spot.transform.position);
        spot.SetOccupied(true, true);
    }

    public void LeaveHiding(bool playSound = true)
    {
        if (hidingSpot == null)
            return;

        MoveTo(positionBeforeHiding);
        SetConcealed(false);
        hidingSpot.SetOccupied(false, playSound);
        hidingSpot = null;
    }

    public void CrawlTo(Vector2 exit, float duration)
    {
        if (crawl != null || hidingSpot != null || heldBox != null)
            return;

        crawl = StartCoroutine(Crawl(exit, duration));
    }

    private IEnumerator Crawl(Vector2 exit, float duration)
    {
        SetConcealed(true);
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
        SetConcealed(false);
    }

    // у схованці й вентиляції гравця не видно, він не керується і не зіштовхується
    private void SetConcealed(bool concealed)
    {
        if (concealed)
        {
            ClearTarget();
            movement.ResetMotion();
        }

        movement.InputEnabled = !concealed;
        status.SetHidden(concealed);

        foreach (Renderer r in renderers)
            r.enabled = !concealed;
        foreach (Collider2D c in colliders)
            c.enabled = !concealed;
    }

    private void MoveTo(Vector2 position)
    {
        playerRb.position = position;
        playerRb.linearVelocity = Vector2.zero;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    private void ClearTarget()
    {
        currentTarget = null;
        highlighter?.Clear();
    }

    private void OnDisable()
    {
        ClearTarget();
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
