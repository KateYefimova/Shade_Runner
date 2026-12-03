using UnityEngine;

public class Countdown
{
    public float Remaining { get; private set; }
    public bool IsRunning => Remaining > 0f;
    public int SecondsLeft => Mathf.CeilToInt(Remaining);

    public void Start(float seconds) => Remaining = seconds;

    public void Stop() => Remaining = 0f;

    // true, коли таймер щойно закінчився; secondPassed - коли змінилась ціла секунда
    public bool Tick(float deltaTime, out bool secondPassed)
    {
        secondPassed = false;
        if (!IsRunning)
            return false;

        int before = SecondsLeft;
        Remaining -= deltaTime;

        if (Remaining <= 0f)
        {
            Remaining = 0f;
            return true;
        }

        secondPassed = SecondsLeft != before;
        return false;
    }
}
