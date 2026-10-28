using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 게임 전체의 진행 상태를 한곳에서 관리한다.
// 버튼이나 다른 스크립트는 상태를 직접 바꾸지 않고, 이 스크립트의 메서드를 호출한다.
public class GameRoot : MonoBehaviour
{
    public enum GameState { Ready, Playing, Result }

    [Header("화면")]
    [SerializeField] private GameObject startPanel;   // 시작 화면
    [SerializeField] private GameObject resultPanel;  // 결과 화면
    [SerializeField] private GameObject playArea;     // 벨트·플레이어·부품이 있는 플레이 공간

    // 다른 스크립트(부품, 판정 등)는 이 값을 읽기만 한다.
    public GameState State { get; private set; }
    public bool IsPlaying => State == GameState.Playing;

    private void Start()
    {
        SetState(GameState.Ready);
    }

    private void Update()
    {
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
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // 상태 전환과 화면 표시는 반드시 여기서만 처리한다.
    private void SetState(GameState next)
    {
        State = next;

        startPanel.SetActive(next == GameState.Ready);
        resultPanel.SetActive(next == GameState.Result);
        playArea.SetActive(next != GameState.Ready);

        Debug.Log($"[GameRoot] State -> {next}");
    }
}
