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
}
