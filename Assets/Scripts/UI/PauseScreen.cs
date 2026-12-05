using UnityEngine;
using UnityEngine.UI;

// 일시정지 화면: GameRoot의 PausedChanged를 받아 화면을 켜고 끄고, 계속·타이틀 버튼을 연결한다.
// 일시정지 규칙(시간 멈춤, ESC, 창 포커스)은 GameRoot가 맡고, 여기서는 보여 주기만 한다.
public class PauseScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private GameObject panel;    // 일시정지 화면 전체
    [SerializeField] private Button resumeButton; // 계속
    [SerializeField] private Button settingsButton; // 설정 (타이틀과 같은 설정 패널을 연다)
    [SerializeField] private SettingsPanel settingsPanel;
    [SerializeField] private Button titleButton;  // 타이틀 (씬을 다시 불러 시작 화면으로)
    [SerializeField] private ConfirmDialog confirmDialog; // 타이틀은 확인 창을 먼저 연다

    private void Awake()
    {
        resumeButton.onClick.AddListener(gameRoot.OnResumeButton);
        settingsButton.onClick.AddListener(() => settingsPanel.Open(settingsButton));
        titleButton.onClick.AddListener(OnTitleButton);
    }

    // 오늘 근무는 저장되지 않으므로 바로 가지 않고 확인한다. 취소하면 일시정지 화면이 그대로 남는다.
    private void OnTitleButton()
    {
        confirmDialog.Open("타이틀로 갈까요?\n오늘 근무는 저장되지 않습니다.", "타이틀", gameRoot.OnRestartButton);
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
