using UnityEngine;

// Кинута приманка: летить до точки, на приземленні створює шум, лишається видимою
// ще трохи й зникає. Повтор спроби прибирає її (IResettable).
public class ThrownLure : MonoBehaviour, IResettable
{
    private const float BaseScale = 0.25f;
    private const float LingerTime = 1.5f;

    private Vector2 start;
    private Vector2 end;
    private float duration;
    private float elapsed;
    private float noiseRadius;
    private bool landed;
    private float lingerTimer;

    public static void Launch(Vector2 from, Vector2 to, float speed, float noiseRadius)
    {
        GameObject go = new GameObject("ThrownLure");
        go.transform.position = from;
        go.transform.localScale = Vector3.one * BaseScale;

        SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = NoiseVisuals.DiscSprite;
        sprite.color = new Color(1f, 0.85f, 0.2f, 1f);
        sprite.sortingLayerName = "Default";
        sprite.sortingOrder = 7;

        if (NoiseVisuals.UnlitMaterial != null)
            sprite.sharedMaterial = NoiseVisuals.UnlitMaterial;

        ThrownLure lure = go.AddComponent<ThrownLure>();
        lure.start = from;
        lure.end = to;
        lure.noiseRadius = noiseRadius;
        lure.duration = Mathf.Max(0.05f, Vector2.Distance(from, to) / Mathf.Max(0.1f, speed));
    }

    private void Update()
    {
        if (!GameManager.IsGameplayActive)
            return;

        if (!landed)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            transform.position = Vector2.Lerp(start, end, t);

            // Невелика «дуга»: у польоті приманка трохи більша
            float arc = 1f + Mathf.Sin(t * Mathf.PI) * 0.6f;
            transform.localScale = Vector3.one * BaseScale * arc;

            if (t >= 1f)
                Land();

            return;
        }

        lingerTimer -= Time.deltaTime;
        if (lingerTimer <= 0f)
            Destroy(gameObject);
    }

    private void Land()
    {
        landed = true;
        lingerTimer = LingerTime;
        transform.position = end;
        transform.localScale = Vector3.one * BaseScale;

        NoiseSystem.Emit(end, noiseRadius);
    }

    public void ResetState()
    {
        Destroy(gameObject);
    }
}