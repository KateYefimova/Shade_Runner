using UnityEngine;
using UnityEngine.Rendering.Universal;

public class SignalBeam : MonoBehaviour, IAlarmSource, IResettable
{
    [Header("Промінь")]
    [SerializeField] private float maxLength = 12f;
    [SerializeField] private float width = 0.06f;
    [SerializeField] private Color color = new Color(1f, 0.15f, 0.2f);

    [Header("Мигання")]
    [SerializeField] private float onTime = 0f;
    [SerializeField] private float offTime = 0f;
    [SerializeField] private float startDelay = 0f;
    [SerializeField] private float warningTime = 0.4f;

    [Header("Тривога")]
    [SerializeField] private float triggerAlarm = 0.5f;
    [SerializeField] private float alarmPerSecond = 1f;
    [SerializeField] private float alarmDecay = 0.15f;
    [SerializeField] private AudioClip triggerSound;

    private LineRenderer core;
    private LineRenderer glow;
    private Transform receiver;
    private Light2D emitterLight;
    private AudioSource audioSource;
    private ContactFilter2D filter;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

    private float wallLength;
    private float cycleTime;
    private float alarm;
    private float flash;
    private bool powered = true;
    private bool playerInBeam;

    public float CurrentAlarm => alarm;
    public bool IsPowered => powered;

    private bool IsOn
    {
        get
        {
            if (!powered) return false;
            if (onTime <= 0f || offTime <= 0f) return true;
            return Mathf.Repeat(cycleTime, onTime + offTime) < onTime;
        }
    }

    private bool IsWarning
    {
        get
        {
            if (!powered || onTime <= 0f || offTime <= 0f || IsOn) return false;
            return Mathf.Repeat(cycleTime, onTime + offTime) > onTime + offTime - warningTime;
        }
    }

    private void Awake()
    {
        int ignored = LayerMask.GetMask("Guard", "UI", "Ignore Raycast");
        filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(~ignored);

        audioSource = SfxSource.Create(gameObject);
        BuildVisuals();
        cycleTime = -startDelay;
    }

    private void Start()
    {
        wallLength = maxLength;
        int count = Physics2D.Raycast(transform.position, transform.up, filter, hits, maxLength);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = hits[i].collider;
            if (hits[i].distance < 0.3f || hit.transform.IsChildOf(transform)) continue;
            if (hit.GetComponentInParent<PlayerStatus>() != null || hit.GetComponentInParent<DraggableBox>() != null ||
                hit.GetComponentInParent<DoorInteractable>() != null) continue;

            wallLength = hits[i].distance;
            break;
        }
        receiver.localPosition = Vector3.up * wallLength;
    }

    public void SetPowered(bool value)
    {
        powered = value;
        playerInBeam = false;
    }

    private void Update()
    {
        bool active = GameManager.IsGameplayActive;
        if (active) cycleTime += Time.deltaTime;

        Vector2 origin = transform.position;
        Vector2 direction = transform.up;
        float length = wallLength;
        bool hitsPlayer = false;

        int count = Physics2D.Raycast(origin, direction, filter, hits, wallLength);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance < 0.3f || hits[i].collider.transform.IsChildOf(transform)) continue;

            length = hits[i].distance;
            hitsPlayer = hits[i].collider.GetComponentInParent<PlayerStatus>() != null;
            break;
        }

        bool on = IsOn;
        if (active) UpdateAlarm(on && hitsPlayer);
        Draw(origin, origin + direction * length, on);
    }

    private void UpdateAlarm(bool touching)
    {
        float dt = Time.deltaTime;

        if (touching && !playerInBeam)
        {
            alarm = Mathf.Min(1f, alarm + triggerAlarm);
            flash = 1f;
            if (triggerSound != null) audioSource.PlayOneShot(triggerSound);
        }
        playerInBeam = touching;

        alarm = touching
            ? Mathf.Min(1f, alarm + alarmPerSecond * dt)
            : Mathf.Max(0f, alarm - alarmDecay * dt);
        flash = Mathf.Max(0f, flash - dt * 2f);
    }

    private void Draw(Vector2 from, Vector2 to, bool on)
    {
        bool warning = IsWarning;
        bool visible = on || warning;
        core.enabled = glow.enabled = visible;
        emitterLight.enabled = powered;

        if (!visible) return;

        float pulse = warning ? 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 30f) : 1f;
        float boost = 1f + flash * 2f;

        core.SetPosition(0, from);
        core.SetPosition(1, to);
        glow.SetPosition(0, from);
        glow.SetPosition(1, to);

        core.startWidth = core.endWidth = width * (warning ? 0.5f : boost);
        glow.startWidth = glow.endWidth = width * 5f * boost;
        core.startColor = core.endColor = new Color(1f, Mathf.Lerp(0.7f, 1f, flash), 0.75f, pulse);
        glow.startColor = glow.endColor = new Color(color.r, color.g, color.b, 0.3f * pulse);
    }

    private void BuildVisuals()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material material = new Material(shader);
        glow = CreateLine("Glow", material, 8);
        core = CreateLine("Core", material, 9);

        Sprite square = SquareSprite();
        CreateMarker("Emitter", square, Vector3.zero);
        receiver = CreateMarker("Receiver", square, Vector3.up * maxLength).transform;

        emitterLight = gameObject.AddComponent<Light2D>();
        emitterLight.lightType = Light2D.LightType.Point;
        emitterLight.color = color;
        emitterLight.intensity = 0.8f;
        emitterLight.pointLightOuterRadius = 0.8f;
        emitterLight.pointLightInnerRadius = 0.1f;
        emitterLight.shadowsEnabled = false;
    }

    private LineRenderer CreateLine(string objectName, Material material, int order)
    {
        var child = new GameObject(objectName);
        child.transform.SetParent(transform, false);

        LineRenderer line = child.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.numCapVertices = 2;
        line.sortingOrder = order;
        return line;
    }

    private SpriteRenderer CreateMarker(string objectName, Sprite sprite, Vector3 localPosition)
    {
        var child = new GameObject(objectName);
        child.transform.SetParent(transform, false);
        child.transform.localPosition = localPosition;
        child.transform.localScale = Vector3.one * 0.25f;

        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(0.22f, 0.24f, 0.3f);
        renderer.sortingOrder = 10;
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
        cycleTime = -startDelay;
        alarm = 0f;
        flash = 0f;
        playerInBeam = false;
        powered = true;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = color;
        Vector3 end = transform.position + transform.up * maxLength;
        RaycastHit2D hit = Physics2D.Raycast(transform.position + transform.up * 0.3f, transform.up, maxLength - 0.3f);
        if (hit.collider != null) end = hit.point;
        Gizmos.DrawLine(transform.position, end);
        Gizmos.DrawWireCube(transform.position, Vector3.one * 0.25f);
    }
}
