using System;

public class GameHudPresenter : IDisposable
{
    private readonly GameSessionModel model;
    private readonly GameHudView view;
    private readonly GameManager game;
    private GameState lastState;

    public GameHudPresenter(GameSessionModel model, GameHudView view, GameManager game)
    {
        this.model = model;
        this.view = view;
        this.game = game;

        model.StateChanged += OnStateChanged;
        model.AlarmChanged += OnAlarmChanged;
        model.HintChanged += OnHintChanged;
        model.AttemptStarted += OnAttemptStarted;
        model.PathHintChanged += view.SetPathHint;
        model.ExposureChanged += OnExposureChanged;
        model.StaminaChanged += OnStaminaChanged;
        model.LuresChanged += view.SetLures;

        view.PauseClicked += game.Pause;
        view.ResumeClicked += game.Resume;
        view.RestartClicked += game.Restart;
        view.MenuClicked += game.ExitToMenu;
        view.NextLevelClicked += game.LoadNextLevel;

        view.SetMenuAvailable(game.HasMenu);
        view.SetNextLevelAvailable(game.HasNextLevel);
        view.SetAlarm(model.Alarm, true);
        OnExposureChanged();
        OnStaminaChanged();
        lastState = model.State;
        OnStateChanged(model.State);
        view.SetLures(model.LuresLeft, model.MaxLures);
        if (model.IsPlaying) view.ShowControls(5f, 1f);
    }

    public void Dispose()
    {
        model.StateChanged -= OnStateChanged;
        model.AlarmChanged -= OnAlarmChanged;
        model.HintChanged -= OnHintChanged;
        model.AttemptStarted -= OnAttemptStarted;
        model.PathHintChanged -= view.SetPathHint;
        model.ExposureChanged -= OnExposureChanged;
        model.StaminaChanged -= OnStaminaChanged;
        model.LuresChanged -= view.SetLures;

        view.PauseClicked -= game.Pause;
        view.ResumeClicked -= game.Resume;
        view.RestartClicked -= game.Restart;
        view.MenuClicked -= game.ExitToMenu;
        view.NextLevelClicked -= game.LoadNextLevel;
    }

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Won || state == GameState.Lost)
            view.SetResult(ResultText(model.LastResult), model.LastResult.Stars, model.LastResult.Won);

        view.ShowState(state, DefeatText(model.LoseReason));
        view.SetHint(state == GameState.Playing ? model.InteractionHint : string.Empty, model.HintTarget);

        if (state == GameState.Intro) view.HideControls();
        else if (lastState == GameState.Intro && state == GameState.Playing) view.ShowControls(5f, 1f);
        lastState = state;
    }

    private void OnAlarmChanged(float value) => view.SetAlarm(value);

    private void OnExposureChanged() => view.SetExposure(model.IsExposed, model.IsInShadow);

    private void OnStaminaChanged() => view.SetStamina(model.Stamina, model.StaminaExhausted);

    private void OnHintChanged(string hint)
    {
        if (model.IsPlaying) view.SetHint(hint, model.HintTarget);
    }

    private void OnAttemptStarted() => view.SetAlarm(model.Alarm, true);

    private static string ResultText(AttemptResult result)
    {
        string text = $"Час: {FormatTime(result.Time)}     Спроба: {result.Attempt}\n" +
                      $"Макс. тривога: {result.MaxAlarm * 100f:0}%     Підказки шляху: {result.PathHints}";

        if (DataPickup.Total > 0)
        {
            text += $"\nЗнайдено даних: {DataPickup.Found}/{DataPickup.Total}";
            if (result.Won && DataPickup.Found == DataPickup.Total)
                text += "  (бонус +1 зірка)";
        }

        if (!result.Won) return text;

        string best = result.IsNewBest
            ? "<color=#FFD24A>Новий рекорд!</color>"
            : $"Рекорд: {FormatTime(result.BestTime)}";
        return text + "\n" + best;
    }

    private static string FormatTime(float seconds)
    {
        int minutes = (int)(seconds / 60f);
        return $"{minutes:00}:{seconds - minutes * 60f:00.0}";
    }

    private static string DefeatText(LoseReason reason) => reason switch
    {
        LoseReason.Caught => "Охоронець схопив вас",
        LoseReason.MaxAlarm => "Тривога досягла максимуму",
        _ => string.Empty
    };
}
