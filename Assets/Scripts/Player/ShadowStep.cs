using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerStatus))]
public class ShadowStep : MonoBehaviour, IResettable
{
    [SerializeField] private float maxDistance = 8f;
    [SerializeField] private float minDistance = 2f;
    [SerializeField, Range(10f, 180f)] private float aimAngle = 70f;
    [SerializeField] private float travelSpeed = 18f;
    [SerializeField] private float cooldown = 2.5f;
    [SerializeField] private float clearance = 0.3f;
    [SerializeField] private float sampleStep = 0.5f;
    [SerializeField] private Color shadowColor = new Color(0.55f, 0.35f, 1f);
    [SerializeField] private AudioClip stepSound;

    private PlayerStatus status;
    private PlayerMovement movement;
    private PlayerInteraction interaction;
    private Rigidbody2D rb;
    private Collider2D[] colliders;
    private SpriteRenderer sprite;
    private AudioSource audioSource;
    private ContactFilter2D solids;
    private readonly RaycastHit2D[] castHits = new RaycastHit2D[8];
    private readonly Collider2D[] overlapHits = new Collider2D[8];
    private readonly List<Vector2> anchors = new List<Vector2>();

    private SpriteRenderer marker;
    private LineRenderer trail;
    private float cooldownLeft;
    private bool travelling;
    private Vector2 travelFrom;
    private Vector2 travelTo;
    private float travelTime;
    private float travelDuration;
    private bool hasTarget;
    private Vector2 target;

    public bool IsTravelling => travelling;

    private void Awake()
    {
        status = GetComponent<PlayerStatus>();
        movement = GetComponent<PlayerMovement>();
        interaction = GetComponent<PlayerInteraction>();
        rb = GetComponent<Rigidbody2D>();
        colliders = GetComponents<Collider2D>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        audioSource = SfxSource.Create(gameObject);

        int ignored = LayerMask.GetMask("Player", "Guard", "UI", "Ignore Raycast");
        solids = new ContactFilter2D { useTriggers = false };
        solids.SetLayerMask(~ignored);

        BuildVisuals();
    }

    private void Start()
    {
        foreach (ShadowZone zone in FindObjectsByType<ShadowZone>(FindObjectsSortMode.None))
        {
            Collider2D area = zone.GetComponent<Collider2D>();
            if (area == null) continue;

            Bounds bounds = area.bounds;
            for (float x = bounds.min.x + sampleStep * 0.5f; x < bounds.max.x; x += sampleStep)
                for (float y = bounds.min.y + sampleStep * 0.5f; y < bounds.max.y; y += sampleStep)
                {
                    var point = new Vector2(x, y);
                    if (area.OverlapPoint(point)) anchors.Add(point);
                }
        }
    }

    private void Update()
    {
        if (travelling)
        {
            Travel();
            return;
        }

        cooldownLeft = Mathf.Max(0f, cooldownLeft - Time.deltaTime);

        bool available = GameManager.IsGameplayActive && status.IsInShadow && movement.InputEnabled &&
                         (interaction == null || !interaction.IsHoldingBox);
        hasTarget = available && FindTarget(out target);
        UpdateMarker(available);

        Keyboard kb = Keyboard.current;
        if (hasTarget && cooldownLeft <= 0f && kb != null && kb.qKey.wasPressedThisFrame)
            BeginTravel(target);
    }

    private bool FindTarget(out Vector2 best)
    {
        best = default;
        Vector2 origin = rb.position;
        Vector2 aim = movement.FacingDirection.sqrMagnitude > 0.01f ? movement.FacingDirection.normalized : Vector2.down;
        float bestScore = float.MinValue;

        foreach (Vector2 anchor in anchors)
        {
            Vector2 offset = anchor - origin;
            float distance = offset.magnitude;
            if (distance < minDistance || distance > maxDistance) continue;

            float angle = Vector2.Angle(aim, offset);
            if (angle > aimAngle * 0.5f) continue;

            float score = Vector2.Dot(offset, aim) - angle * 0.05f;
            if (score <= bestScore) continue;
            if (!IsFree(anchor) || !IsPathClear(origin, anchor, distance)) continue;

            bestScore = score;
            best = anchor;
        }

        return bestScore > float.MinValue;
    }

