using UnityEngine;

public interface IAlarmSource
{
    float CurrentAlarm { get; }
}

public interface IInteractionHintSource
{
    string CurrentHint { get; }
    Transform CurrentHintTarget { get; }
}

public interface IExposureSource
{
    bool IsExposed { get; }
    bool IsInShadow { get; }
}

public interface IStaminaSource
{
    float Stamina { get; }
    bool IsExhausted { get; }
}

public interface ILureSource
{
    int LuresLeft { get; }
    int MaxLures { get; }
}
