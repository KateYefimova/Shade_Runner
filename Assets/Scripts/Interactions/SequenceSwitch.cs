using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SequenceSwitch : MonoBehaviour, IInteractable
{
    [SerializeField] private SwitchSequence sequence;
    [SerializeField] private string colorName = "синій";

    [SerializeField] private SpriteRenderer lamp;
    [SerializeField] private Color offColor = new Color(0.3f, 0.3f, 0.35f);
    [SerializeField] private Color onColor = new Color(0.2f, 1f, 0.5f);

    public string ColorName => colorName;
    public Transform HintAnchor => transform;

    private void Awake()
    {
        SetLit(false);
    }

    public bool CanInteract(PlayerInteraction player) => !sequence.IsSolved;

    public bool IsLocked(PlayerInteraction player) => false;

    public string GetActionHint(PlayerInteraction player)
    {
        string hint = "Натиснути " + colorName + " перемикач";
        if (!sequence.CodeKnown)
            return hint + "  ·  порядок невідомий, шукай журнал охорони";
        return hint + "  ·  код: " + sequence.Code + "  (" + sequence.Progress + ")";
    }

    public void Interact(PlayerInteraction player)
    {
        sequence.Press(this);
    }

    public void SetLit(bool lit)
    {
        if (lamp != null)
            lamp.color = lit ? onColor : offColor;
    }
}
