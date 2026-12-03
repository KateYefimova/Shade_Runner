using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ThemedButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Image fill;
    private Text label;
    private bool hovered;
    private int shownState = -1;

    public void Init(Image fillImage, Text labelText)
    {
        fill = fillImage;
        label = labelText;
        Refresh();
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;

    public void OnPointerExit(PointerEventData eventData) => hovered = false;

    private void OnDisable()
    {
        hovered = false;
        shownState = -1;
    }

    private void Update() => Refresh();

    private void Refresh()
    {
        if (fill == null) return;

        EventSystem events = EventSystem.current;
        bool active = hovered || (events != null && events.currentSelectedGameObject == gameObject);
        int state = active ? 1 : 0;
        if (state == shownState) return;

        shownState = state;
        fill.color = active ? UiTheme.Yellow : UiTheme.Background;
        if (label != null) label.color = active ? UiTheme.Background : UiTheme.Cream;
    }
}
