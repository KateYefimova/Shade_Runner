using UnityEngine;
using UnityEngine.Rendering.Universal;

public class SecurityCamera : MonoBehaviour, IAlarmSource, IResettable
{
    private enum Mode { Sweep, Suspicious, Tracking, Lost }

    [Header("Огляд")]
    [SerializeField] private float range = 6f;
    [SerializeField, Range(10f, 120f)] private float viewAngle = 50f;
    [SerializeField] private float sweepAngle = 90f;
    [SerializeField] private float sweepSpeed = 30f;
    [SerializeField] private float pauseAtEdge = 0.8f;
    [SerializeField] private float trackSpeed = 120f;
    [SerializeField, Range(0f, 1f)] private float wallMargin = 0.6f;

    [Header("Тривога")]
    [SerializeField] private float lockTime = 0.5f;
    [SerializeField] private float alarmPerSecond = 0.6f;
    [SerializeField] private float alarmDecay = 0.25f;
    [SerializeField] private float forgetTime = 1.5f;

    [Header("Вигляд")]
    [SerializeField] private Color idleColor = new Color(0.35f, 0.85f, 1f);
    [SerializeField] private Color suspiciousColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color alertColor = new Color(1f, 0.2f, 0.2f);
    [SerializeField] private float lightIntensity = 0.9f;
    [SerializeField] private AudioClip spottedSound;

    private Light2D cone;
    private SpriteRenderer led;
    private AudioSource audioSource;
    private PlayerStatus player;
    private ContactFilter2D occluders;
    private readonly RaycastHit2D[] buffer = new RaycastHit2D[8];

    private Mode mode;
    private float baseRotation;
    private float offset;
    private float minOffset;
    private float maxOffset;
    private int direction = 1;
    private float edgePause;
    private float timer;
    private float alarm;
    private bool powered = true;

    public float CurrentAlarm => alarm;
    public bool IsPowered => powered;

    private void Awake()
    {
        baseRotation = transform.eulerAngles.z;
        InitOccluders();

        audioSource = SfxSource.Create(gameObject);
        BuildVisuals();
        ApplyColor();
    }

    private void InitOccluders()
    {
        int ignored = LayerMask.GetMask("Player", "Guard", "UI", "Ignore Raycast");
        occluders = new ContactFilter2D { useTriggers = false };
        occluders.SetLayerMask(~ignored);
    }

    private void Start()
    {
        player = FindFirstObjectByType<PlayerStatus>();
        CalculateSweepLimits();
    }

    private void CalculateSweepLimits()
    {
        float half = sweepAngle * 0.5f;
        minOffset = maxOffset = 0f;

        for (float a = 0f; a <= half && ConeClear(a); a += 2f) maxOffset = a;
        for (float a = 0f; a >= -half && ConeClear(a); a -= 2f) minOffset = a;
    }

    private bool ConeClear(float angle)
    {
        float halfView = viewAngle * 0.5f;
        return RayClear(angle - halfView) && RayClear(angle + halfView) && RayClear(angle);
    }

