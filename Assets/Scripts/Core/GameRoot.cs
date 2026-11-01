using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 게임 전체의 진행 상태를 한곳에서 관리한다.
// 버튼이나 다른 스크립트는 상태를 직접 바꾸지 않고, 이 스크립트의 메서드를 호출한다.
public class GameRoot : MonoBehaviour
{
    public enum GameState { Ready, Playing, Result }

    [Header("화면")]
    [SerializeField] private GameObject startPanel;   // 시작 화면
    [SerializeField] private GameObject resultPanel;  // 결과 화면
    [SerializeField] private GameObject playArea;     // 벨트·플레이어·부품이 있는 플레이 공간

    [Header("일시정지")]
    [SerializeField] private GameObject pausePanel;   // 일시정지 화면
    [SerializeField] private Button resumeButton;     // RESUME
    [SerializeField] private Button titleButton;      // TITLE

    [Header("종료")]
    [SerializeField] private Button startQuitButton;  // 시작 화면의 QUIT
    [SerializeField] private Button resultQuitButton; // 결과 화면의 QUIT

    // 다른 스크립트(부품, 판정 등)는 이 값을 읽기만 한다.
    public GameState State { get; private set; }
    public bool IsPaused { get; private set; }

    // 일시정지 중에는 근무가 멈춘 것으로 본다. 벨트·시계·작업 키 입력이 모두 멈춘다.
    public bool IsPlaying => State == GameState.Playing && !IsPaused;

    private void Awake()
    {
        // 버튼 연결을 코드에 둬서, 씬을 다시 만들어도 연결이 빠지지 않게 한다.
        resumeButton.onClick.AddListener(OnResumeButton);
        titleButton.onClick.AddListener(OnRestartButton); // TITLE은 씬을 다시 불러 시작 화면으로 돌아간다
        startQuitButton.onClick.AddListener(QuitGame);
        resultQuitButton.onClick.AddListener(QuitGame);
    }

    private void Start()
    {
        SetState(GameState.Ready);
    }

    private void Update()
    {
        // ESC: 근무 중에만 일시정지와 해제를 번갈아 한다.
        if (State == GameState.Playing && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }

        // [임시 테스트용] Playing 중 K 키를 누르면 게임오버.
        // 5번 단계에서 실제 실패 조건(놓침 3회)이 생기면 이 블록을 지운다.
        if (IsPlaying && Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
        {
            EndGame();
        }
    }

    // StartButton의 On Click에 연결
    public void OnStartButton()
    {
        if (State != GameState.Ready) return;
        SetState(GameState.Playing);
    }

    // 게임 규칙이 종료를 알릴 때 호출 (라인 정지, 이후에는 퇴근 성공도)
    public void EndGame()
    {
        if (State != GameState.Playing) return;
        SetState(GameState.Result);
    }

    // RestartButton의 On Click에 연결. 같은 씬을 다시 불러 한 판의 값을 모두 초기화한다.
    public void OnRestartButton()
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
        resultPanel.SetActive(next == GameState.Result);
        playArea.SetActive(next != GameState.Ready);

        Debug.Log($"[GameRoot] State -> {next}");
    }
}
