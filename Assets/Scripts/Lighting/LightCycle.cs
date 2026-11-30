using UnityEngine;

public class LightCycle : MonoBehaviour, IResettable
{
    [SerializeField] private StealthLight[] lights;
    [SerializeField] private float onTime = 4f;
    [SerializeField] private float offTime = 3f;
    [SerializeField] private float warningTime = 1f;
    [SerializeField] private float startDelay = 0f;
    [SerializeField] private bool startOn = true;
    [SerializeField] private AudioClip switchSound;

    private AudioSource audioSource;
    private float time;
    private bool isOn;
    private bool isWarning;

    public bool IsOn => isOn;
    public float TimeToSwitch { get; private set; }

    private void Awake()
    {
        if (lights == null || lights.Length == 0)
            lights = GetComponentsInChildren<StealthLight>();

        audioSource = SfxSource.Create(gameObject);
        ResetState();
    }

    private void Update()
    {
        time += Time.deltaTime;
        Apply(false);
    }

    private void Apply(bool force)
    {
        float firstPhase = startOn ? onTime : offTime;
        float period = onTime + offTime;
        float phase = Mathf.Repeat(time, period);

        bool inFirst = phase < firstPhase;
        bool on = startOn ? inFirst : !inFirst;
        float phaseEnd = inFirst ? firstPhase : period;
        TimeToSwitch = phaseEnd - phase;
        bool warning = TimeToSwitch <= warningTime;

        if (!force && on == isOn && warning == isWarning) return;

        if (!force && on != isOn && switchSound != null)
            audioSource.PlayOneShot(switchSound);

        isOn = on;
        isWarning = warning;

        foreach (StealthLight light in lights)
        {
            if (light == null) continue;
            light.SetCycleOn(on);
            light.SetFlicker(warning);
        }
    }

    public void ResetState()
    {
        time = -startDelay;
        Apply(true);
    }

    private void OnDrawGizmosSelected()
    {
        if (lights == null) return;

        Gizmos.color = new Color(1f, 0.85f, 0.3f);
        foreach (StealthLight light in lights)
            if (light != null) Gizmos.DrawLine(transform.position, light.transform.position);
    }
}
