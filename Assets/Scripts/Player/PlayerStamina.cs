using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerStamina : MonoBehaviour, IStaminaSource, IAlarmSource, IResettable
{
    [SerializeField] private float drainPerSecond = 0.35f;
    [SerializeField] private float regenPerSecond = 0.25f;
    [SerializeField] private float regenDelay = 0.7f;
    [SerializeField] private float recoverThreshold = 0.35f;
    [SerializeField] private float noiseRadius = 5f;
    [SerializeField] private float noisePerSecond = 0.3f;
    [SerializeField] private float noiseDecay = 0.2f;

    private PlayerMovement movement;
    private GuardAI[] guards;
    private float regenTimer;
    private float noise;

    public float Stamina { get; private set; } = 1f;
    public bool IsExhausted { get; private set; }
    public bool CanSprint => !IsExhausted && Stamina > 0f;
    public float CurrentAlarm => noise;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
    }

    private void Start()
    {
        guards = FindObjectsByType<GuardAI>(FindObjectsSortMode.None);
    }

    private void Update()
    {
        if (!GameManager.IsGameplayActive) return;

        float dt = Time.deltaTime;
        if (movement.IsSprinting)
        {
            Stamina = Mathf.Max(0f, Stamina - drainPerSecond * dt);
            regenTimer = regenDelay;
            if (Stamina <= 0f) IsExhausted = true;
        }
        else
        {
            regenTimer -= dt;
            if (regenTimer <= 0f) Stamina = Mathf.Min(1f, Stamina + regenPerSecond * dt);
            if (IsExhausted && Stamina >= recoverThreshold) IsExhausted = false;
        }

        noise = movement.IsSprinting && GuardNearby()
            ? Mathf.Min(1f, noise + noisePerSecond * dt)
            : Mathf.Max(0f, noise - noiseDecay * dt);
    }

    private bool GuardNearby()
    {
        float sqrRadius = noiseRadius * noiseRadius;
        foreach (GuardAI guard in guards)
        {
            if (guard != null && guard.isActiveAndEnabled &&
                (guard.transform.position - transform.position).sqrMagnitude <= sqrRadius)
                return true;
        }
        return false;
    }

    public void ResetState()
    {
        Stamina = 1f;
        IsExhausted = false;
        regenTimer = 0f;
        noise = 0f;
    }
}
