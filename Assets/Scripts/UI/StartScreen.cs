using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 시작 화면: 난이도 선택, 최고 기록, 이어할 주간 진행 표시 (PRD 3.1). 시작 상태로 들어올 때와 난이도를 바꿀 때 값을 갱신한다.
// 화면 켜고 끄기와 버튼 연결도 여기서 한다 (GameRoot는 상태만 알리고 화면은 모른다).
public class StartScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private GameObject panel;        // 시작 화면 전체 (시작 상태에서만 보인다)
    [SerializeField] private Button startButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private TMP_Text bestText;
    [SerializeField] private Button difficultyButton; // 누를 때마다 EASY → NORMAL → HARD
    [SerializeField] private QuitConfirm quitConfirm; // 종료 버튼은 확인 창을 연다
    [SerializeField] private WeekRunner week;         // 요일 이름을 읽는다
    [SerializeField] private TMP_Text progressText;   // "이어서: 수요일 출근 · 이번 주 12,340"
    [SerializeField] private Button newWeekButton;    // 이어할 주를 버리고 월요일부터 (두 번 눌러 확인)

    private const float ConfirmSeconds = 3f;
    private float confirmTimer; // 0보다 크면 새 주 확인 대기 중

    private void Awake()
    {
        startButton.onClick.AddListener(gameRoot.OnStartButton);
        difficultyButton.onClick.AddListener(OnDifficultyButton);
        quitButton.onClick.AddListener(OnQuitButton);
        newWeekButton.onClick.AddListener(OnNewWeekButton);
    }

    // 확인 대기는 3초가 지나거나 선택이 다른 버튼으로 가면 되돌린다.
    private void Update()
    {
        if (confirmTimer <= 0f) return;

        confirmTimer -= Time.unscaledDeltaTime;
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        bool moved = selected != null && selected != newWeekButton.gameObject;
        if (confirmTimer <= 0f || moved) ResetConfirm();
    }

    // 첫 번째 누름은 확인 문구만 보이고, 두 번째에 진행을 지우고 바로 저장한다.
    private void OnNewWeekButton()
    {
        if (confirmTimer <= 0f)
        {
            confirmTimer = ConfirmSeconds;
            newWeekButton.GetComponentInChildren<TMP_Text>().text = "정말 새 주? 다시 누르기";
            return;
        }

        WeekProgress.Reset();
        SaveSystem.Save();
        Refresh();
    }

    private void ResetConfirm()
    {
        confirmTimer = 0f;
        newWeekButton.GetComponentInChildren<TMP_Text>().text = "새 주";
    }

    private void OnQuitButton()
    {
        if (quitConfirm != null) quitConfirm.Open();
        else gameRoot.QuitGame();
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

    private void OnDifficultyButton()
    {
        GameSettings.NextLevel();
        SaveSystem.Save(); // 마지막으로 고른 난이도를 기억한다
        Refresh();
    }

    // 난이도 이름과 그 난이도의 최고 기록을 표시한다.
    private void Refresh()
    {
        difficultyButton.GetComponentInChildren<TMP_Text>().text = $"난이도: {LevelName(GameSettings.Level)}";
        bestText.text = $"최고 기록 {HighScore.Best}";

        // 지금 난이도의 진행이 있으면 이어하기, 다른 난이도의 진행만 있으면 START가 새 주가 된다는 안내.
        bool resume = WeekProgress.HasProgress && WeekProgress.Level == GameSettings.Level;
        bool otherLevel = WeekProgress.HasProgress && !resume;
        progressText.gameObject.SetActive(resume || otherLevel);
        newWeekButton.gameObject.SetActive(resume);
        ResetConfirm();
        if (resume)
            progressText.text = $"이어서: {week.DayNameAt(WeekProgress.DayIndex)} 출근 · 이번 주 {WeekProgress.CarriedScore.ToString("#,0", CultureInfo.InvariantCulture)}";
        else if (otherLevel)
            progressText.text = $"새 주 시작 ({LevelName(WeekProgress.Level)} 진행은 첫 퇴근 때 지워짐)";
    }

    private static string LevelName(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Easy: return "쉬움";
            case DifficultyLevel.Hard: return "어려움";
            default: return "보통";
        }
    }
}
