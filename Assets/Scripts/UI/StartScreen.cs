using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 시작 화면: 난이도 선택과 최고 기록 표시 (PRD 3.1). 시작 상태로 들어올 때와 난이도를 바꿀 때 값을 갱신한다.
public class StartScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private TMP_Text bestText;
    [SerializeField] private Button difficultyButton; // 누를 때마다 EASY → NORMAL → HARD

    private void Awake()
    {
        difficultyButton.onClick.AddListener(OnDifficultyButton);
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
        if (state != GameRoot.GameState.Ready) return;

        Refresh();
    }

    private void OnDifficultyButton()
    {
        GameSettings.NextLevel();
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
