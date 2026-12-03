using UnityEngine;

public class SwitchSequence : DoorController, IResettable
{
    [SerializeField] private SequenceSwitch[] order;

    [Header("Sounds")]
    [SerializeField] private AudioClip correctSound;
    [SerializeField] private AudioClip wrongSound;
    [SerializeField] private AudioClip solvedSound;

    private AudioSource audioSource;
    private int progress;

    public bool CodeKnown { get; private set; }
    public bool IsSolved => progress >= order.Length;
    public string Code { get; private set; }
    public string Progress => progress + "/" + order.Length;
    public override string Requirement => "перемикачі в правильному порядку";

    protected override void Awake()
    {
        base.Awake();
        audioSource = SfxSource.Create(gameObject);

        string[] names = new string[order.Length];
        for (int i = 0; i < order.Length; i++)
            names[i] = order[i].ColorName;
        Code = string.Join(" → ", names);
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
            ResetState();
            audioSource.PlayClip(wrongSound);
            return;
        }

        pressed.SetLit(true);
        progress++;

        if (IsSolved)
        {
            SetDoorsActive(true);
            audioSource.PlayClip(solvedSound);
        }
        else
        {
            audioSource.PlayClip(correctSound);
        }
    }

    // код гравець уже бачив, тому після рестарту його не ховаємо
    public void ResetState()
    {
        progress = 0;
        foreach (SequenceSwitch sw in order)
            sw.SetLit(false);
    }
}
