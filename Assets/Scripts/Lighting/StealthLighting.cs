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
        AddBoxShadows();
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

    private void AddBoxShadows()
    {
        foreach (DraggableBox box in FindObjectsByType<DraggableBox>(FindObjectsSortMode.None))
        {
            if (box.GetComponentInChildren<ShadowCaster2D>() != null) continue;

            SpriteRenderer visual = box.GetComponentInChildren<SpriteRenderer>();
            GameObject target = visual != null ? visual.gameObject : box.gameObject;
            ShadowCaster2D caster = target.AddComponent<ShadowCaster2D>();
            caster.selfShadows = false;
            caster.castsShadows = true;
        }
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
