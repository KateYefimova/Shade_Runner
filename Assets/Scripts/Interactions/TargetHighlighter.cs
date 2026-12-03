using UnityEngine;

public class TargetHighlighter
{
    private readonly Color highlightColor;
    private SpriteRenderer highlighted;
    private Color originalColor;

    public TargetHighlighter(Color highlightColor)
    {
        this.highlightColor = highlightColor;
    }

    public void Highlight(IInteractable target)
    {
        SpriteRenderer sr = target != null
            ? target.HintAnchor.GetComponentInChildren<SpriteRenderer>()
            : null;

        if (sr == highlighted)
            return;

        Clear();

        if (sr != null)
        {
            highlighted = sr;
            originalColor = sr.color;
            sr.color = highlightColor;
        }
    }

    public void Clear()
    {
        if (highlighted != null)
            highlighted.color = originalColor;

        highlighted = null;
    }
}
