using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerStatus : MonoBehaviour, IResettable
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color shadowColor = new Color(0.55f, 0.55f, 0.65f, 1f);

    private PlayerMovement movement;
    private PlayerInteraction interaction;
    private Rigidbody2D rb;
    private Color normalColor = Color.white;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Vector3 respawnPosition;

    private bool inShadowZone;

    // у схованці гравця теж не видно: охоронці, камери й лампи перевіряють саме IsInShadow
    public bool IsInShadow => inShadowZone || IsHidden;
    public bool IsHidden { get; private set; }
    public bool IsCaught { get; private set; }
    public bool HasWon { get; private set; }
    public Vector3 RespawnPosition => respawnPosition;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        interaction = GetComponent<PlayerInteraction>();
        rb = GetComponent<Rigidbody2D>();

        if (GetComponent<PlayerFootsteps>() == null)
            gameObject.AddComponent<PlayerFootsteps>();
        if (GetComponent<LightExposure>() == null)
            gameObject.AddComponent<LightExposure>();
        if (GetComponent<ShadowStep>() == null)
            gameObject.AddComponent<ShadowStep>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
            normalColor = spriteRenderer.color;

        startPosition = transform.position;
        startRotation = transform.rotation;
        respawnPosition = startPosition;
    }

    public void SetRespawnPoint(Vector3 position)
    {
        respawnPosition = new Vector3(position.x, position.y, startPosition.z);
    }

    public void SetInShadow(bool inShadow)
    {
        if (IsCaught || HasWon || inShadowZone == inShadow) return;

        inShadowZone = inShadow;
        if (spriteRenderer != null)
            spriteRenderer.color = inShadow ? shadowColor : normalColor;
    }

    public void SetHidden(bool hidden)
    {
        IsHidden = hidden;
    }

    public void Caught()
    {
        if (IsCaught || HasWon) return;

        IsCaught = true;
        Freeze();
        GameManager.Instance?.Lose(LoseReason.Caught);
    }

    public void Win()
    {
        if (IsCaught || HasWon) return;

        HasWon = true;
        respawnPosition = startPosition;
        Freeze();
        GameManager.Instance?.Win();
    }

    public void ResetState()
    {
        if (interaction != null)
        {
            interaction.ReleaseHeld();
            interaction.LeaveHiding(false);
            interaction.StopCrawl();
        }

        transform.SetPositionAndRotation(respawnPosition, startRotation);
        if (rb != null)
        {
            rb.position = respawnPosition;
            rb.linearVelocity = Vector2.zero;
        }

        movement.ResetMotion();
        movement.InputEnabled = true;

        IsCaught = false;
        HasWon = false;
        inShadowZone = false;
        IsHidden = false;

        if (spriteRenderer != null)
            spriteRenderer.color = normalColor;
    }

    private void Freeze()
    {
        movement.InputEnabled = false;
        if (interaction != null)
            interaction.ReleaseHeld();
    }
}
