using UnityEngine;

// Візуальне кільце шуму: показує гравцеві, де й наскільки далеко чути шум.
public class NoisePulse : MonoBehaviour
{
    private SpriteRenderer sprite;
    private float radius;
    private float duration;
    private float elapsed;
    private Color baseColor;

    private static readonly Color PulseColor = new Color(0.4f, 0.9f, 1f, 1f);

    // Лише візуальне кільце: охоронців не сповіщає (для цього NoiseSystem.Emit).
    public static void Spawn(Vector2 position, float radius, float duration = 0.6f, Color? color = null)
    {
        GameObject go = new GameObject("NoisePulse");
        go.transform.position = position;

        NoisePulse pulse = go.AddComponent<NoisePulse>();
        pulse.Init(radius, duration, color ?? PulseColor);
    }

    private void Init(float radius, float duration, Color color)
    {
        this.radius = radius;
        this.duration = Mathf.Max(0.05f, duration);
        baseColor = color;

        sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.sprite = NoiseVisuals.RingSprite;
        sprite.sortingLayerName = "Default";
        sprite.sortingOrder = 6;

        if (NoiseVisuals.UnlitMaterial != null)
            sprite.sharedMaterial = NoiseVisuals.UnlitMaterial;

        Apply(0f);
    }

    private void Update()
    {
        if (!GameManager.IsGameplayActive)
            return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        Apply(t);

        if (t >= 1f)
            Destroy(gameObject);
    }

    private void Apply(float t)
    {
        float eased = 1f - (1f - t) * (1f - t);
        float diameter = Mathf.Lerp(0.3f, radius * 2f, eased);
        transform.localScale = new Vector3(diameter, diameter, 1f);

        Color c = baseColor;
        c.a = Mathf.Lerp(0.55f, 0f, t);
        sprite.color = c;
    }
}

// Процедурні спрайти й матеріал, щоб не залежати від ассетів.
public static class NoiseVisuals
{
    private const int TextureSize = 128;

    private static Sprite ringSprite;
    private static Sprite discSprite;
    private static Material unlitMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ringSprite = null;
        discSprite = null;
        unlitMaterial = null;
    }

    public static Sprite RingSprite
    {
        get
        {
            if (ringSprite == null)
                ringSprite = CreateSprite(6f);
            return ringSprite;
        }
    }

    public static Sprite DiscSprite
    {
        get
        {
            if (discSprite == null)
                discSprite = CreateSprite(0f);
            return discSprite;
        }
    }

    // Може бути null, тоді SpriteRenderer лишається зі стандартним матеріалом.
    // Для збірки додайте шейдер у Always Included Shaders.
    public static Material UnlitMaterial
    {
        get
        {
            if (unlitMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null)
                    shader = Shader.Find("Sprites/Default");

                if (shader != null)
                {
                    unlitMaterial = new Material(shader);
                    unlitMaterial.hideFlags = HideFlags.HideAndDontSave;
                }
            }

            return unlitMaterial;
        }
    }

    // ringThickness = 0: суцільний диск; інакше кільце заданої товщини (у пікселях).
    private static Sprite CreateSprite(float ringThickness)
    {
        Texture2D tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float center = (TextureSize - 1) / 2f;
        float outer = TextureSize / 2f - 1f;
        float inner = ringThickness > 0f ? outer - ringThickness : -1f;

        Color32[] pixels = new Color32[TextureSize * TextureSize];

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float a = Mathf.Clamp01(outer - r);

                if (ringThickness > 0f)
                    a *= Mathf.Clamp01(r - inner);

                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        Sprite s = Sprite.Create(
            tex,
            new Rect(0, 0, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f),
            TextureSize);
        s.hideFlags = HideFlags.HideAndDontSave;

        return s;
    }
}