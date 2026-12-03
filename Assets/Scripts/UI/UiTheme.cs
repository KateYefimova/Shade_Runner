using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class UiTheme
{
    public static readonly Color Background = new Color32(13, 15, 20, 255);
    public static readonly Color Card = new Color32(24, 27, 35, 250);
    public static readonly Color Yellow = new Color32(255, 212, 59, 255);
    public static readonly Color Cream = new Color32(245, 239, 227, 255);
    public static readonly Color Muted = new Color32(154, 160, 172, 255);
    public static readonly Color Track = new Color32(42, 46, 56, 255);
    public static readonly Color Danger = new Color32(255, 107, 90, 255);
    public static readonly Color Glow = new Color32(38, 36, 26, 255);

    private static readonly Dictionary<int, Sprite> rounded = new Dictionary<int, Sprite>();
    private static Sprite circle;

    public static void Apply(Transform root) => Apply(root, Yellow);

    public static void Apply(Transform root, Color titleColor)
    {
        foreach (Outline outline in root.GetComponentsInChildren<Outline>(true))
            outline.enabled = false;

        foreach (Image image in root.GetComponentsInChildren<Image>(true))
            StyleImage(image);

        foreach (Button button in root.GetComponentsInChildren<Button>(true))
            StyleButton(button);

        foreach (Text text in root.GetComponentsInChildren<Text>(true))
            StyleText(text, titleColor);
    }

    public static void StyleButton(Button button)
    {
        if (button.GetComponent<ThemedButton>() != null) return;

        var border = button.targetGraphic as Image;
        if (border == null) return;

        border.sprite = RoundedSprite(14);
        border.type = Image.Type.Sliced;
        border.color = Yellow;

        RectTransform fillRect = UiFactory.CreateRect("ThemeFill", button.transform);
        fillRect.SetAsFirstSibling();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        fillRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        Image fill = fillRect.gameObject.AddComponent<Image>();
        fill.sprite = RoundedSprite(12);
        fill.type = Image.Type.Sliced;
        fill.raycastTarget = false;

        Text label = button.GetComponentInChildren<Text>(true);
        if (label != null) label.fontStyle = FontStyle.Bold;

        button.transition = Selectable.Transition.None;
        button.gameObject.AddComponent<ThemedButton>().Init(fill, label);
    }

    public static void Frame(Image border)
    {
        foreach (Outline outline in border.GetComponents<Outline>())
            outline.enabled = false;

        border.sprite = RoundedSprite(12);
        border.type = Image.Type.Sliced;
        border.color = Yellow;

        RectTransform inner = UiFactory.CreateRect("ThemeFill", border.transform);
        inner.SetAsFirstSibling();
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(3f, 3f);
        inner.offsetMax = new Vector2(-3f, -3f);
        inner.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        Image fill = inner.gameObject.AddComponent<Image>();
        fill.sprite = RoundedSprite(10);
        fill.type = Image.Type.Sliced;
        fill.color = Background;
        fill.raycastTarget = false;
    }

    private static void StyleImage(Image image)
    {
        if (image.sprite != null || image.GetComponent<Selectable>() != null) return;
        if (image.GetComponentInParent<Selectable>(true) != null) return;

        RectTransform rect = image.rectTransform;
        bool fullScreen = rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one &&
                          rect.sizeDelta.sqrMagnitude < 1f && image.transform.parent != null &&
                          image.transform.parent.GetComponent<Canvas>() != null;

        if (fullScreen)
        {
            Color c = Background;
            c.a = image.color.a >= 0.99f ? 1f : 0.82f;
            image.color = c;
            return;
        }

        image.sprite = RoundedSprite(18);
        image.type = Image.Type.Sliced;
        image.color = Card;
    }

    private static void StyleText(Text text, Color titleColor)
    {
        if (text.GetComponentInParent<Button>(true) != null)
        {
            text.color = Cream;
            return;
        }

        if (text.GetComponentInParent<Slider>(true) != null) return;

        if (text.fontSize >= 50)
        {
            text.color = titleColor;
            text.fontStyle = FontStyle.Bold;
            if (text.text == "SHADE RUNNER")
            {
                text.supportRichText = true;
                text.text = "<color=#F5EFE3>SHADE</color> RUNNER";
            }
        }
        else if (text.name == "Subtitle" || text.fontSize <= 22)
            text.color = Muted;
        else
            text.color = Cream;
    }

    public static Sprite RoundedSprite(int radius)
    {
        if (rounded.TryGetValue(radius, out Sprite sprite)) return sprite;

        int size = radius * 2 + 4;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        float r = radius;

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - r));
                float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - r));
                float alpha = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }

        texture.SetPixels(pixels);
        texture.Apply();
        var border = new Vector4(radius + 1, radius + 1, radius + 1, radius + 1);
        sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        rounded[radius] = sprite;
        return sprite;
    }

    public static Sprite CircleSprite()
    {
        if (circle != null) return circle;

        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        float radius = size * 0.5f;

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d));
            }

        texture.SetPixels(pixels);
        texture.Apply();
        circle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return circle;
    }
}
