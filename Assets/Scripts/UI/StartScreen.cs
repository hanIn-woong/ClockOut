using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 타이틀 화면: 이어하기 / 새로 시작 / 종료 (PRD 3.1). 시작 상태로 들어올 때 저장된 주간 진행에 맞춰 버튼을 켜고 끈다.
// 화면 켜고 끄기와 버튼 연결도 여기서 한다 (GameRoot는 상태만 알리고 화면은 모른다).
public class StartScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private GameObject panel;           // 시작 화면 전체 (시작 상태에서만 보인다)
    [SerializeField] private Button continueButton;      // 저장된 진행이 있을 때만 보인다
    [SerializeField] private TMP_Text summaryText;       // 이어하기 아래 요약 줄 (이어하기와 함께 보이고 숨는다)
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private SettingsPanel settingsPanel;
    [SerializeField] private Button creditsButton;
    [SerializeField] private CreditsPanel creditsPanel;
    [SerializeField] private Button quitButton;
    [SerializeField] private ConfirmDialog confirmDialog; // 종료·덮어쓰기 확인
    [SerializeField] private DifficultySelect difficultySelect;
    [SerializeField] private MenuFocus menuFocus;        // 패드로 처음 선택할 버튼을 정한다
    [SerializeField] private WeekRunner week;            // 요일 이름을 읽는다

    private void Awake()
    {
        continueButton.onClick.AddListener(gameRoot.OnContinueButton);
        newGameButton.onClick.AddListener(OnNewGameButton);
        settingsButton.onClick.AddListener(() => settingsPanel.Open(settingsButton));
        creditsButton.onClick.AddListener(() => creditsPanel.Open(creditsButton));
        quitButton.onClick.AddListener(OnQuitButton);
        quitButton.gameObject.SetActive(GameSettings.CanQuit); // 웹에서는 종료할 수 없다
    }

    private void OnEnable()
    {
        gameRoot.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        gameRoot.StateChanged -= OnStateChanged;
    }

    private void OnStateChanged(GameRoot.GameState state)
    {
        bool show = state == GameRoot.GameState.Ready;
        panel.SetActive(show);
        if (show) Refresh();
    }

    private void OnQuitButton()
    {
        if (confirmDialog != null) confirmDialog.Open();
        else gameRoot.QuitGame();
    }

    // 저장된 진행이 있으면 지우는 것이므로 확인 창을 먼저 연다. 없으면 바로 난이도 선택.
    private void OnNewGameButton()
    {
        if (!WeekProgress.HasProgress)
        {
            difficultySelect.Open();
            return;
        }

        // 확인 창은 두 줄이라 점수는 빼고 난이도·요일만 보여 준다.
        string brief = $"{GameSettings.DisplayName(WeekProgress.Level)} · {week.DayNameAt(WeekProgress.DayIndex)} 출근";
        confirmDialog.Open($"이번 주 진행({brief})을\n덮어씁니다. 새로 시작할까요?", "새로 시작", difficultySelect.Open);
    }

    // "보통 · 수요일 출근 · 이번 주 12,340"
    private string Summary()
    {
        return $"{GameSettings.DisplayName(WeekProgress.Level)} · {week.DayNameAt(WeekProgress.DayIndex)} 출근 · 이번 주 {NumberFormat.Score(WeekProgress.CarriedScore)}";
    }

    // 진행이 있을 때만 이어하기와 요약 줄을 보이고, 처음 선택할 버튼과 패드 이동을 정한다.
    private void Refresh()
    {
        bool resume = WeekProgress.HasProgress;
        continueButton.gameObject.SetActive(resume);
        summaryText.gameObject.SetActive(resume);
        if (resume) summaryText.text = Summary();

        menuFocus.SetDefault(resume ? continueButton : newGameButton);

        // 패드 이동은 Explicit: 이어하기 ↕ 새로 시작 ↕ 설정 ↕ 크레딧 ↕ 종료 (이어하기가 숨겨지면 새로 시작부터)
        if (resume) continueButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = newGameButton };
        newGameButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = resume ? continueButton : null, selectOnDown = settingsButton };
        settingsButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = newGameButton, selectOnDown = creditsButton };
        creditsButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = settingsButton, selectOnDown = GameSettings.CanQuit ? quitButton : null };
        quitButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = creditsButton };
    }
}
