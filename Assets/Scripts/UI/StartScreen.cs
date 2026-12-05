using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 시작 화면: 난이도 선택과 최고 기록 표시 (PRD 3.1). 시작 상태로 들어올 때와 난이도를 바꿀 때 값을 갱신한다.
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

    private void Awake()
    {
        startButton.onClick.AddListener(gameRoot.OnStartButton);
        difficultyButton.onClick.AddListener(OnDifficultyButton);
        quitButton.onClick.AddListener(OnQuitButton);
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
