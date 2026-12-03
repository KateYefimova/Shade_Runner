using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Collider2D))]
public class KeycardPickup : MonoBehaviour, IResettable
{
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private float pulseSpeed = 3f;

    private SpriteRenderer spriteRenderer;
    private Light2D glow;
    private float glowIntensity;
    private Collider2D trigger;
    private AudioSource audioSource;

    public bool IsCollected { get; private set; }

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        glow = GetComponentInChildren<Light2D>();
        if (glow != null)
            glowIntensity = glow.intensity;
        trigger = GetComponent<Collider2D>();
        trigger.isTrigger = true;
        audioSource = SfxSource.Create(gameObject);
    }

    private void Update()
    {
        if (glow != null && !IsCollected)
            glow.intensity = glowIntensity * (0.7f + 0.3f * Mathf.Sin(Time.time * pulseSpeed));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsCollected || other.GetComponentInParent<PlayerStatus>() == null)
            return;

        IsCollected = true;
        SetVisible(false);

        if (pickupSound != null)
            audioSource.PlayOneShot(pickupSound);
    }

    public void ResetState()
    {
        IsCollected = false;
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        spriteRenderer.enabled = visible;
        trigger.enabled = visible;
        if (glow != null)
            glow.enabled = visible;
    }
}
