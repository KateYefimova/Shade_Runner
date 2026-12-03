using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// Термінал, який треба зламати, тримаючи E. Після злому відчиняє двері на кілька секунд.
[RequireComponent(typeof(Collider2D))]
public class HackTerminal : MonoBehaviour, IInteractable, IResettable, IDoorController, IInteractionHintSource
{
    [SerializeField] private DoorInteractable[] controlledDoors;
    [SerializeField] private float hackTime = 4f;
    [Tooltip("Як швидко злам відкочується, якщо відпустити E")]
    [SerializeField] private float decaySpeed = 0.25f;
    [SerializeField] private float holdDistance = 2f;
    [SerializeField] private float openDuration = 8f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer screen;
    [SerializeField] private Color lockedColor = new Color(1f, 0.5f, 0.5f);
    [SerializeField] private Color hackedColor = new Color(0.5f, 1f, 0.7f);
    [SerializeField] private GameObject progressBar;
    [SerializeField] private Transform progressFill;
    [SerializeField] private Light2D hackLight;

    [Header("Sounds")]
    [SerializeField] private AudioClip hackLoop;
    [SerializeField] private AudioClip hackedSound;
    [SerializeField] private AudioClip tickSound;

    private AudioSource audioSource;
    private AudioSource loopSource;
    private PlayerInteraction player;
    private float progress;
    private bool hacking;
    private bool hacked;
    private float openTimer;

    public Transform HintAnchor => transform;
    public string Requirement => "зламай термінал керування";

    public string CurrentHint
    {
        get
        {
            if (openTimer <= 0f || player == null || !string.IsNullOrEmpty(player.CurrentHint))
                return string.Empty;
            return "Двері відчинені ще " + Mathf.CeilToInt(openTimer) + " с";
        }
    }

    public Transform CurrentHintTarget => null;

    private void Awake()
    {
        audioSource = SfxSource.Create(gameObject);
        loopSource = SfxSource.Create(gameObject);
        loopSource.clip = hackLoop;
        loopSource.loop = true;

        foreach (DoorInteractable door in controlledDoors)
            door.AddController(this, false);

        UpdateVisual();
    }

    public bool CanInteract(PlayerInteraction player) => openTimer <= 0f;

    public bool IsLocked(PlayerInteraction player) => false;

    public string GetActionHint(PlayerInteraction player)
    {
        if (hacked)
            return "Відчинити двері на " + openDuration + " с";
        if (hacking)
            return "Злам... " + Mathf.RoundToInt(progress * 100f) + "%";
        if (progress > 0f)
            return "Тримай, щоб продовжити злам (" + Mathf.RoundToInt(progress * 100f) + "%)";
        return "Тримай, щоб зламати термінал";
    }

    public void Interact(PlayerInteraction player)
    {
        this.player = player;

        if (hacked)
        {
            OpenDoors();
            return;
        }

        hacking = true;
        if (hackLoop != null)
            loopSource.Play();
    }

    private void Update()
    {
        if (hacking)
        {
            if (StillHolding())
            {
                progress += Time.deltaTime / hackTime;
                if (progress >= 1f)
                {
                    progress = 1f;
                    hacked = true;
                    StopHacking();
                    Play(hackedSound);
                    OpenDoors();
                }
            }
            else
            {
                StopHacking();
            }
        }
        else if (!hacked && progress > 0f)
        {
            progress = Mathf.Max(0f, progress - decaySpeed * Time.deltaTime);
        }

        if (openTimer > 0f)
        {
            int before = Mathf.CeilToInt(openTimer);
            openTimer -= Time.deltaTime;

            if (openTimer <= 0f)
                SetDoors(false);
            else if (Mathf.CeilToInt(openTimer) != before)
                Play(tickSound);
        }

        UpdateVisual();
    }

    private bool StillHolding()
    {
        return player != null
               && GameManager.IsGameplayActive
               && Keyboard.current != null
               && Keyboard.current.eKey.isPressed
               && Vector2.Distance(player.transform.position, transform.position) <= holdDistance;
    }

    private void StopHacking()
    {
        hacking = false;
        loopSource.Stop();
    }

    private void OpenDoors()
    {
        openTimer = openDuration;
        SetDoors(true);
    }

    private void SetDoors(bool open)
    {
        foreach (DoorInteractable door in controlledDoors)
            door.SetControllerActive(this, open);
    }

    private void UpdateVisual()
    {
        if (screen != null)
            screen.color = hacked ? hackedColor : lockedColor;

        if (progressBar != null)
            progressBar.SetActive(!hacked && progress > 0f);

        if (progressFill != null)
            progressFill.localScale = new Vector3(progress, 1f, 1f);

        if (hackLight != null)
        {
            hackLight.enabled = hacking;
            hackLight.intensity = 1f + 0.6f * Mathf.Sin(Time.time * 12f);
        }
    }

    private void Play(AudioClip clip)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip);
    }

    public void ResetState()
    {
        StopHacking();
        progress = 0f;
        hacked = false;
        openTimer = 0f;
        UpdateVisual();
    }
}
