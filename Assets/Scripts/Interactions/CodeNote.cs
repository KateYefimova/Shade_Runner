using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CodeNote : MonoBehaviour, IInteractable
{
    [SerializeField] private SwitchSequence sequence;
    [SerializeField] private AudioClip readSound;

    private AudioSource audioSource;

    public Transform HintAnchor => transform;

    private void Awake()
    {
        audioSource = SfxSource.Create(gameObject);
    }

    public bool CanInteract(PlayerInteraction player) => true;

    public bool IsLocked(PlayerInteraction player) => sequence.CodeKnown;

    public string GetActionHint(PlayerInteraction player) =>
        sequence.CodeKnown ? "Журнал охорони: " + sequence.Code : "Прочитати журнал охорони";

    public void Interact(PlayerInteraction player)
    {
        if (sequence.CodeKnown)
            return;

        sequence.RevealCode();
        if (readSound != null)
            audioSource.PlayOneShot(readSound);
    }
}
