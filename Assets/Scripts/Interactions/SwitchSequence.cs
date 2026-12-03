using UnityEngine;

public class SwitchSequence : MonoBehaviour, IDoorController, IResettable
{
    [SerializeField] private DoorInteractable[] controlledDoors;
    [SerializeField] private SequenceSwitch[] order;

    [Header("Sounds")]
    [SerializeField] private AudioClip correctSound;
    [SerializeField] private AudioClip wrongSound;
    [SerializeField] private AudioClip solvedSound;

    private AudioSource audioSource;
    private int progress;

    public bool CodeKnown { get; private set; }
    public bool IsSolved => progress >= order.Length;
    public string Requirement => "перемикачі в правильному порядку";

    public string Code
    {
        get
        {
            string code = "";
            for (int i = 0; i < order.Length; i++)
                code += (i > 0 ? " → " : "") + order[i].ColorName;
            return code;
        }
    }

    public string Progress => progress + "/" + order.Length;

    private void Awake()
    {
        audioSource = SfxSource.Create(gameObject);

        foreach (DoorInteractable door in controlledDoors)
            door.AddController(this, false);
    }

    public void RevealCode()
    {
        CodeKnown = true;
    }

    public void Press(SequenceSwitch pressed)
    {
        if (IsSolved)
            return;

        if (order[progress] != pressed)
        {
            progress = 0;
            SetLamps(false);
            Play(wrongSound);
            return;
        }

        pressed.SetLit(true);
        progress++;

        if (!IsSolved)
        {
            Play(correctSound);
            return;
        }

        foreach (DoorInteractable door in controlledDoors)
            door.SetControllerActive(this, true);
        Play(solvedSound);
    }

    // код гравець уже бачив, тому після рестарту його не ховаємо
    public void ResetState()
    {
        progress = 0;
        SetLamps(false);
    }

    private void SetLamps(bool lit)
    {
        foreach (SequenceSwitch sw in order)
            sw.SetLit(lit);
    }

    private void Play(AudioClip clip)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip);
    }
}
