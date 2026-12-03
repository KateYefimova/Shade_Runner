using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class StealthLighting : MonoBehaviour
{
    [SerializeField] private float ambientIntensity = 0.6f;
    [SerializeField] private Color ambientColor = Color.white;
    [SerializeField] private Color shadowZoneColor = new Color(0f, 0f, 0.02f, 0.45f);
    [SerializeField] private int shadowZoneOrder = 5;
    [SerializeField] private float shadowFeather = 1.2f;

    [SerializeField] private Color flashlightColor = new Color(1f, 0.88f, 0.55f);
    [SerializeField] private float flashlightIntensity = 1.3f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (FindFirstObjectByType<GameManager>() != null && FindFirstObjectByType<StealthLighting>() == null)
                new GameObject(nameof(StealthLighting)).AddComponent<StealthLighting>();
        };
    }

    private void Start()
    {
        DimGlobalLights();
        AddGuardFlashlights();
        AddBlockerShadows();
        DarkenShadowZones();
    }

    private void DarkenShadowZones()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        Material unlit = shader != null ? new Material(shader) : null;
        Sprite soft = SoftSprite(shadowFeather);

        foreach (ShadowZone zone in FindObjectsByType<ShadowZone>(FindObjectsSortMode.None))
        {
            BoxCollider2D area = zone.GetComponent<BoxCollider2D>();
            if (area == null) continue;

            foreach (SpriteRenderer old in zone.GetComponentsInChildren<SpriteRenderer>())
                old.enabled = false;

            Transform parent = zone.transform;
            var go = new GameObject("SoftShadow");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(area.bounds.center, Quaternion.identity);
            go.transform.localScale = new Vector3(
                1f / Mathf.Max(0.0001f, Mathf.Abs(parent.lossyScale.x)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(parent.lossyScale.y)),
                1f);

            SpriteRenderer visual = go.AddComponent<SpriteRenderer>();
            visual.sprite = soft;
            visual.drawMode = SpriteDrawMode.Sliced;
            visual.size = (Vector2)area.bounds.size + Vector2.one * shadowFeather;
            if (unlit != null) visual.sharedMaterial = unlit;
            visual.color = shadowZoneColor;
            visual.sortingOrder = shadowZoneOrder;
        }
    }

    private static Sprite SoftSprite(float feather)
    {
        const int border = 32;
        const int size = border * 2 + 2;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float edge = Mathf.Min(Mathf.Min(x + 0.5f, size - x - 0.5f), Mathf.Min(y + 0.5f, size - y - 0.5f));
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / border));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }

        texture.SetPixels(pixels);
        texture.Apply();
        float pixelsPerUnit = border / Mathf.Max(0.05f, feather);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0,
            SpriteMeshType.FullRect, new Vector4(border, border, border, border));
    }

    private void DimGlobalLights()
    {
        foreach (Light2D light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
        {
            if (light.lightType != Light2D.LightType.Global) continue;

            light.intensity = ambientIntensity;
            light.color = ambientColor;
        }
    }

    private void AddGuardFlashlights()
    {
        foreach (GuardVision vision in FindObjectsByType<GuardVision>(FindObjectsSortMode.None))
        {
            GuardAI ai = vision.GetComponent<GuardAI>();
            if (ai == null || vision.GetComponentInChildren<GuardFlashlight>() != null) continue;

            StealthLight light = CreateLight("Flashlight", vision.transform);
            light.Configure(StealthLightKind.Flashlight, vision.ViewDistance, vision.ViewAngle, flashlightColor, flashlightIntensity);
            light.gameObject.AddComponent<GuardFlashlight>().Init(ai);
            if (vision.GetComponentInChildren<GuardVisionConeVisual>() != null) light.SetVisible(false);
        }
    }

    private void AddBlockerShadows()
    {
        foreach (DraggableBox box in FindObjectsByType<DraggableBox>(FindObjectsSortMode.None))
            AddShadow(box.gameObject);

        foreach (DoorInteractable door in FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None))
            AddShadow(door.gameObject);
    }

    private static void AddShadow(GameObject owner)
    {
        if (owner.GetComponentInChildren<ShadowCaster2D>() != null) return;

        foreach (Collider2D collider in owner.GetComponentsInChildren<Collider2D>())
        {
            if (collider.isTrigger) continue;

            if (collider is BoxCollider2D box)
                CreateCaster(box.transform, box.offset, box.size);
            else
                CreateCaster(null, collider.bounds.center, collider.bounds.size);
        }
    }

    private static void CreateCaster(Transform parent, Vector2 center, Vector2 size)
    {
        var go = new GameObject("ShadowShape");
        ShadowCaster2D caster = go.AddComponent<ShadowCaster2D>();
        caster.selfShadows = false;
        caster.castsShadows = true;

        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    private static StealthLight CreateLight(string objectName, Transform parent)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(
            1f / Mathf.Max(0.0001f, Mathf.Abs(parent.lossyScale.x)),
            1f / Mathf.Max(0.0001f, Mathf.Abs(parent.lossyScale.y)),
            1f);
        return go.AddComponent<StealthLight>();
    }
}
