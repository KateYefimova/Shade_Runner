using UnityEngine;

public class PressurePlate : DoorController, IResettable
{
    [SerializeField] private float radius = 0.6f;

    [SerializeField] private SpriteRenderer plateRenderer;
    [SerializeField] private Sprite upSprite;
    [SerializeField] private Sprite downSprite;

    [Header("Sounds")]
    [SerializeField] private AudioClip pressSound;
    [SerializeField] private AudioClip releaseSound;

    private readonly Collider2D[] hits = new Collider2D[8];
    private ContactFilter2D filter;
    private AudioSource audioSource;
    private bool pressed;

    public override string Requirement => "потрібен вантаж на плиті";

    protected override void Awake()
    {
        base.Awake();
        audioSource = SfxSource.Create(gameObject);
        filter = new ContactFilter2D().NoFilter();
        if (plateRenderer == null)
            plateRenderer = GetComponent<SpriteRenderer>();
        UpdateSprite();
    }

    private void FixedUpdate()
    {
        bool hasBox = HasBox();
        if (hasBox == pressed)
            return;

        pressed = hasBox;
        SetDoorsActive(pressed);
        audioSource.PlayClip(pressed ? pressSound : releaseSound);
        UpdateSprite();
    }

    // плиту тисне тільки ящик, гравець сам її не втримає
    private bool HasBox()
    {
        int count = Physics2D.OverlapCircle(transform.position, radius, filter, hits);
        for (int i = 0; i < count; i++)
        {
            DraggableBox box = hits[i].GetComponentInParent<DraggableBox>();
            if (box != null && !box.IsGrabbed)
                return true;
        }
        return false;
    }

    public void ResetState()
    {
        pressed = false;
        UpdateSprite();
    }

    private void UpdateSprite()
    {
        if (plateRenderer != null && upSprite != null && downSprite != null)
            plateRenderer.sprite = pressed ? downSprite : upSprite;
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
