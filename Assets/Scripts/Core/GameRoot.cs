using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 게임 전체의 진행 상태를 한곳에서 관리한다.
// 버튼이나 다른 스크립트는 상태를 직접 바꾸지 않고, 이 스크립트의 메서드를 호출한다.
public class GameRoot : MonoBehaviour
{
    public enum GameState { Ready, ClockIn, Playing, Result }

    // 결과 종류. 퇴근 시각에 닿으면 ClockOut, 게이지가 가득 차면 LineStop.
    public enum EndReason { ClockOut, LineStop }

    // RETRY/NEXT DAY로 다시 불러온 씬에서는 시작 화면을 건너뛰고 바로 출근 화면으로 가기 위한 표시.
    // static이라 씬을 다시 불러와도 값이 유지된다.
    private static bool retryPending;

    [Header("화면")]
    [SerializeField] private GameObject startPanel;   // 시작 화면
    [SerializeField] private GameObject clockInPanel; // 출근 화면 (요일, 오늘의 공지)
    [SerializeField] private GameObject resultPanel;  // 결과 화면
    [SerializeField] private GameObject playArea;     // 벨트·플레이어·부품이 있는 플레이 공간

    [Header("일시정지")]
    [SerializeField] private GameObject pausePanel;   // 일시정지 화면
    [SerializeField] private Button resumeButton;     // RESUME
    [SerializeField] private Button titleButton;      // TITLE

    [Header("포커스")]
    [SerializeField] private bool pauseOnFocusLoss = true; // 창이 포커스를 잃으면 근무 중일 때 자동으로 일시정지

    [Header("출근")]
    [SerializeField] private Button clockInButton;    // CLOCK IN (출근 화면)

    [Header("종료")]
    [SerializeField] private Button startQuitButton;  // 시작 화면의 QUIT
    [SerializeField] private Button resultQuitButton; // 결과 화면의 QUIT

    [Header("결과")]
    [SerializeField] private Button retryButton;       // RETRY (결과 화면, 기존 RestartButton)
    [SerializeField] private Button resultTitleButton; // TITLE (결과 화면)

    // 다른 스크립트(부품, 판정 등)는 이 값을 읽기만 한다.
    public GameState State { get; private set; }
    public EndReason Reason { get; private set; }
    public bool IsPaused { get; private set; }

    // 일시정지 중에는 근무가 멈춘 것으로 본다. 벨트·시계·작업 키 입력이 모두 멈춘다.
    public bool IsPlaying => State == GameState.Playing && !IsPaused;

    // 상태가 바뀔 때 한 번 발생한다. 화면 스크립트는 이 이벤트를 받을 때만 갱신한다.
    public event Action<GameState> StateChanged;

    // EndGame은 다음 Update에서 결과로 넘어간다. 판정 이벤트 처리 중에 상태를 바꾸면
    // 마지막 판정이 결과 화면의 집계에 빠지기 때문이다.
    private bool endPending;

    private void Awake()
    {
        // 시작 화면으로 들어온 경우(처음 실행, TITLE)에는 항상 월요일부터. RETRY는 요일을 유지한다.
        if (!retryPending) WeekProgress.Reset();

        // 버튼 연결을 코드에 둬서, 씬을 다시 만들어도 연결이 빠지지 않게 한다.
        resumeButton.onClick.AddListener(OnResumeButton);
        titleButton.onClick.AddListener(OnRestartButton); // TITLE은 씬을 다시 불러 시작 화면으로 돌아간다
        clockInButton.onClick.AddListener(OnClockInButton);
        startQuitButton.onClick.AddListener(QuitGame);
        resultQuitButton.onClick.AddListener(QuitGame);

        retryButton.onClick.AddListener(OnRetryButton);
        resultTitleButton.onClick.AddListener(OnRestartButton);
    }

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
        if (endPending)
        {
            endPending = false;
            SetState(GameState.Result);
            return;
        }

        // ESC: 근무 중에만 일시정지와 해제를 번갈아 한다.
        if (State == GameState.Playing && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    // 창이 포커스를 잃으면(다른 창으로 이동, Alt+Tab 등) 근무 중일 때 일시정지한다.
    // 자리를 비운 동안 벨트·이벤트·근무 시계가 흘러가지 않게 하고, 돌아와서 RESUME으로 직접 재개한다.
    // 시작·결과 화면과 이미 일시정지 중일 때는 아무것도 하지 않는다.
    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus || !pauseOnFocusLoss) return;
        if (State != GameState.Playing || IsPaused) return;

        TogglePause();
    }

    // StartButton의 On Click에 연결
    public void OnStartButton()
    {
        if (State != GameState.Ready) return;
        SetState(GameState.ClockIn);
    }

    // CLOCK IN 버튼과 Space가 호출한다. 출근 화면에서 근무를 시작한다.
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

    // ESC와 RESUME 버튼이 호출한다. 근무 중일 때만 일시정지를 켜고 끈다.
    public void TogglePause()
    {
        if (State != GameState.Playing) return;

        IsPaused = !IsPaused;
        Time.timeScale = IsPaused ? 0f : 1f; // 시간 기반 연출(글자 페이드, 알림)도 함께 멈춘다
        pausePanel.SetActive(IsPaused);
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

    // 상태 전환과 화면 표시는 반드시 여기서만 처리한다.
    private void SetState(GameState next)
    {
        State = next;
        IsPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);

        startPanel.SetActive(next == GameState.Ready);
        clockInPanel.SetActive(next == GameState.ClockIn);
        resultPanel.SetActive(next == GameState.Result);
        playArea.SetActive(next != GameState.Ready);

        Debug.Log($"[GameRoot] State -> {next}");

        StateChanged?.Invoke(next);
    }
}
