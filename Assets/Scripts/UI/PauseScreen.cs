using UnityEngine;
using UnityEngine.UI;

// 일시정지 화면: GameRoot의 PausedChanged를 받아 화면을 켜고 끄고, 계속·타이틀 버튼을 연결한다.
// 일시정지 규칙(시간 멈춤, ESC, 창 포커스)은 GameRoot가 맡고, 여기서는 보여 주기만 한다.
public class PauseScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private GameObject panel;    // 일시정지 화면 전체
    [SerializeField] private Button resumeButton; // 계속
    [SerializeField] private Button titleButton;  // 타이틀 (씬을 다시 불러 시작 화면으로)

    private void Awake()
    {
        resumeButton.onClick.AddListener(gameRoot.OnResumeButton);
        titleButton.onClick.AddListener(gameRoot.OnRestartButton);
    }

    private void OnEnable()
    {
        gameRoot.PausedChanged += OnPausedChanged;
        gameRoot.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        gameRoot.PausedChanged -= OnPausedChanged;
        gameRoot.StateChanged -= OnStateChanged;
    }

    private void OnPausedChanged(bool paused)
    {
        panel.SetActive(paused);
    }

    // 상태가 바뀌면 일시정지는 항상 풀린 상태다 (처음 시작할 때 화면을 숨기는 것도 여기서 한다).
    private void OnStateChanged(GameRoot.GameState state)
    {
        panel.SetActive(false);
    }
}
