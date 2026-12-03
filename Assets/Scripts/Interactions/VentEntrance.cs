using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class VentEntrance : MonoBehaviour, IInteractable
{
    [SerializeField] private VentEntrance exit;
    [SerializeField] private float crawlTime = 1.5f;
    [SerializeField] private AudioClip crawlSound;

    private AudioSource audioSource;

    public Transform HintAnchor => transform;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        audioSource = SfxSource.Create(gameObject);
    }

    public bool CanInteract(PlayerInteraction player) => exit != null && !player.IsCrawling;

    public bool IsLocked(PlayerInteraction player) => false;

    public string GetActionHint(PlayerInteraction player) => "Пролізти вентиляцією";

    public void Interact(PlayerInteraction player)
    {
        player.CrawlTo(exit.transform.position, crawlTime);
        exit.PlayCrawl();
        PlayCrawl();
    }

    private void PlayCrawl()
    {
        if (crawlSound != null)
            audioSource.PlayOneShot(crawlSound);
    }
}
