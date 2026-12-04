using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static bool IsGameplayActive => Instance == null || Instance.Model.IsPlaying;

    [SerializeField] private string menuSceneName = "MainMenu";
    [SerializeField] private float pathHintDuration = 8f;

    public GameSessionModel Model { get; } = new GameSessionModel();
    public bool IsGameOver => Model.IsFinished;
    public bool HasMenu => Application.CanStreamedLevelBeLoaded(menuSceneName);
    public bool HasNextLevel => NextSceneIndex >= 0;

    private static int NextSceneIndex
    {
        get
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            return next > 0 && next < SceneManager.sceneCountInBuildSettings ? next : -1;
        }
    }

    private readonly List<IAlarmSource> alarmSources = new List<IAlarmSource>();
    private readonly List<IInteractionHintSource> hintSources = new List<IInteractionHintSource>();
    private readonly List<IExposureSource> exposureSources = new List<IExposureSource>();
    private readonly List<IStaminaSource> staminaSources = new List<IStaminaSource>();
    private readonly List<ILureSource> lureSources = new List<ILureSource>();
    private float pathHintTimeLeft;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        CollectSources();

        Camera main = Camera.main;
        if (main != null && main.GetComponent<CameraFlyby>() == null)
            main.gameObject.AddComponent<CameraFlyby>();
    }

    public bool BeginIntro()
    {
        if (Model.State != GameState.Playing || Model.AttemptTime > 0f) return false;

        Model.SetState(GameState.Intro);
        Time.timeScale = 0f;
        return true;
    }

    public void EndIntro()
    {
        if (Model.State != GameState.Intro) return;

        Time.timeScale = 1f;
        Model.SetState(GameState.Playing);
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;
        Time.timeScale = 1f;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) Pause();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame) TogglePause();
            if (kb.rKey.wasPressedThisFrame) Restart();
            if (kb.hKey.wasPressedThisFrame) RequestPathHint();
        }

        if (!Model.IsPlaying) return;

        Model.AddTime(Time.deltaTime);
        UpdatePathHint();
        PollSources();
    }

    public void RequestPathHint()
    {
        if (!Model.IsPlaying) return;

        pathHintTimeLeft = pathHintDuration;
        Model.SetPathHint(true);
    }

    private void UpdatePathHint()
    {
        if (!Model.PathHintActive) return;

        pathHintTimeLeft -= Time.deltaTime;
        if (pathHintTimeLeft <= 0f)
            Model.SetPathHint(false);
    }

    public void Pause()
    {
        if (!Model.IsPlaying) return;

        Model.SetState(GameState.Paused);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        if (Model.State != GameState.Paused) return;

        Time.timeScale = 1f;
        Model.SetState(GameState.Playing);
    }

    public void TogglePause()
    {
        if (Model.State == GameState.Paused) Resume();
        else Pause();
    }

    public void Win()
    {
        if (Model.IsFinished) return;

        Model.SetHint(string.Empty);
        Model.SetPathHint(false);
        Model.SetResult(BuildResult(true));
        Model.SetState(GameState.Won);
        Time.timeScale = 0f;
    }

    public void Lose(LoseReason reason = LoseReason.Caught)
    {
        if (Model.IsFinished) return;

        if (alarmSources.Count > 0)
        {
            float alarm = ReadAlarm();
            Model.SetAlarm(alarm);
            if (reason == LoseReason.Caught && alarm >= 1f)
                reason = LoseReason.MaxAlarm;
        }

        Model.SetHint(string.Empty);
        Model.SetPathHint(false);
        Model.SetResult(BuildResult(false));
        Model.SetState(GameState.Lost, reason);
        Time.timeScale = 0f;
    }

    public void Restart()
    {
        if (Model.State == GameState.Intro) return;

        ScreenFader.Run(RestartNow);
    }

    private void RestartNow()
    {
        Time.timeScale = 1f;

        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb is IResettable resettable)
                resettable.ResetState();
        }

        Physics2D.SyncTransforms();
        Model.ResetForNewAttempt();
    }

    private AttemptResult BuildResult(bool won)
    {
        string key = "best_time_" + SceneManager.GetActiveScene().name;
        float best = PlayerPrefs.GetFloat(key, 0f);
        bool isNewBest = false;
        int stars = 0;

        if (won)
        {
            stars = 3;
            if (Model.MaxAlarm > 0.01f) stars--;
            if (Model.PathHintsUsed > 0) stars--;
            if (DataPickup.Total > 0 && DataPickup.Found == DataPickup.Total)
                stars = Mathf.Min(3, stars + 1);

            if (best <= 0f || Model.AttemptTime < best)
            {
                best = Model.AttemptTime;
                isNewBest = true;
                PlayerPrefs.SetFloat(key, best);
                PlayerPrefs.Save();
            }
        }

        return new AttemptResult(won, Model.AttemptTime, Model.Attempt, Model.MaxAlarm,
            Model.PathHintsUsed, Mathf.Max(stars, won ? 1 : 0), best, isNewBest);
    }

    public void ExitToMenu()
    {
        if (!HasMenu) return;

        ScreenFader.Run(() =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuSceneName);
        });
    }

    public void LoadNextLevel()
    {
        int next = NextSceneIndex;
        if (next < 0) return;

        ScreenFader.Run(() =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(next);
        });
    }
    
    private void CollectSources()
    {
        MonoBehaviour[] sceneBehaviours =
            FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);

        foreach (MonoBehaviour behaviour in sceneBehaviours)
        {
            if (behaviour is IAlarmSource alarm)
                alarmSources.Add(alarm);

            if (behaviour is IInteractionHintSource hint)
                hintSources.Add(hint);

            if (behaviour is IExposureSource exposure)
                exposureSources.Add(exposure);

            if (behaviour is IStaminaSource stamina)
                staminaSources.Add(stamina);

            if (behaviour is ILureSource lure)
                lureSources.Add(lure);
        }
    }


    private void PollSources()
    {
        if (!PollAlarm()) return;

        PollExposure();
        PollStamina();
        PollLures();
        PollInteractionHint();
    }

    private bool PollAlarm()
    {
        if (alarmSources.Count == 0)
            return true;

        Model.SetAlarm(ReadAlarm());

        if (Model.Alarm >= 1f)
        {
            Lose(LoseReason.MaxAlarm);
            return false;
        }

        return true;
    }

    private void PollExposure()
    {
        bool exposed = false;
        bool inShadow = false;

        foreach (IExposureSource exposure in exposureSources)
        {
            if (exposure is Object obj && obj == null) continue;

            if (exposure.IsExposed) exposed = true;
            if (exposure.IsInShadow) inShadow = true;
        }

        Model.SetExposure(exposed, inShadow && !exposed);
    }

    private void PollStamina()
    {
        foreach (IStaminaSource stamina in staminaSources)
        {
            if (stamina is Object obj && obj == null) continue;

            Model.SetStamina(stamina.Stamina, stamina.IsExhausted);
            break;
        }
    }

    private void PollLures()
    {
        foreach (ILureSource lure in lureSources)
        {
            if (lure is Object obj && obj == null) continue;

            Model.SetLures(lure.LuresLeft, lure.MaxLures);
            break;
        }
    }

    private void PollInteractionHint()
    {
        if (hintSources.Count == 0) return;

        IInteractionHintSource source = ReadHintSource();
        Model.SetHint(source?.CurrentHint, source?.CurrentHintTarget);
    }

    private float ReadAlarm()
    {
        float max = 0f;
        foreach (IAlarmSource source in alarmSources)
        {
            if (source is Object obj && obj == null) continue;
            max = Mathf.Max(max, source.CurrentAlarm);
        }
        return max;
    }

    private IInteractionHintSource ReadHintSource()
    {
        foreach (IInteractionHintSource source in hintSources)
        {
            if (source is Object obj && obj == null) continue;
            if (!string.IsNullOrEmpty(source.CurrentHint)) return source;
        }
        return null;
    }
}
