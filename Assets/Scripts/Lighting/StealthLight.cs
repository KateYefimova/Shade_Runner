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

    private Light2D light2D;
    private bool powered = true;
    private float baseRotation;
    private float sweepTime;

    public StealthLightKind Kind => kind;
    public float AlarmPerSecond => alarmPerSecond;
    public bool IsPowered => powered;
    public bool IsDangerous => kind != StealthLightKind.Decorative && powered && isActiveAndEnabled;

    public void SetPowered(bool value)
    {
        powered = value;
        if (light2D != null) light2D.enabled = value;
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
    }

    private void OnEnable() => active.Add(this);

    private void OnDisable() => active.Remove(this);

    private void Update()
    {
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
