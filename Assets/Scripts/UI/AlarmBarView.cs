using UnityEngine;
using UnityEngine.UI;

public class AlarmBarView : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private Image fillImage;
    [SerializeField] private Text label;
    [SerializeField] private Gradient colors = DefaultGradient();
    [SerializeField] private float smoothSpeed = 2.5f;

    private float target;
    private float shown;
    private bool themed;

    public void SetValue(float value, bool instant = false)
    {
        target = Mathf.Clamp01(value);
        if (instant) shown = target;
        Apply();
    }

    private void Update()
    {
        if (Mathf.Approximately(shown, target)) return;

        shown = Mathf.MoveTowards(shown, target, smoothSpeed * Time.unscaledDeltaTime);
        Apply();
    }

    private void Apply()
    {
        if (fill != null) fill.anchorMax = new Vector2(shown, 1f);
        if (fillImage != null) fillImage.color = colors.Evaluate(shown);
        if (label != null) label.text = $"ТРИВОГА {shown * 100f:0}%";
        if (themed && label != null) label.color = shown > 0.5f ? UiTheme.Background : UiTheme.Cream;
    }

    public void ApplyTheme()
    {
        themed = true;

        foreach (Outline outline in GetComponents<Outline>())
            outline.enabled = false;

        Image border = GetComponent<Image>();
        if (border != null)
        {
            border.sprite = UiTheme.RoundedSprite(14);
            border.type = Image.Type.Sliced;
            border.color = UiTheme.Yellow;

            RectTransform inner = UiFactory.CreateRect("ThemeFill", transform);
            inner.SetAsFirstSibling();
            inner.anchorMin = Vector2.zero;
            inner.anchorMax = Vector2.one;
            inner.offsetMin = new Vector2(3f, 3f);
            inner.offsetMax = new Vector2(-3f, -3f);
            Image innerImage = inner.gameObject.AddComponent<Image>();
            innerImage.sprite = UiTheme.RoundedSprite(12);
            innerImage.type = Image.Type.Sliced;
            innerImage.color = UiTheme.Background;
            innerImage.raycastTarget = false;
        }

        if (fillImage != null)
        {
            fillImage.sprite = UiTheme.RoundedSprite(8);
            fillImage.type = Image.Type.Sliced;
        }

        if (label != null) label.fontStyle = FontStyle.Bold;

        colors = new Gradient();
        colors.SetKeys(
            new[]
            {
                new GradientColorKey(UiTheme.Yellow, 0f),
                new GradientColorKey(new Color(1f, 0.6f, 0.15f), 0.55f),
                new GradientColorKey(UiTheme.Danger, 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        Apply();
    }

    private static Gradient DefaultGradient()
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.10f, 0.95f, 1.00f), 0f),
                new GradientColorKey(new Color(1.00f, 0.80f, 0.15f), 0.55f),
                new GradientColorKey(new Color(1.00f, 0.15f, 0.35f), 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return gradient;
    }
}
