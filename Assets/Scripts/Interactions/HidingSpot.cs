using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class HidingSpot : MonoBehaviour, IInteractable, IResettable
{
    [SerializeField] private AudioClip enterSound;
    [SerializeField] private AudioClip exitSound;

    private AudioSource audioSource;
    private bool occupied;

    public Transform HintAnchor => transform;

    private void Awake()
    {
        audioSource = SfxSource.Create(gameObject);
    }

    public bool CanInteract(PlayerInteraction player) => !occupied;

    public bool IsLocked(PlayerInteraction player) => false;

    public string GetActionHint(PlayerInteraction player) => "Сховатися в шафі";

    public void Interact(PlayerInteraction player)
    {
        player.EnterHiding(this);
    }

    public void SetOccupied(bool value, bool playSound)
    {
        occupied = value;

        AudioClip clip = value ? enterSound : exitSound;
        if (playSound && clip != null)
            audioSource.PlayOneShot(clip);
    }

    public void ResetState()
    {
        occupied = false;
    }
}
