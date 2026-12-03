using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(GuardPatrol))]
[RequireComponent(typeof(GuardAI))]
[RequireComponent(typeof(GuardVision))]
public class GuardChase : MonoBehaviour, IResettable, INoiseListener
{
    private enum State
    {
        Patrol,
        Chase,
        Search,       // пошук героя в останній відомій позиції
        Investigate,  // перевірка місця шуму (шумна поверхня, приманка)
        Look,         // огляд місця після Search / Investigate
        Return,       // повернення до маршруту
        Stunned       // оглушений героєм: не рухається, не бачить, не вбиває дотиком
    }

    [Header("Chase Settings")]
    [SerializeField] private float chaseSpeed = 3f;
    [Tooltip("Дотик: якщо гравець ближче за цю відстань (центр до центра), гра закінчується " +
             "в будь-якому стані охоронця (крім оглушення), навіть коли гравець у тіні.")]
    [SerializeField] private float catchDistance = 0.6f;

    [Header("Search Settings")]
    [SerializeField] private float searchSpeed = 2.5f;
    [Tooltip("Максимум секунд на дорогу до останньої відомої позиції.")]
    [SerializeField] private float searchTimeout = 8f;
    [SerializeField] private float lookTime = 2f;

    [Header("Noise Investigation")]
    [SerializeField] private float investigateSpeed = 2.5f;
    [Tooltip("Максимум секунд на дорогу до місця шуму.")]
    [SerializeField] private float investigateTimeout = 8f;
    [Tooltip("Скільки охоронець оглядає місце шуму.")]
    [SerializeField] private float investigateLookTime = 1.5f;

    [Header("Stun")]
    [Tooltip("Колір спрайта охоронця під час оглушення.")]
    [SerializeField] private Color stunnedTint = new Color(0.55f, 0.65f, 1f, 1f);
    [Tooltip("Колір кільця-підсвітки, коли охоронця можна оглушити.")]
    [SerializeField] private Color stunHintColor = new Color(0.45f, 1f, 0.55f, 1f);
    [Tooltip("Діаметр кільця-підсвітки в світових юнітах.")]
    [SerializeField] private float stunHintSize = 1.4f;

    [Header("Audio")]
    [Tooltip("Мінімальний інтервал між однаковими звуками охоронця (сек).")]
    [SerializeField] private float soundCooldown = 1f;

    private Rigidbody2D rb;
    private SpriteRenderer bodySprite;
    private SpriteRenderer stunHint;
    private Color normalColor = Color.white;

    private GuardPatrol guardPatrol;
    private GuardAI guardAI;
    private GuardVision guardVision;

    private State state = State.Patrol;

    public string CurrentStateName => state.ToString();

    // INoiseListener
    public Vector2 Position => rb != null ? rb.position : (Vector2)transform.position;

    // Для системи оглушення героя
    public bool IsStunned => state == State.Stunned;
    public Vector2 FacingDirection => guardAI.FacingDirection;
    public LayerMask ObstacleLayer => guardVision.ObstacleLayer;

    // Оглушити можна лише непомітно: охоронець не в погоні й не бачить героя.
    public bool CanBeStunned =>
        state != State.Stunned &&
        state != State.Chase &&
        !guardVision.IsPlayerDetected;

    private Vector2 targetPosition;
    private float moveTimer;
    private float lookTimer;
    private float stunTimer;

    private float lastDetectedSoundTime = -999f;
    private float lastSearchSoundTime = -999f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        guardPatrol = GetComponent<GuardPatrol>();
        guardAI = GetComponent<GuardAI>();
        guardVision = GetComponent<GuardVision>();

