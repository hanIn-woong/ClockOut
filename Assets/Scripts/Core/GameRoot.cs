using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 게임 전체의 진행 상태를 한곳에서 관리한다.
// 버튼이나 다른 스크립트는 상태를 직접 바꾸지 않고, 이 스크립트의 메서드를 호출한다.
// 화면(패널·버튼)은 모른다. 상태가 바뀌면 StateChanged, 일시정지가 바뀌면 PausedChanged를 알리고,
// 각 화면 스크립트(StartScreen, ClockInScreen, ResultScreen, PauseScreen, PlayAreaView)가 구독해서 자기 화면을 켜고 끈다.
public class GameRoot : MonoBehaviour
{
    public enum GameState { Ready, ClockIn, Playing, Result }

    // 결과 종류. 퇴근 시각에 닿으면 ClockOut, 게이지가 가득 차면 LineStop.
    public enum EndReason { ClockOut, LineStop }

    // RETRY/NEXT DAY로 다시 불러온 씬에서는 시작 화면을 건너뛰고 바로 출근 화면으로 가기 위한 표시.
    // static이라 씬을 다시 불러와도 값이 유지된다.
    private static bool retryPending;

    [Header("메뉴 입력 (일시정지)")]
    [SerializeField] private MenuInput menuInput;

    [Header("포커스")]
    [SerializeField] private bool pauseOnFocusLoss = true; // 창이 포커스를 잃으면 근무 중일 때 자동으로 일시정지

    // 다른 스크립트(부품, 판정 등)는 이 값을 읽기만 한다.
    public GameState State { get; private set; }
    public EndReason Reason { get; private set; }
    public bool IsPaused { get; private set; }

    // 일시정지 중에는 근무가 멈춘 것으로 본다. 벨트·시계·작업 키 입력이 모두 멈춘다.
    public bool IsPlaying => State == GameState.Playing && !IsPaused;

    // 상태가 바뀔 때 한 번 발생한다. 화면 스크립트는 이 이벤트를 받을 때만 갱신한다.
    public event Action<GameState> StateChanged;

    // 일시정지가 켜지거나 꺼질 때 한 번 발생한다. 인자는 일시정지 여부. 일시정지 화면이 구독한다.
    public event Action<bool> PausedChanged;

    // EndGame은 다음 Update에서 결과로 넘어간다. 판정 이벤트 처리 중에 상태를 바꾸면
    // 마지막 판정이 결과 화면의 집계에 빠지기 때문이다.
    private bool endPending;

    private void Awake()
    {
        // 시작 화면으로 들어온 경우(처음 실행, TITLE)에는 저장 파일의 주간 진행으로 맞춘다. RETRY는 메모리의 요일을 유지한다.
        if (!retryPending) SaveSystem.ReloadWeek();
    }

    // 일시정지 키는 MenuInput이 알려 준다. 키보드 Esc인지 패드 Start인지는 여기서 모른다.
    private void OnEnable()
    {
        if (menuInput == null)
        {
            Debug.LogError("[GameRoot] MenuInput이 연결되지 않았습니다. 일시정지 입력이 동작하지 않습니다.", this);
            return;
        }
        menuInput.PausePressed += OnPausePressed;
        InputDeviceWatcher.ActiveDeviceLost += OnActiveDeviceLost;
    }

    private void OnDisable()
    {
        if (menuInput != null) menuInput.PausePressed -= OnPausePressed;
        InputDeviceWatcher.ActiveDeviceLost -= OnActiveDeviceLost; // static 이벤트라 꼭 풀어야 한다
    }

    // 근무 중 쓰던 패드가 빠지면 일시정지한다 (창 포커스를 잃을 때와 같은 조건).
    private void OnActiveDeviceLost()
    {
        if (State != GameState.Playing || IsPaused) return;
        TogglePause();
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    private bool wasFullscreen; // 지난 프레임의 브라우저 전체화면 여부
#endif

    private void Start()
    {
        if (retryPending)
        {
            retryPending = false;
            SetState(GameState.ClockIn);
        }
        else
        {
            SetState(GameState.Ready);
        }
    }

    private void Update()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // 웹: 전체화면에서 Esc를 누르면 브라우저가 키를 가져가 전체화면만 풀리고 게임에는 키가 오지 않는다.
        // 그래서 근무 중 전체화면이 풀린 것을 일시정지 입력으로 본다.
        bool fullscreen = Screen.fullScreen;
        if (wasFullscreen && !fullscreen && State == GameState.Playing && !IsPaused) TogglePause();
        wasFullscreen = fullscreen;
#endif
        if (endPending)
        {
            endPending = false;
            SetState(GameState.Result);
            return;
        }
    }

