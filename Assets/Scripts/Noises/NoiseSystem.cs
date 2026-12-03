using System.Collections.Generic;
using UnityEngine;

// Хто може почути шум. Зараз це GuardChase.
public interface INoiseListener
{
    Vector2 Position { get; }
    void HearNoise(Vector2 position);
}

// Єдина точка, через яку будь-яке джерело шуму (шумна поверхня, приманка)
// сповіщає охоронців. Джерело не знає про охоронців, охоронець не знає про джерела.
public static class NoiseSystem
{
    private static readonly List<INoiseListener> listeners = new List<INoiseListener>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        listeners.Clear();
    }

    public static void Register(INoiseListener listener)
    {
        if (listener != null && !listeners.Contains(listener))
            listeners.Add(listener);
    }

    public static void Unregister(INoiseListener listener)
    {
        listeners.Remove(listener);
    }

    // radius: у межах цієї відстані охоронці чують шум.
    public static void Emit(Vector2 position, float radius, bool showPulse = true)
    {
        if (radius <= 0f || !GameManager.IsGameplayActive)
            return;

        if (showPulse)
            NoisePulse.Spawn(position, radius);

        for (int i = listeners.Count - 1; i >= 0; i--)
        {
            INoiseListener listener = listeners[i];

            if (Vector2.Distance(listener.Position, position) <= radius)
                listener.HearNoise(position);
        }
    }
}