using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public enum StealthLightKind
{
    Decorative,
    SecurityLamp,
    Flashlight
}

public class StealthLight : MonoBehaviour
{
    private static readonly List<StealthLight> active = new List<StealthLight>();
    public static IReadOnlyList<StealthLight> Active => active;

    [SerializeField] private StealthLightKind kind = StealthLightKind.SecurityLamp;
    [SerializeField] private float radius = 4f;
    [SerializeField, Range(1f, 360f)] private float angle = 360f;
    [SerializeField] private Color color = new Color(1f, 0.85f, 0.55f);
    [SerializeField] private float intensity = 1.2f;
    [SerializeField] private float alarmPerSecond = 0.35f;
    [SerializeField] private float sweepAngle = 0f;
    [SerializeField] private float sweepSpeed = 40f;
    [SerializeField] private Color alertColor = new Color(1f, 0.18f, 0.12f);

    private Light2D light2D;
    private bool powered = true;
    private bool cycleOn = true;
    private bool flickering;
    private bool visible = true;
    private bool alertTarget;
    private float alert;
    private float baseRotation;
    private float sweepTime;

    public StealthLightKind Kind => kind;
    public float AlarmPerSecond => alarmPerSecond;
    public bool IsPowered => powered;
    public bool IsDangerous => kind != StealthLightKind.Decorative && powered && cycleOn && isActiveAndEnabled;

    public void SetPowered(bool value)
    {
        powered = value;
        UpdateLight();
    }

    public void SetCycleOn(bool value)
    {
        cycleOn = value;
        UpdateLight();
    }

    public void SetAlert(bool value)
    {
        alertTarget = value && kind == StealthLightKind.SecurityLamp;
    }

    public void SetVisible(bool value)
    {
        visible = value;
        UpdateLight();
    }

    public void SetFlicker(bool value)
    {
        flickering = value;
        UpdateLight();
    }

    private void UpdateLight()
    {
        if (light2D == null) return;

        light2D.enabled = visible && powered && (cycleOn || flickering);
        if (!flickering) light2D.intensity = intensity;
    }

    public void Configure(StealthLightKind lightKind, float lightRadius, float lightAngle, Color lightColor, float lightIntensity)
    {
        kind = lightKind;
        radius = lightRadius;
        angle = lightAngle;
        color = lightColor;
        intensity = lightIntensity;
        ApplyToLight();
    }

    private void Awake()
    {
        light2D = GetComponent<Light2D>();
        if (light2D == null) light2D = gameObject.AddComponent<Light2D>();
        baseRotation = transform.eulerAngles.z;
        ApplyToLight();
        UpdateLight();
    }

    private void Start()
    {
        if (kind == StealthLightKind.Flashlight || !InsideSolid(transform.position)) return;

        Vector2 origin = transform.position;
        for (float distance = 0.25f; distance <= 1.5f; distance += 0.25f)
        {
            for (int i = 0; i < 16; i++)
            {
                float turn = (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 22.5f;
                Vector2 candidate = origin + (Vector2)(Quaternion.Euler(0f, 0f, turn) * transform.up) * distance;
                if (InsideSolid(candidate)) continue;

                transform.position = candidate;
                Debug.LogWarning($"{name} стоїть у стіні, тому в грі її зсунуто на {distance:0.##}. Перенесіть лампу на підлогу в сцені.", this);
                return;
            }
        }

        Debug.LogWarning($"{name} стоїть у стіні: стіна закриває світло. Перенесіть лампу на підлогу.", this);
    }

    private bool InsideSolid(Vector2 point)
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, 0.2f))
        {
            if (hit.isTrigger || hit.transform.IsChildOf(transform)) continue;
            if (hit.GetComponentInParent<PlayerStatus>() != null || hit.GetComponentInParent<GuardAI>() != null) continue;
            return true;
        }
        return false;
    }

    private void UpdateAlert()
    {
        if (light2D == null || (!alertTarget && alert <= 0f)) return;

        alert = Mathf.MoveTowards(alert, alertTarget ? 1f : 0f, Time.deltaTime * 4f);
        light2D.color = Color.Lerp(color, alertColor, alert);
        if (!flickering)
            light2D.intensity = intensity * (1f + alert * (0.25f + 0.25f * Mathf.Sin(Time.time * 14f)));
    }

    private void OnEnable() => active.Add(this);

    private void OnDisable() => active.Remove(this);

    private void Update()
    {
        UpdateAlert();

        if (flickering && light2D != null && light2D.enabled)
        {
            bool bright = Mathf.PerlinNoise(Time.time * 12f, transform.position.x) > 0.45f;
            light2D.intensity = intensity * (bright ? (cycleOn ? 1f : 0.6f) : 0.1f);
        }

        if (sweepAngle <= 0f) return;

        sweepTime += Time.deltaTime;
        float offset = Mathf.Sin(sweepTime * sweepSpeed * Mathf.Deg2Rad) * sweepAngle * 0.5f;
        transform.rotation = Quaternion.Euler(0f, 0f, baseRotation + offset);
    }

    public bool Illuminates(Vector2 point, ContactFilter2D occluders, RaycastHit2D[] buffer, Transform ignore)
    {
        Vector2 origin = transform.position;
        Vector2 toPoint = point - origin;
        float distance = toPoint.magnitude;

        if (distance > radius * 0.9f) return false;
        if (angle < 359f && Vector2.Angle(transform.up, toPoint) > angle * 0.5f) return false;
        if (distance < 0.05f) return true;

        int count = Physics2D.Raycast(origin, toPoint / distance, occluders, buffer, distance);
        for (int i = 0; i < count; i++)
        {
            Transform hit = buffer[i].collider.transform;
            if (ignore != null && hit.IsChildOf(ignore)) continue;
            if (hit.IsChildOf(transform.parent != null ? transform.parent : transform)) continue;
            return false;
        }
        return true;
    }

    private void ApplyToLight()
    {
        if (light2D == null) return;

        light2D.lightType = Light2D.LightType.Point;
        light2D.color = color;
        light2D.intensity = intensity;
        light2D.pointLightOuterRadius = radius;
        light2D.pointLightInnerRadius = radius * 0.3f;
        light2D.pointLightOuterAngle = angle;
        light2D.pointLightInnerAngle = angle * 0.7f;
        light2D.falloffIntensity = 0.6f;
        light2D.shadowsEnabled = true;
        light2D.shadowIntensity = 0.9f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = kind == StealthLightKind.Decorative ? Color.gray : new Color(1f, 0.7f, 0.2f);
        Vector3 up = transform.up * radius;
        Gizmos.DrawLine(transform.position, transform.position + Quaternion.Euler(0, 0, angle * 0.5f) * up);
        Gizmos.DrawLine(transform.position, transform.position + Quaternion.Euler(0, 0, -angle * 0.5f) * up);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
