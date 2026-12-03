using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Collider2D))]
public class HackTerminal : DoorController, IInteractable, IResettable, IInteractionHintSource
{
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

    private readonly Countdown openTimer = new Countdown();
    private AudioSource audioSource;
    private AudioSource loopSource;
    private PlayerInteraction player;
    private float progress;
    private bool hacking;
    private bool hacked;

    public Transform HintAnchor => transform;
    public override string Requirement => "зламай термінал керування";

    // таймер видно на екрані, навіть коли гравець уже біля дверей
    public string CurrentHint =>
        openTimer.IsRunning && player != null && string.IsNullOrEmpty(player.CurrentHint)
            ? "Двері відчинені ще " + openTimer.SecondsLeft + " с"
            : string.Empty;

    public Transform CurrentHintTarget => null;

    private int Percent => Mathf.RoundToInt(progress * 100f);

    protected override void Awake()
    {
        base.Awake();
        audioSource = SfxSource.Create(gameObject);
        loopSource = SfxSource.Create(gameObject);
        loopSource.clip = hackLoop;
        loopSource.loop = true;
        UpdateVisual();
    }

    public bool CanInteract(PlayerInteraction player) => !openTimer.IsRunning;

    public bool IsLocked(PlayerInteraction player) => false;

    public string GetActionHint(PlayerInteraction player)
    {
        if (hacked)
            return "Відчинити двері на " + openDuration + " с";
        if (hacking)
            return "Злам... " + Percent + "%";
        if (progress > 0f)
            return "Тримай, щоб продовжити злам (" + Percent + "%)";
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
        UpdateHack();

        if (openTimer.Tick(Time.deltaTime, out bool secondPassed))
            SetDoorsActive(false);
        else if (secondPassed)
            audioSource.PlayClip(tickSound);

        UpdateVisual();
    }

    private void UpdateHack()
    {
        if (!hacking)
        {
            if (!hacked)
                progress = Mathf.Max(0f, progress - decaySpeed * Time.deltaTime);
            return;
        }

        if (!StillHolding())
        {
            StopHacking();
            return;
        }

        progress += Time.deltaTime / hackTime;
        if (progress < 1f)
            return;

        progress = 1f;
        hacked = true;
        StopHacking();
        audioSource.PlayClip(hackedSound);
        OpenDoors();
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
        openTimer.Start(openDuration);
        SetDoorsActive(true);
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

    public void ResetState()
    {
        StopHacking();
        openTimer.Stop();
        progress = 0f;
        hacked = false;
        UpdateVisual();
    }
}
