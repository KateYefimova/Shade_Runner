using System;
using UnityEngine;

public class GameSessionModel
{
    public GameState State { get; private set; } = GameState.Playing;
    public LoseReason LoseReason { get; private set; } = LoseReason.None;
    public float Alarm { get; private set; }
    public string InteractionHint { get; private set; } = string.Empty;
    public Transform HintTarget { get; private set; }

    public int Attempt { get; private set; } = 1;
    public float AttemptTime { get; private set; }
    public float MaxAlarm { get; private set; }
    public int PathHintsUsed { get; private set; }
    public bool PathHintActive { get; private set; }
    public bool IsExposed { get; private set; }
    public bool IsInShadow { get; private set; }
    public float Stamina { get; private set; } = 1f;
    public bool StaminaExhausted { get; private set; }
    public int LuresLeft { get; private set; }
    public int MaxLures { get; private set; }
    public AttemptResult LastResult { get; private set; }

    public bool IsPlaying => State == GameState.Playing;
    public bool IsFinished => State == GameState.Won || State == GameState.Lost;

    public event Action<GameState> StateChanged;
    public event Action<float> AlarmChanged;
    public event Action<string> HintChanged;
    public event Action<bool> PathHintChanged;
    public event Action ExposureChanged;
    public event Action StaminaChanged;
    public event Action<int, int> LuresChanged;
    public event Action AttemptStarted;

    public void SetState(GameState newState, LoseReason reason = LoseReason.None)
    {
        if (State == newState) return;

        State = newState;
        LoseReason = newState == GameState.Lost ? reason : LoseReason.None;
        StateChanged?.Invoke(State);
    }

    public void SetAlarm(float value)
    {
        value = Mathf.Clamp01(value);
        MaxAlarm = Mathf.Max(MaxAlarm, value);
        if (Mathf.Approximately(Alarm, value)) return;

        Alarm = value;
        AlarmChanged?.Invoke(Alarm);
    }

    public void SetHint(string hint, Transform target = null)
    {
        hint ??= string.Empty;
        if (InteractionHint == hint && HintTarget == target) return;

        InteractionHint = hint;
        HintTarget = target;
        HintChanged?.Invoke(InteractionHint);
    }

    public void AddTime(float deltaTime)
    {
        AttemptTime += deltaTime;
    }

    public void SetPathHint(bool active)
    {
        if (active && !PathHintActive) PathHintsUsed++;
        if (PathHintActive == active) return;

        PathHintActive = active;
        PathHintChanged?.Invoke(active);
    }

    public void SetStamina(float value, bool exhausted)
    {
        value = Mathf.Clamp01(value);
        if (Mathf.Approximately(Stamina, value) && StaminaExhausted == exhausted) return;

        Stamina = value;
        StaminaExhausted = exhausted;
        StaminaChanged?.Invoke();
    }
    public void SetLures(int current, int max)
    {
        max = Mathf.Max(0, max);
        current = Mathf.Clamp(current, 0, max);

        if (LuresLeft == current && MaxLures == max)
            return;

        LuresLeft = current;
        MaxLures = max;

        LuresChanged?.Invoke(LuresLeft, MaxLures);
    }

    public void SetExposure(bool exposed, bool inShadow)
    {
        if (IsExposed == exposed && IsInShadow == inShadow) return;

        IsExposed = exposed;
        IsInShadow = inShadow;
        ExposureChanged?.Invoke();
    }

    public void SetResult(AttemptResult result)
    {
        LastResult = result;
    }

    public void ResetForNewAttempt()
    {
        SetPathHint(false);
        SetExposure(false, false);
        SetStamina(1f, false);
        SetAlarm(0f);
        SetHint(string.Empty);

        Attempt++;
        AttemptTime = 0f;
        MaxAlarm = 0f;
        PathHintsUsed = 0;
        SetState(GameState.Playing);
        AttemptStarted?.Invoke();
    }
}
