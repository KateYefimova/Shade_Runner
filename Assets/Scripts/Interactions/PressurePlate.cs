using UnityEngine;

public class PressurePlate : MonoBehaviour, IResettable, IDoorController
{
    [SerializeField] private DoorInteractable[] controlledDoors;
    [SerializeField] private float radius = 0.6f;

    [SerializeField] private SpriteRenderer plateRenderer;
    [SerializeField] private Sprite upSprite;
    [SerializeField] private Sprite downSprite;

    [Header("Sounds")]
    [SerializeField] private AudioClip pressSound;
    [SerializeField] private AudioClip releaseSound;

    private readonly Collider2D[] hits = new Collider2D[8];
    private AudioSource audioSource;
    private bool pressed;

    public string Requirement => "потрібен вантаж на плиті";

    private void Awake()
    {
        audioSource = SfxSource.Create(gameObject);
        if (plateRenderer == null)
            plateRenderer = GetComponent<SpriteRenderer>();

        foreach (DoorInteractable door in controlledDoors)
            door.AddController(this, false);

        UpdateSprite();
    }

    private void FixedUpdate()
    {
        bool hasBox = HasBox();
        if (hasBox == pressed)
            return;

        pressed = hasBox;
        foreach (DoorInteractable door in controlledDoors)
            door.SetControllerActive(this, pressed);

        AudioClip clip = pressed ? pressSound : releaseSound;
        if (clip != null)
            audioSource.PlayOneShot(clip);

        UpdateSprite();
    }

    // плиту тисне тільки ящик, гравець сам її не втримає
    private bool HasBox()
    {
        int count = Physics2D.OverlapCircle(transform.position, radius, new ContactFilter2D().NoFilter(), hits);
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

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