        bodySprite = GetComponentInChildren<SpriteRenderer>();
        if (bodySprite != null)
            normalColor = bodySprite.color;
    }

    private void OnEnable()
    {
        NoiseSystem.Register(this);
    }

    private void OnDisable()
    {
        NoiseSystem.Unregister(this);
    }

    private void FixedUpdate()
    {
        // Пауза, перемога, поразка: жодних переходів станів, звуків і нових цілей.
        if (!GameManager.IsGameplayActive)
            return;

        // Оглушення: стоїть, не бачить, не вбиває дотиком, потім повертається до маршруту.
        if (state == State.Stunned)
        {
            stunTimer -= Time.fixedDeltaTime;

            if (stunTimer <= 0f)
                EndStun();

            return;
        }

        // Дотик убиває миттєво в будь-якому стані й не залежить від світла чи тіні.
        if (TryCatchOnContact())
            return;

        if (guardVision.IsPlayerDetected)
        {
            if (state != State.Chase)
            {
                state = State.Chase;
                guardAI.SetPatrolEnabled(false);

                PlayDetectedSound();
            }

            ChasePlayer();
            return;
        }

        if (state == State.Chase)
        {
            state = State.Search;
            moveTimer = searchTimeout;

            PlaySearchSound();

            targetPosition = guardVision.LastSeenPosition;

            // Зупинка гарантує свіжий запит шляху (без throttle після погоні)
            guardPatrol.StopNavigation();
            guardPatrol.SetNavigationSpeed(searchSpeed);
            guardPatrol.SetNavigationDestination(targetPosition);
        }

        if (state == State.Search)
        {
            moveTimer -= Time.fixedDeltaTime;

            if (guardPatrol.HasReachedDestination() || moveTimer <= 0f)
                BeginLook(lookTime);

            return;
        }

        if (state == State.Investigate)
        {
            moveTimer -= Time.fixedDeltaTime;

            if (guardPatrol.HasReachedDestination() || moveTimer <= 0f)
                BeginLook(investigateLookTime);

            return;
        }

        if (state == State.Look)
        {
            lookTimer -= Time.fixedDeltaTime;

            if (lookTimer <= 0f)
            {
                state = State.Return;
                guardAI.SetPatrolEnabled(true);
            }

            return;
        }

        if (state == State.Return)
        {
            // Повертається до маршруту. Патруль прийнято, коли дійшов до точки й чекає.
            if (guardAI.IsWaitingAtPoint)
                state = State.Patrol;

            return;
        }
    }

    // Оглушення героєм (додаткове завдання №17). Повертає true, якщо охоронця оглушено.
    public bool TryStun(float duration)
    {
        if (!GameManager.IsGameplayActive || !CanBeStunned)
            return false;

        state = State.Stunned;
        stunTimer = Mathf.Max(0.1f, duration);

        guardAI.SetPatrolEnabled(false);
        guardPatrol.StopNavigation();
        guardVision.SetDetectionEnabled(false);

        SetStunHint(false);
        ApplyStunVisual(true);
        return true;
    }

    private void EndStun()
    {
        guardVision.SetDetectionEnabled(true);
        ApplyStunVisual(false);

        // Відновлює поведінку: назад до маршруту з тієї ж точки
        state = State.Return;
        guardAI.SetPatrolEnabled(true);
    }

    private void Update()
    {
        // Кільце-підсвітка м'яко пульсує, поки охоронця можна оглушити
        if (stunHint == null || !stunHint.enabled)
            return;

        Color c = stunHintColor;
        c.a = Mathf.Lerp(0.45f, 1f, Mathf.PingPong(Time.time * 3f, 1f));
        stunHint.color = c;
    }

    // Викликає GuardStunner: true, коли герой стоїть там, звідки охоронця можна оглушити.
    public void SetStunHint(bool visible)
    {
        if (visible && stunHint == null)
            CreateStunHint();

        if (stunHint != null)
            stunHint.enabled = visible;
    }

    private void CreateStunHint()
    {
        GameObject go = new GameObject("StunHint");
        go.transform.SetParent(transform, false);

        // Компенсуємо масштаб батька, щоб розмір кільця не залежав від scale охоронця
        float parentScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        go.transform.localScale = Vector3.one * (stunHintSize / parentScale);

        stunHint = go.AddComponent<SpriteRenderer>();
        stunHint.sprite = NoiseVisuals.RingSprite;
        stunHint.color = stunHintColor;
        stunHint.sortingLayerName = "Default";
        stunHint.sortingOrder = 8;

        if (NoiseVisuals.UnlitMaterial != null)
            stunHint.sharedMaterial = NoiseVisuals.UnlitMaterial;

        stunHint.enabled = false;
    }

    private void ApplyStunVisual(bool stunned)
    {
        if (bodySprite != null)
            bodySprite.color = stunned ? stunnedTint : normalColor;
    }

    // Єдина точка реакції на шум (NoiseSystem викликає її для охоронців у радіусі шуму).
    // Пріоритети: Stunned, Chase і Search важливіші за шум; усе інше шум перебиває.
    public void HearNoise(Vector2 position)
    {
        if (!GameManager.IsGameplayActive)
            return;

        if (state == State.Stunned || state == State.Chase || state == State.Search)
            return;

        if (guardVision.IsPlayerDetected)
            return;

        // Патруль призупиняється лише при першій реакції.
        // Повторний шум просто оновлює ціль і таймер.
        if (state != State.Investigate)
            guardAI.SetPatrolEnabled(false);

        state = State.Investigate;
        moveTimer = investigateTimeout;
        targetPosition = position;

        guardPatrol.SetNavigationSpeed(investigateSpeed);
        guardPatrol.SetNavigationDestination(targetPosition);
    }

    private void BeginLook(float time)
    {
        state = State.Look;
        lookTimer = time;
        guardPatrol.StopNavigation();
    }

    // true, якщо гравця спіймано дотиком (гра вже завершується).
    private bool TryCatchOnContact()
    {
        Transform player = guardVision.PlayerTarget;

        if (player == null)
            return false;

        if (Vector2.Distance(rb.position, player.position) > catchDistance)
            return false;

        PlayerStatus status = player.GetComponent<PlayerStatus>();

        if (status == null)
            return false;

        status.Caught();
        return true;
    }

    private void ChasePlayer()
    {
        Transform player = guardVision.PlayerTarget;

        if (player == null)
            return;

        guardPatrol.SetNavigationSpeed(chaseSpeed);
        guardPatrol.SetNavigationDestination(player.position);
    }

    private void PlayDetectedSound()
    {
        if (GameAudio.Instance == null) return;
        if (Time.time - lastDetectedSoundTime < soundCooldown) return;

        lastDetectedSoundTime = Time.time;
        GameAudio.Instance.PlayGuardDetected();
    }

    private void PlaySearchSound()
    {
        if (GameAudio.Instance == null) return;
        if (Time.time - lastSearchSoundTime < soundCooldown) return;

        lastSearchSoundTime = Time.time;
        GameAudio.Instance.PlayGuardSearch();
    }

    public void ResetState()
    {
        state = State.Patrol;
        targetPosition = Vector2.zero;
        moveTimer = 0f;
        lookTimer = 0f;
        stunTimer = 0f;

        lastDetectedSoundTime = -999f;
        lastSearchSoundTime = -999f;

        guardVision.SetDetectionEnabled(true);
        ApplyStunVisual(false);
        SetStunHint(false);

        guardAI.SetPatrolEnabled(true);

        Debug.Log("GuardChase: стан успішно скинуто.", this);
    }
}