    private bool RayClear(float angle)
    {
        Vector2 direction = Quaternion.Euler(0f, 0f, baseRotation + angle) * Vector2.up;
        int count = Physics2D.Raycast(transform.position, direction, occluders, buffer, range * wallMargin);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = buffer[i].collider;
            if (hit.transform.IsChildOf(transform)) continue;
            if (hit.GetComponentInParent<DraggableBox>() != null || hit.GetComponentInParent<DoorInteractable>() != null) continue;
            return false;
        }
        return true;
    }

    public void SetPowered(bool value)
    {
        powered = value;
        cone.enabled = value;
        if (!value) SetMode(Mode.Sweep);
        ApplyColor();
    }

    private void Update()
    {
        if (!GameManager.IsGameplayActive) return;

        float dt = Time.deltaTime;
        bool sees = powered && CanSeePlayer();

        switch (mode)
        {
            case Mode.Sweep:
                Sweep(dt);
                if (sees) SetMode(Mode.Suspicious);
                break;

            case Mode.Suspicious:
                LookAtPlayer(dt);
                timer += dt;
                if (!sees) SetMode(Mode.Sweep);
                else if (timer >= lockTime) SetMode(Mode.Tracking);
                break;

            case Mode.Tracking:
                LookAtPlayer(dt);
                if (!sees) SetMode(Mode.Lost);
                break;

            case Mode.Lost:
                timer += dt;
                if (sees) SetMode(Mode.Tracking);
                else if (timer >= forgetTime) SetMode(Mode.Sweep);
                break;
        }

        alarm = mode == Mode.Tracking
            ? Mathf.Min(1f, alarm + alarmPerSecond * dt)
            : Mathf.Max(0f, alarm - alarmDecay * dt);

        transform.rotation = Quaternion.Euler(0f, 0f, baseRotation + offset);
    }

    private void SetMode(Mode next)
    {
        if (mode == next) return;

        if (next == Mode.Tracking && mode == Mode.Suspicious && spottedSound != null)
            audioSource.PlayOneShot(spottedSound);

        mode = next;
        timer = 0f;
        ApplyColor();
    }

    private void Sweep(float dt)
    {
        if (maxOffset - minOffset < 1f) return;

        if (edgePause > 0f)
        {
            edgePause -= dt;
            return;
        }

        offset += direction * sweepSpeed * dt;
        if (offset >= maxOffset || offset <= minOffset)
        {
            offset = Mathf.Clamp(offset, minOffset, maxOffset);
            direction = offset >= maxOffset ? -1 : 1;
            edgePause = pauseAtEdge;
        }
    }

    private void LookAtPlayer(float dt)
    {
        Vector2 toPlayer = player.transform.position - transform.position;
        float target = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg - 90f - baseRotation;
        target = Mathf.DeltaAngle(0f, target);

        target = Mathf.Clamp(target, minOffset, maxOffset);
        offset = Mathf.MoveTowards(offset, target, trackSpeed * dt);
    }

    private bool CanSeePlayer()
    {
        if (player == null || player.IsInShadow) return false;

        Vector2 origin = transform.position;
        Vector2 toPlayer = (Vector2)player.transform.position - origin;
        float distance = toPlayer.magnitude;

        if (distance > range || distance < 0.05f) return false;
        if (Vector2.Angle(transform.up, toPlayer) > viewAngle * 0.5f) return false;

        int count = Physics2D.Raycast(origin, toPlayer / distance, occluders, buffer, distance);
        for (int i = 0; i < count; i++)
        {
            if (buffer[i].distance < 0.4f) continue;
            Transform hit = buffer[i].collider.transform;
            if (hit.IsChildOf(player.transform) || hit.IsChildOf(transform)) continue;
            return false;
        }
        return true;
    }

    private void ApplyColor()
    {
        Color color = !powered ? new Color(0.25f, 0.25f, 0.3f)
            : mode == Mode.Tracking ? alertColor
            : mode == Mode.Sweep ? idleColor
            : suspiciousColor;

        cone.color = color;
        cone.intensity = mode == Mode.Tracking ? lightIntensity * 1.4f : lightIntensity;
        led.color = color;
    }

    private void BuildVisuals()
    {
        cone = gameObject.AddComponent<Light2D>();
        cone.lightType = Light2D.LightType.Point;
        cone.pointLightOuterRadius = range;
        cone.pointLightInnerRadius = range * 0.25f;
        cone.pointLightOuterAngle = viewAngle;
        cone.pointLightInnerAngle = viewAngle * 0.8f;
        cone.falloffIntensity = 0.5f;
        cone.shadowsEnabled = true;
        cone.shadowIntensity = 0.9f;

        if (GetComponentInChildren<SpriteRenderer>() != null)
        {
            led = CreateSprite("Led", 0.18f, new Vector3(0f, 0.12f, 0f), 12);
            return;
        }

        SpriteRenderer body = CreateSprite("Body", 0.45f, Vector3.zero, 11);
        body.transform.localScale = new Vector3(0.35f, 0.5f, 1f);
        body.color = new Color(0.18f, 0.2f, 0.26f);
        led = CreateSprite("Led", 0.16f, new Vector3(0f, 0.2f, 0f), 12);
    }

    private SpriteRenderer CreateSprite(string objectName, float size, Vector3 localPosition, int order)
    {
        var child = new GameObject(objectName);
        child.transform.SetParent(transform, false);
        child.transform.localPosition = localPosition;
        child.transform.localScale = Vector3.one * size;

        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = SquareSprite();
        renderer.sortingOrder = order;
        return renderer;
    }

    private static Sprite square;

    private static Sprite SquareSprite()
    {
        if (square != null) return square;

        var texture = new Texture2D(4, 4) { filterMode = FilterMode.Point };
        var pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        texture.SetPixels(pixels);
        texture.Apply();
        square = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        return square;
    }

    public void ResetState()
    {
        offset = 0f;
        direction = 1;
        edgePause = 0f;
        alarm = 0f;
        SetMode(Mode.Sweep);
        transform.rotation = Quaternion.Euler(0f, 0f, baseRotation);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.35f, 0.85f, 1f);
        if (!Application.isPlaying)
        {
            baseRotation = transform.eulerAngles.z;
            InitOccluders();
            CalculateSweepLimits();
        }

        float halfView = viewAngle * 0.5f;
        foreach (float a in new[] { minOffset - halfView, maxOffset + halfView, -halfView, halfView })
        {
            Vector3 dir = Quaternion.Euler(0f, 0f, baseRotation + a) * Vector3.up;
            Gizmos.DrawLine(transform.position, transform.position + dir * range);
        }
    }
}
