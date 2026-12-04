using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GameHudView : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] private AlarmBarView alarmBar;
    [SerializeField] private GameObject hintRoot;
    [SerializeField] private Text hintText;
    [SerializeField] private Button pauseButton;
    [SerializeField] private float hintOffset = 0.3f;

    [Header("Pause")]
    [SerializeField] private GameObject pauseScreen;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;

    [Header("Victory")]
    [SerializeField] private GameObject victoryScreen;
    [SerializeField] private Button victoryRestartButton;

    [Header("Defeat")]
    [SerializeField] private GameObject defeatScreen;
    [SerializeField] private Text defeatReasonText;
    [SerializeField] private Button defeatRestartButton;

    [Header("Menu")]
    [SerializeField] private Button[] menuButtons;

    public event Action PauseClicked;
    public event Action ResumeClicked;
    public event Action RestartClicked;
    public event Action MenuClicked;
    public event Action NextLevelClicked;

    private RectTransform hintRect;
    private Vector2 hintDefaultPosition;
    private Transform hintTarget;
    private PlayerInteraction hintPlayer;
    private bool hintBelow;
    private Camera worldCamera;
    private AlarmVignetteView vignette;
    private ResultStatsView victoryStats;
    private ResultStatsView defeatStats;
    private Text pathHintLabel;
    private Text lureCountLabel;
    private Image exposureChip;
    private Text exposureText;
    private GameObject staminaBar;
    private RectTransform staminaFill;
    private Image staminaFillImage;
    private float staminaValue = 1f;
    private bool isPlaying;
    private CanvasGroup controlsHint;
    private GameObject introLabel;
    private Selectable focusTarget;
    private Button nextLevelButton;

    private void Awake()
    {
        hintRect = (RectTransform)hintRoot.transform;
        hintDefaultPosition = hintRect.anchoredPosition;
        worldCamera = Camera.main;
        BuildExtras();
        ApplyTheme();

        Bind(pauseButton, () => PauseClicked?.Invoke());
        Bind(resumeButton, () => ResumeClicked?.Invoke());
        Bind(pauseRestartButton, () => RestartClicked?.Invoke());
        Bind(victoryRestartButton, () => RestartClicked?.Invoke());
        Bind(defeatRestartButton, () => RestartClicked?.Invoke());
        Bind(nextLevelButton, () => NextLevelClicked?.Invoke());

        foreach (Button button in menuButtons)
            Bind(button, () => MenuClicked?.Invoke());
    }

    public void SetMenuAvailable(bool available)
    {
        foreach (Button button in menuButtons)
            if (button != null) button.gameObject.SetActive(available);
    }

    public void SetNextLevelAvailable(bool available)
    {
        nextLevelButton.gameObject.SetActive(available);
    }

    public void SetAlarm(float value, bool instant = false)
    {
        alarmBar.SetValue(value, instant);
        vignette.SetAlarm(value);
    }

    public void SetExposure(bool exposed, bool inShadow)
    {
        if (exposed)
        {
            exposureText.text = "НЕБЕЗПЕКА";
            exposureText.color = UiTheme.Background;
            exposureChip.color = UiTheme.Danger;
        }
        else if (inShadow)
        {
            exposureText.text = "В ТІНІ";
            exposureText.color = new Color(0.62f, 0.68f, 0.95f);
            exposureChip.color = new Color(0.02f, 0.02f, 0.05f, 0.9f);
        }
        else
        {
            exposureText.text = "ПОМІТНИЙ";
            exposureText.color = UiTheme.Cream;
            exposureChip.color = UiTheme.Card;
        }
    }

    public void SetStamina(float value, bool exhausted)
    {
        staminaValue = value;
        staminaFill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        staminaFillImage.color = exhausted ? new Color(1f, 0.35f, 0.3f) : new Color(0.4f, 0.85f, 1f);
        UpdateStaminaVisibility();
    }
    public void SetLures(int current, int max)
    {
        lureCountLabel.text = $"Приманки: {current}/{max}";
    }

    private void UpdateStaminaVisibility()
    {
        staminaBar.SetActive(isPlaying && staminaValue < 0.999f);
    }

    public void SetPathHint(bool active)
    {
        pathHintLabel.text = active ? "Шлях до виходу показано" : "[H]  шлях до виходу  (-1 зірка)";
        pathHintLabel.color = active ? new Color(0.1f, 0.95f, 1f) : new Color(0.7f, 0.75f, 0.85f, 0.8f);
    }

    public void SetResult(string text, int stars, bool won)
    {
        ResultStatsView stats = won ? victoryStats : defeatStats;
        stats.Show(text, stars, won);
    }

    public void SetHint(string hint, Transform target = null)
    {
        bool visible = !string.IsNullOrEmpty(hint);
        hintRoot.SetActive(visible);
        hintTarget = visible ? target : null;

        if (!visible) return;

        hintText.text = hint;
        FitHintToText();
        if (hintTarget == null)
            hintRect.anchoredPosition = hintDefaultPosition;
        else
            FollowHintTarget();
    }

    private void Update()
    {
        if (focusTarget != null) UiSelection.KeepFocus(focusTarget);
    }

    public void ShowControls(float holdTime, float fadeTime)
    {
        StopAllCoroutines();
        StartCoroutine(FadeControls(holdTime, fadeTime));
    }

    public void HideControls()
    {
        StopAllCoroutines();
        controlsHint.alpha = 0f;
    }

    private IEnumerator FadeControls(float holdTime, float fadeTime)
    {
        controlsHint.alpha = 1f;
        yield return new WaitForSecondsRealtime(holdTime);

        for (float time = 0f; time < fadeTime; time += Time.unscaledDeltaTime)
        {
            controlsHint.alpha = 1f - time / fadeTime;
            yield return null;
        }
        controlsHint.alpha = 0f;
    }

    private void LateUpdate()
    {
        if (hintTarget != null)
            FollowHintTarget();
    }

    private void FollowHintTarget()
    {
        if (worldCamera == null) worldCamera = Camera.main;
        if (worldCamera == null) return;

        Bounds bounds = new Bounds(hintTarget.position, Vector3.zero);
        Renderer targetRenderer = hintTarget.GetComponentInChildren<Renderer>();
        if (targetRenderer != null)
            bounds = targetRenderer.bounds;

        bool showBelow = IsPlayerAbove(bounds);
        Vector3 anchor = showBelow
            ? new Vector3(bounds.center.x, bounds.min.y - hintOffset, 0f)
            : new Vector3(bounds.center.x, bounds.max.y + hintOffset, 0f);

        Vector3 screen = worldCamera.WorldToScreenPoint(anchor);
        Vector2 size = Vector2.Scale(hintRect.rect.size, hintRect.lossyScale);
        if (showBelow)
            screen.y -= size.y;

        float half = size.x * 0.5f;
        screen.x = Mathf.Clamp(screen.x, half, Screen.width - half);
        screen.y = Mathf.Clamp(screen.y, 0f, Screen.height - size.y);
        hintRect.position = screen;
    }

    private bool IsPlayerAbove(Bounds targetBounds)
    {
        if (hintPlayer == null)
            hintPlayer = FindFirstObjectByType<PlayerInteraction>();

        if (hintPlayer == null)
            return false;

        const float margin = 0.15f;
        float dy = hintPlayer.transform.position.y - targetBounds.center.y;
        if (dy > margin) hintBelow = true;
        else if (dy < -margin) hintBelow = false;
        return hintBelow;
    }

    private void FitHintToText()
    {
        RectTransform textRect = hintText.rectTransform;
        float padding = -textRect.sizeDelta.x;
        float width = Mathf.Ceil(hintText.preferredWidth) + padding;
        hintRect.sizeDelta = new Vector2(width, hintRect.sizeDelta.y);
    }

    public void ShowState(GameState state, string defeatReason)
    {
        pauseScreen.SetActive(state == GameState.Paused);
        victoryScreen.SetActive(state == GameState.Won);
        defeatScreen.SetActive(state == GameState.Lost);
        pauseButton.gameObject.SetActive(state == GameState.Playing);
        pathHintLabel.gameObject.SetActive(state == GameState.Playing);
        exposureChip.gameObject.SetActive(state == GameState.Playing);
        isPlaying = state == GameState.Playing;
        UpdateStaminaVisibility();
        vignette.SetVisible(state == GameState.Playing);
        introLabel.SetActive(state == GameState.Intro);
        alarmBar.gameObject.SetActive(state != GameState.Intro);
        defeatReasonText.text = defeatReason;

        focusTarget = state switch
        {
            GameState.Paused => resumeButton,
            GameState.Won => nextLevelButton.gameObject.activeSelf ? nextLevelButton : victoryRestartButton,
            GameState.Lost => defeatRestartButton,
            _ => null
        };

        if (focusTarget != null) UiSelection.Focus(focusTarget);
        else UiSelection.Clear();
    }

    private void ApplyTheme()
    {
        UiTheme.Apply(pauseScreen.transform);
        UiTheme.Apply(victoryScreen.transform);
        UiTheme.Apply(defeatScreen.transform, UiTheme.Danger);
        UiTheme.StyleButton(pauseButton);
        alarmBar.ApplyTheme();

        Image hintImage = hintRoot.GetComponent<Image>();
        if (hintImage != null) UiTheme.Frame(hintImage);
        hintText.color = UiTheme.Cream;
        hintText.fontStyle = FontStyle.Bold;
    }

    private void BuildExtras()
    {
        vignette = gameObject.AddComponent<AlarmVignetteView>();
        vignette.Build(transform);

        victoryStats = BuildStats(victoryScreen);
        nextLevelButton = CloneButton(victoryRestartButton, "NextLevelButton", "Наступний рівень");
        defeatStats = BuildStats(defeatScreen);

        pathHintLabel = UiFactory.CreateText(hintRoot.transform.parent, "PathHintLabel", 22, Color.white, TextAnchor.LowerLeft);
        RectTransform rect = pathHintLabel.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(28f, 24f);
        rect.sizeDelta = new Vector2(600f, 40f);
        SetPathHint(false);

        controlsHint = BuildControlsHint(hintRoot.transform.parent);
        lureCountLabel = UiFactory.CreateText(
            hintRoot.transform.parent,
            "LureCountLabel",
            22,
            UiTheme.Cream,
            TextAnchor.MiddleRight);

        RectTransform lureRect = lureCountLabel.rectTransform;
        lureRect.anchorMin = lureRect.anchorMax = new Vector2(1f, 0f);
        lureRect.pivot = new Vector2(1f, 0f);
        lureRect.anchoredPosition = new Vector2(-28f, 24f);
        lureRect.sizeDelta = new Vector2(260f, 40f);

        SetLures(3, 3);
        introLabel = BuildIntroLabel(hintRoot.transform.parent);
        BuildExposureChip(alarmBar.transform);
    }

    private void BuildExposureChip(Transform alarmBarTransform)
    {
        var bar = (RectTransform)alarmBarTransform;
        RectTransform chip = UiFactory.CreateRect("ExposureChip", bar.parent);
        chip.anchorMin = chip.anchorMax = bar.anchorMin;
        chip.pivot = new Vector2(0.5f, 1f);
        chip.anchoredPosition = bar.anchoredPosition - new Vector2(0f, bar.sizeDelta.y + 8f);
        chip.sizeDelta = new Vector2(200f, 34f);
        exposureChip = chip.gameObject.AddComponent<Image>();
        exposureChip.raycastTarget = false;
        exposureChip.sprite = UiTheme.RoundedSprite(12);
        exposureChip.type = Image.Type.Sliced;

        exposureText = UiFactory.CreateText(chip, "Text", 20, Color.white, TextAnchor.MiddleCenter);
        exposureText.fontStyle = FontStyle.Bold;
        UiFactory.Stretch(exposureText.rectTransform);
        SetExposure(false, false);

        RectTransform staminaRect = UiFactory.CreateRect("StaminaBar", chip.parent);
        staminaRect.anchorMin = staminaRect.anchorMax = chip.anchorMin;
        staminaRect.pivot = new Vector2(0.5f, 1f);
        staminaRect.anchoredPosition = chip.anchoredPosition - new Vector2(0f, chip.sizeDelta.y + 8f);
        staminaRect.sizeDelta = new Vector2(200f, 10f);
        Image background = staminaRect.gameObject.AddComponent<Image>();
        background.color = new Color(0.04f, 0.03f, 0.09f, 0.75f);
        background.raycastTarget = false;

        staminaFill = UiFactory.CreateRect("Fill", staminaRect);
        staminaFill.anchorMin = Vector2.zero;
        staminaFill.anchorMax = Vector2.one;
        staminaFill.offsetMin = staminaFill.offsetMax = Vector2.zero;
        staminaFillImage = staminaFill.gameObject.AddComponent<Image>();
        staminaFillImage.raycastTarget = false;

        staminaBar = staminaRect.gameObject;
        SetStamina(1f, false);
    }

    private static GameObject BuildIntroLabel(Transform parent)
    {
        RectTransform panel = UiFactory.CreateRect("IntroLabel", parent);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 60f);
        panel.sizeDelta = new Vector2(760f, 56f);
        panel.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.09f, 0.8f);

        Text text = UiFactory.CreateText(panel, "Text", 24, new Color(0.85f, 0.9f, 1f), TextAnchor.MiddleCenter);
        UiFactory.Stretch(text.rectTransform);
        text.text = "Огляд рівня     Пробіл — пропустити";

        panel.gameObject.SetActive(false);
        return panel.gameObject;
    }

    private static CanvasGroup BuildControlsHint(Transform parent)
    {
        RectTransform panel = UiFactory.CreateRect("ControlsHint", parent);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 130f);
        panel.sizeDelta = new Vector2(1560f, 56f);
        panel.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.03f, 0.09f, 0.8f);

        Text text = UiFactory.CreateText(panel, "Text", 24, new Color(0.85f, 0.9f, 1f), TextAnchor.MiddleCenter);
        UiFactory.Stretch(text.rectTransform);
        text.text = "WASD — рух     Shift — тихий крок     Пробіл — біг     Q — крок у тінь     E — дія    H — шлях     Esc — пауза    F - оглушення охоронця   ПКМ - приманка";

        CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        return group;
    }

    private static ResultStatsView BuildStats(GameObject screen)
    {
        VerticalLayoutGroup window = screen.GetComponentInChildren<VerticalLayoutGroup>(true);
        ResultStatsView stats = screen.AddComponent<ResultStatsView>();
        stats.Build(window.transform, 2);
        return stats;
    }

    private static Button CloneButton(Button source, string objectName, string label)
    {
        GameObject copy = Instantiate(source.gameObject, source.transform.parent);
        copy.name = objectName;
        copy.transform.SetSiblingIndex(source.transform.GetSiblingIndex());

        Text text = copy.GetComponentInChildren<Text>();
        if (text != null) text.text = label;

        Button button = copy.GetComponent<Button>();
        button.onClick.RemoveAllListeners();
        return button;
    }

    private static void Bind(Button button, Action action)
    {
        if (button != null) button.onClick.AddListener(() => action());
    }
}
