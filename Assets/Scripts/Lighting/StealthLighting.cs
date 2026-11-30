using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class StealthLighting : MonoBehaviour
{
    [SerializeField] private float ambientIntensity = 0.22f;
    [SerializeField] private Color ambientColor = new Color(0.45f, 0.55f, 0.85f);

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
