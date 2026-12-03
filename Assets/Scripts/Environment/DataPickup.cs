using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Collider2D))]
public class DataPickup : MonoBehaviour, IResettable
{
    private static readonly List<DataPickup> all = new List<DataPickup>();

    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private float pulseSpeed = 3f;

    private SpriteRenderer spriteRenderer;
    private Light2D glow;
    private float glowIntensity;
    private Collider2D trigger;
    private AudioSource audioSource;
    private bool collected;

    public static int Total => all.Count;

    public static int Found
    {
        get
        {
            int count = 0;
            foreach (DataPickup pickup in all)
                if (pickup.collected) count++;
            return count;
        }
    }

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

    private void OnEnable() => all.Add(this);

    private void OnDisable() => all.Remove(this);

    private void Update()
    {
        if (glow != null && !collected)
            glow.intensity = glowIntensity * (0.7f + 0.3f * Mathf.Sin(Time.time * pulseSpeed));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other.GetComponentInParent<PlayerStatus>() == null)
            return;

        collected = true;
        SetVisible(false);

        if (pickupSound != null)
            audioSource.PlayOneShot(pickupSound);
    }

    public void ResetState()
    {
        collected = false;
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