    // 일시정지 입력(Esc / 패드 Start): 근무 중에만 일시정지와 해제를 번갈아 한다 (TogglePause가 상태를 확인).
    private void OnPausePressed()
    {
        if (UiModal.IsBlocking) return; // 창 위에서 누른 Esc / Start는 창이 처리한다
        TogglePause();
    }

    // 창이 포커스를 잃으면(다른 창으로 이동, Alt+Tab 등) 근무 중일 때 일시정지한다.
    // 자리를 비운 동안 벨트·이벤트·근무 시계가 흘러가지 않게 하고, 돌아와서 RESUME으로 직접 재개한다.
    // 시작·결과 화면과 이미 일시정지 중일 때는 아무것도 하지 않는다.
    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus) InputDeviceWatcher.EnableAllGamepads();
        if (hasFocus || !pauseOnFocusLoss) return;
        if (State != GameState.Playing || IsPaused) return;

        TogglePause();
    }

    // 이어하기: 저장된 주의 난이도로 바로 출근 화면으로 간다.
    // 여기서 Save()를 부르지 않는다. 부르면 새 주의 빈 진행이 파일에 써져, 첫 퇴근 전에 꺼도 원래 주가 남는다는 규칙이 깨진다.
    public void OnContinueButton()
    {
        if (State != GameState.Ready || !WeekProgress.HasProgress) return;
        GameSettings.SetLevel(WeekProgress.Level);
        SetState(GameState.ClockIn);
    }

    // 새로 시작: 고른 난이도로 월요일부터. 메모리만 초기화하고 파일은 첫 퇴근 때 덮어쓴다 (위와 같은 이유로 Save() 없음).
    public void OnNewWeekButton(DifficultyLevel level)
    {
        if (State != GameState.Ready) return;
        GameSettings.SetLevel(level);
        WeekProgress.Reset();
        SetState(GameState.ClockIn);
    }

    // CLOCK IN 버튼과 확인 입력(Space / 패드 A)이 호출한다. 출근 화면에서 근무를 시작한다.
    public void OnClockInButton()
    {
        if (State != GameState.ClockIn) return;
        SetState(GameState.Playing);
    }

    // 게임 규칙이 종료를 알릴 때 호출. 퇴근 시각이면 ClockOut, 게이지가 가득 차면 LineStop.
    public void EndGame(EndReason reason)
    {
        if (State != GameState.Playing || endPending) return;
        Reason = reason;
        endPending = true;
    }

    // RETRY 버튼이 호출한다. 씬을 다시 불러오고, 시작 화면을 건너뛰고 바로 근무를 시작한다.
    public void OnRetryButton()
    {
        retryPending = true;
        ReloadScene();
    }

    // TITLE이 호출한다(일시정지와 결과 화면). 같은 씬을 다시 불러 시작 화면으로 돌아간다.
    public void OnRestartButton()
    {
        retryPending = false;
        ReloadScene();
    }

    private void ReloadScene()
    {
        // 씬을 불러오기 전에 시간을 되돌려야 다음 판이 멈춘 상태로 시작하지 않는다.
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // 일시정지 입력(Esc / 패드 Start)과 RESUME 버튼이 호출한다. 근무 중일 때만 일시정지를 켜고 끈다.
    public void TogglePause()
    {
        if (State != GameState.Playing) return;

        IsPaused = !IsPaused;
        Time.timeScale = IsPaused ? 0f : 1f; // 시간 기반 연출(글자 페이드, 알림)도 함께 멈춘다
        PausedChanged?.Invoke(IsPaused);
    }

    public void OnResumeButton()
    {
        if (IsPaused) TogglePause();
    }

    // 시작 화면과 결과 화면의 QUIT이 호출한다.
    // 에디터에서는 Application.Quit()이 동작하지 않으므로 Play Mode를 끈다.
    public void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // 상태 전환은 반드시 여기서만 처리한다. 화면 표시는 StateChanged를 받은 화면 스크립트가 맡는다.
    private void SetState(GameState next)
    {
        State = next;
        Time.timeScale = 1f;
        if (IsPaused)
        {
            IsPaused = false;
            PausedChanged?.Invoke(false);
        }

        Debug.Log($"[GameRoot] State -> {next}");

        StateChanged?.Invoke(next);
    }
}
