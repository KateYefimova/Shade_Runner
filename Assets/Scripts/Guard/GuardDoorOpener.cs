using UnityEngine;

// Охоронець сам відчиняє позначені двері на шляху (додаткове завдання №20).
// Вішається на охоронця. Двері позначаються галочкою Guards Can Open в DoorInteractable.
// Двері з терміналами чи карткою (і непозначені) охоронець не відчиняє: для нього це стіна,
// і він пропускає недосяжну точку за таймаутом (без нескінченного очікування).
[RequireComponent(typeof(GuardPatrol))]
public class GuardDoorOpener : MonoBehaviour, IResettable
{
    private enum Phase
    {
        Idle,
        Opening,       // двері відчиняються
        WaitingGraph   // двері відчинені, чекаємо оновлення графа A*
    }

    [Header("Doors")]
    [Tooltip("Відстань до стулки дверей, з якої охоронець починає їх відчиняти.")]
    [SerializeField] private float openDistance = 2f;
    [Tooltip("Двері мають бути попереду по напрямку руху (1 = точно по курсу, -1 = будь-де).")]
    [SerializeField, Range(-1f, 1f)] private float minForwardDot = 0.2f;
    [Tooltip("Пауза після відчинення перед новим пошуком шляху, щоб A* встиг оновити граф.")]
    [SerializeField] private float graphUpdateDelay = 0.4f;
    [Tooltip("Максимум секунд очікування відчинення дверей.")]
    [SerializeField] private float maxOpenTime = 4f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private GuardPatrol guardPatrol;

    private Phase phase = Phase.Idle;
    private DoorInteractable currentDoor;
    private float timer;

    public bool IsHandlingDoor => phase != Phase.Idle;

    private void Awake()
    {
        guardPatrol = GetComponent<GuardPatrol>();
    }

    private void Update()
    {
        if (!GameManager.IsGameplayActive)
            return;

        // Охоронець зупинився (оглушення, огляд, повернення): справу з дверима закінчено
        if (phase != Phase.Idle && !guardPatrol.IsNavigating)
        {
            Finish();
            return;
        }

        switch (phase)
        {
            case Phase.Idle:
                TryStartOpening();
                break;

            case Phase.Opening:
                timer -= Time.deltaTime;

                if (currentDoor == null || currentDoor.IsSettled || timer <= 0f)
                {
                    phase = Phase.WaitingGraph;
                    timer = graphUpdateDelay;
                }
                break;

            case Phase.WaitingGraph:
                timer -= Time.deltaTime;

                if (timer <= 0f)
                {
                    guardPatrol.ForceRepath();
                    Finish();
                }
                break;
        }
    }

    private void TryStartOpening()
    {
        if (!guardPatrol.IsNavigating)
            return;

        DoorInteractable door = FindDoorAhead();
        if (door == null)
            return;

        // Двері відчиняються в бік від охоронця (стулка його не штовхає)
        door.SetOpen(true, transform.position);

        currentDoor = door;
        phase = Phase.Opening;
        timer = maxOpenTime;
        guardPatrol.WaitingForDoor = true;

        if (debugLogs)
            Debug.Log($"GuardDoorOpener ({name}): відчиняє двері '{door.name}'.", this);
    }

    private DoorInteractable FindDoorAhead()
    {
        Vector2 position = transform.position;
        Vector2 facing = guardPatrol.FacingDirection;

        DoorInteractable best = null;
        float bestDistance = float.MaxValue;

        foreach (DoorInteractable door in DoorInteractable.All)
        {
            if (door == null || door.IsOpen || !door.CanGuardOpen)
                continue;

            Vector2 toDoor = door.ClosestPoint(position) - position;
            float distance = toDoor.magnitude;

            if (distance > openDistance || distance >= bestDistance)
                continue;

            if (distance > 0.05f && Vector2.Dot(facing, toDoor / distance) < minForwardDot)
                continue;

            best = door;
            bestDistance = distance;
        }

        return best;
    }

    private void Finish()
    {
        phase = Phase.Idle;
        currentDoor = null;
        guardPatrol.WaitingForDoor = false;
    }

    public void ResetState()
    {
        phase = Phase.Idle;
        currentDoor = null;
        timer = 0f;
        guardPatrol.WaitingForDoor = false;
    }
}