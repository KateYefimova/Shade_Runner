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
        Return        // повернення до маршруту
    }

    [Header("Chase Settings")]
    [SerializeField] private float chaseSpeed = 3f;
    [Tooltip("Дотик: якщо гравець ближче за цю відстань (центр до центра), гра закінчується " +
             "в будь-якому стані охоронця, навіть коли гравець у тіні.")]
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

    [Header("Audio")]
    [Tooltip("Мінімальний інтервал між однаковими звуками охоронця (сек).")]
    [SerializeField] private float soundCooldown = 1f;

    private Rigidbody2D rb;

    private GuardPatrol guardPatrol;
    private GuardAI guardAI;
    private GuardVision guardVision;

    private State state = State.Patrol;

    public string CurrentStateName => state.ToString();

    // INoiseListener
    public Vector2 Position => rb != null ? rb.position : (Vector2)transform.position;

    private Vector2 targetPosition;
    private float moveTimer;
    private float lookTimer;

    private float lastDetectedSoundTime = -999f;
    private float lastSearchSoundTime = -999f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        guardPatrol = GetComponent<GuardPatrol>();
        guardAI = GetComponent<GuardAI>();
        guardVision = GetComponent<GuardVision>();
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

    // Єдина точка реакції на шум (NoiseSystem викликає її для охоронців у радіусі шуму).
    // Пріоритети: Chase і Search важливіші за шум; усе інше шум перебиває.
    public void HearNoise(Vector2 position)
    {
        if (!GameManager.IsGameplayActive)
            return;

        if (state == State.Chase || state == State.Search)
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

        lastDetectedSoundTime = -999f;
        lastSearchSoundTime = -999f;

        guardAI.SetPatrolEnabled(true);

        Debug.Log("GuardChase: стан успішно скинуто.", this);
    }
}