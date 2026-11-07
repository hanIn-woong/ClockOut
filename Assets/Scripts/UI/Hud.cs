using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD: 점수, 콤보, 근무 시계, 경고 게이지를 화면에 표시한다 (PRD 3.1).
// 값은 ScoreKeeper, Gauge, Clock에서 읽기만 하고 직접 계산하지 않는다.
public class Hud : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Clock clock;
    [SerializeField] private ScoreKeeper scoreKeeper;
    [SerializeField] private Gauge gauge;
    [SerializeField] private MistakePenalty penalty;
    [SerializeField] private Difficulty difficulty;

    [Header("화면 요소")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private TMP_Text noticeText;  // 단계 전환 알림 (중앙)
    [SerializeField] private Image[] gaugeCells;   // 게이지 칸 5개, 왼쪽부터 (더미, 그 뒤로 패널티)
    [SerializeField] private TMP_Text mistakeText; // 실수 누적 (예: MISTAKE 2/3)

    [Header("단계 알림")]
    [SerializeField] private float noticeDuration = 1f;

    private float noticeTimer;

    [Header("게이지 색")]
    [SerializeField] private Color filledColor = new Color(0.9f, 0.3f, 0.2f);   // 더미
    [SerializeField] private Color penaltyColor = new Color(0.95f, 0.65f, 0.15f); // 실수 패널티
    [SerializeField] private Color emptyColor = new Color(0.25f, 0.25f, 0.25f);

    private void OnEnable()
    {
        scoreKeeper.Changed += RefreshScore;
        gauge.Changed += RefreshGauge;
        penalty.Changed += RefreshMistake;
        difficulty.StepChanged += ShowStage;
        gameRoot.StateChanged += ShowForState;
    }

    private void OnDisable()
    {
        scoreKeeper.Changed -= RefreshScore;
        gauge.Changed -= RefreshGauge;
        penalty.Changed -= RefreshMistake;
        difficulty.StepChanged -= ShowStage;
        gameRoot.StateChanged -= ShowForState;
    }

    private void Start()
    {
        RefreshScore();
        RefreshGauge(gauge.Count);
        RefreshMistake();
        stageText.text = $"STAGE {difficulty.Step}";
        noticeText.gameObject.SetActive(false);
    }

    // 시작 화면에서는 HUD를 숨기고, 근무와 결과 화면에서는 보인다.
    private void ShowForState(GameRoot.GameState state)
    {
        hudPanel.SetActive(state != GameRoot.GameState.Ready && state != GameRoot.GameState.ClockIn);
    }

    private void Update()
    {
        // 시계는 매 프레임 바뀌므로 이벤트 없이 읽어서 갱신한다.
        timeText.text = clock.TimeText;

        // 단계 전환 알림은 일정 시간이 지나면 숨긴다.
        if (noticeTimer > 0f)
        {
            noticeTimer -= Time.deltaTime;
            if (noticeTimer <= 0f)
            {
                noticeText.gameObject.SetActive(false);
            }
        }
    }

    private void ShowStage(int step)
    {
        stageText.text = $"STAGE {step}";
        noticeText.text = $"SPEED UP  STAGE {step}";
        noticeText.gameObject.SetActive(true);
        noticeTimer = noticeDuration;
    }

    private void RefreshScore()
    {
        scoreText.text = $"SCORE {scoreKeeper.Score}";
        comboText.text = $"COMBO {scoreKeeper.Combo}  x{scoreKeeper.Multiplier:0.0}";
    }

    private void RefreshGauge(int count)
    {
        for (int i = 0; i < gaugeCells.Length; i++)
        {
            // 왼쪽부터 더미(빨강), 그 뒤로 패널티(주황), 나머지는 빈 칸
            if (i < gauge.PileCount) gaugeCells[i].color = filledColor;
            else if (i < count) gaugeCells[i].color = penaltyColor;
            else gaugeCells[i].color = emptyColor;
        }
    }

    private void RefreshMistake()
    {
        mistakeText.text = $"MISTAKE {penalty.MistakeProgress}/{penalty.MistakesPerCell}";
    }
}