    private bool IsFree(Vector2 point)
    {
        int count = Physics2D.OverlapCircle(point, clearance, solids, overlapHits);
        for (int i = 0; i < count; i++)
            if (!overlapHits[i].transform.IsChildOf(transform)) return false;
        return true;
    }

    private bool IsPathClear(Vector2 from, Vector2 to, float distance)
    {
        int count = Physics2D.CircleCast(from, clearance * 0.6f, (to - from) / distance, solids, castHits, distance);
        for (int i = 0; i < count; i++)
            if (!castHits[i].collider.transform.IsChildOf(transform)) return false;
        return true;
    }

    private void BeginTravel(Vector2 destination)
    {
        travelling = true;
        travelFrom = rb.position;
        travelTo = destination;
        travelTime = 0f;
        travelDuration = Mathf.Max(0.12f, Vector2.Distance(travelFrom, travelTo) / travelSpeed);

        movement.ResetMotion();
        movement.InputEnabled = false;
        foreach (Collider2D c in colliders) c.enabled = false;
        status.SetInShadow(true);

        marker.enabled = false;
        trail.enabled = true;
        if (stepSound != null) audioSource.PlayOneShot(stepSound);
    }

    private void Travel()
    {
        travelTime += Time.deltaTime;
        float k = Mathf.Clamp01(travelTime / travelDuration);
        Vector2 position = Vector2.Lerp(travelFrom, travelTo, Mathf.SmoothStep(0f, 1f, k));

        rb.position = position;
        transform.position = position;
        SetAlpha(Mathf.Lerp(0.15f, 1f, Mathf.Abs(k * 2f - 1f)));

        trail.SetPosition(0, Vector2.Lerp(travelFrom, position, Mathf.Clamp01(k * 1.5f - 0.3f)));
        trail.SetPosition(1, position);

        if (k >= 1f) EndTravel();
    }

    private void EndTravel()
    {
        travelling = false;
        cooldownLeft = cooldown;
        trail.enabled = false;
        SetAlpha(1f);

        foreach (Collider2D c in colliders) c.enabled = true;
        Physics2D.SyncTransforms();
        movement.InputEnabled = true;
    }

    private void UpdateMarker(bool available)
    {
        marker.enabled = hasTarget;
        if (!hasTarget) return;

        bool ready = cooldownLeft <= 0f;
        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 6f);
        marker.transform.position = target;
        marker.transform.localScale = Vector3.one * (ready ? 0.9f * pulse : 0.6f);
        marker.color = new Color(shadowColor.r, shadowColor.g, shadowColor.b, ready ? 0.85f : 0.3f);
    }

    private void SetAlpha(float alpha)
    {
        if (sprite == null) return;
        Color c = sprite.color;
        c.a = alpha;
        sprite.color = c;
    }

    private void BuildVisuals()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        var material = new Material(shader);

        marker = new GameObject("ShadowStepMarker").AddComponent<SpriteRenderer>();
        marker.sprite = RingSprite();
        marker.sharedMaterial = material;
        marker.sortingOrder = 4;
        marker.enabled = false;

        trail = new GameObject("ShadowStepTrail").AddComponent<LineRenderer>();
        trail.sharedMaterial = material;
        trail.positionCount = 2;
        trail.useWorldSpace = true;
        trail.numCapVertices = 4;
        trail.startWidth = 0.05f;
        trail.endWidth = 0.45f;
        trail.startColor = new Color(shadowColor.r, shadowColor.g, shadowColor.b, 0f);
        trail.endColor = new Color(shadowColor.r, shadowColor.g, shadowColor.b, 0.7f);
        trail.sortingOrder = 9;
        trail.enabled = false;
    }

    private static Sprite RingSprite()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        float center = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) * 8f);
                float fill = d < 0.8f ? 0.18f : 0f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Max(ring, fill));
            }

        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    public void ResetState()
    {
        if (travelling)
        {
            travelling = false;
            foreach (Collider2D c in colliders) c.enabled = true;
        }

        cooldownLeft = 0f;
        hasTarget = false;
        marker.enabled = false;
        trail.enabled = false;
        SetAlpha(1f);
    }

    private void OnDestroy()
    {
        if (marker != null) Destroy(marker.gameObject);
        if (trail != null) Destroy(trail.gameObject);
    }
}
