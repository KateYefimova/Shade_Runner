using UnityEngine;

[RequireComponent(typeof(PlayerStatus))]
public class LightExposure : MonoBehaviour, IAlarmSource, IExposureSource, IResettable
{
    [SerializeField] private float decayPerSecond = 0.2f;

    private PlayerStatus status;
    private ContactFilter2D occluders;
    private readonly RaycastHit2D[] buffer = new RaycastHit2D[8];
    private float alarm;

    public float CurrentAlarm => alarm;
    public bool IsExposed { get; private set; }
    public bool IsInShadow => status != null && status.IsInShadow;

    private void Awake()
    {
        status = GetComponent<PlayerStatus>();

        int ignored = LayerMask.GetMask("Player", "Guard", "UI", "Ignore Raycast");
        occluders = new ContactFilter2D { useTriggers = false };
        occluders.SetLayerMask(~ignored);
    }

    private void Update()
    {
        if (!GameManager.IsGameplayActive) return;

        float rise = 0f;
        bool exposed = false;

        Vector2 position = transform.position;
        foreach (StealthLight light in StealthLight.Active)
        {
            bool lit = !status.IsInShadow && light.IsDangerous && light.Illuminates(position, occluders, buffer, transform);
            light.SetAlert(lit);
            if (!lit) continue;

            exposed = true;
            if (light.Kind == StealthLightKind.SecurityLamp)
                rise = Mathf.Max(rise, light.AlarmPerSecond);
        }

        IsExposed = exposed;
        alarm = rise > 0f
            ? Mathf.Min(1f, alarm + rise * Time.deltaTime)
            : Mathf.Max(0f, alarm - decayPerSecond * Time.deltaTime);
    }

    public void ResetState()
    {
        foreach (StealthLight light in StealthLight.Active)
            light.SetAlert(false);

        alarm = 0f;
        IsExposed = false;
    }
}
