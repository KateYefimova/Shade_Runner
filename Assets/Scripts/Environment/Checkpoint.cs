using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour, IResettable
{
    [SerializeField] private SpriteRenderer flag;
    [SerializeField] private Color idleColor = new Color(0.55f, 0.6f, 0.7f);
    [SerializeField] private Color reachedColor = new Color(0.35f, 1f, 0.65f);
    [SerializeField] private AudioClip reachSound;

    private Light2D glow;
    private AudioSource audioSource;
    private PlayerStatus player;
    private bool reached;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (flag == null)
            flag = GetComponentInChildren<SpriteRenderer>();
        glow = GetComponentInChildren<Light2D>();
        audioSource = SfxSource.Create(gameObject);
        UpdateVisual();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (reached)
            return;

        PlayerStatus status = other.GetComponentInParent<PlayerStatus>();
        if (status == null || status.IsCaught)
            return;

        player = status;
        reached = true;
        player.SetRespawnPoint(transform.position);

        if (reachSound != null)
            audioSource.PlayOneShot(reachSound);

        UpdateVisual();
    }

    // після програшу точка лишається, після перемоги гравець знову з початку
    public void ResetState()
    {
        if (player != null && (Vector2)player.RespawnPosition != (Vector2)transform.position)
        {
            reached = false;
            player = null;
        }
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (flag != null)
            flag.color = reached ? reachedColor : idleColor;
        if (glow != null)
            glow.color = reached ? reachedColor : idleColor;
    }
}
