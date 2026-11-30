using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LightBreaker : MonoBehaviour, IInteractable, IResettable
{
    [SerializeField] private StealthLight[] controlledLights;
    [SerializeField] private SecurityCamera[] controlledCameras;
    [SerializeField] private SignalBeam[] controlledBeams;
    [SerializeField] private float restoreAfter = 8f;
    [SerializeField] private bool singleUse = false;

    [SerializeField] private SpriteRenderer indicator;
    [SerializeField] private Color poweredColor = new Color(1f, 0.75f, 0.25f);
    [SerializeField] private Color cutColor = new Color(0.25f, 0.9f, 1f);

    [SerializeField] private AudioClip switchSound;

    private AudioSource audioSource;
    private bool lightsOff;
    private bool used;
    private float timeLeft;

    public Transform HintAnchor => transform;

    private void Awake()
    {
        audioSource = SfxSource.Create(gameObject);
        UpdateIndicator();
    }

    public bool CanInteract(PlayerInteraction player) => !(singleUse && used);

    public bool IsLocked(PlayerInteraction player) => false;

    public string GetActionHint(PlayerInteraction player)
    {
        if (!lightsOff) return "Вимкнути світло";
        return restoreAfter > 0f ? $"Світло вимкнено ({Mathf.CeilToInt(timeLeft)} с)" : "Увімкнути світло";
    }

    public void Interact(PlayerInteraction player)
    {
        used = true;
        SetLights(!lightsOff);
        if (switchSound != null) audioSource.PlayOneShot(switchSound);
    }

    private void Update()
    {
        if (!lightsOff || restoreAfter <= 0f) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) SetLights(false);
    }

    private void SetLights(bool off)
    {
        lightsOff = off;
        timeLeft = off ? restoreAfter : 0f;

        foreach (StealthLight light in controlledLights)
            if (light != null) light.SetPowered(!off);

        if (controlledCameras != null)
            foreach (SecurityCamera securityCamera in controlledCameras)
                if (securityCamera != null) securityCamera.SetPowered(!off);

        if (controlledBeams != null)
            foreach (SignalBeam beam in controlledBeams)
                if (beam != null) beam.SetPowered(!off);

        UpdateIndicator();
    }

    public void ResetState()
    {
        used = false;
        SetLights(false);
    }

    private void UpdateIndicator()
    {
        if (indicator != null)
            indicator.color = lightsOff ? cutColor : poweredColor;
    }

    private void OnDrawGizmosSelected()
    {
        if (controlledLights == null) return;

        Gizmos.color = new Color(0.25f, 0.9f, 1f);
        foreach (StealthLight light in controlledLights)
            if (light != null) Gizmos.DrawLine(transform.position, light.transform.position);

        if (controlledCameras == null) return;
        foreach (SecurityCamera securityCamera in controlledCameras)
            if (securityCamera != null) Gizmos.DrawLine(transform.position, securityCamera.transform.position);

        if (controlledBeams == null) return;
        foreach (SignalBeam beam in controlledBeams)
            if (beam != null) Gizmos.DrawLine(transform.position, beam.transform.position);
    }
}
