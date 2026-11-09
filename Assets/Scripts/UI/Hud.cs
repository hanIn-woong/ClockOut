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
    // 칸 그림 (PRD 5.1: 색이 아니라 무늬로 구분한다)
    [SerializeField] private Sprite pileSlotSprite;    // 더미: 속이 찬 칸
    [SerializeField] private Sprite penaltySlotSprite;  // 실수 패널티: 빗금 칸
    [SerializeField] private Sprite emptySlotSprite;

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
        stageText.text = $"단계 {difficulty.Step}";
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
        stageText.text = $"단계 {step}";
        noticeText.text = $"속도 증가!  단계 {step}";
        noticeText.gameObject.SetActive(true);
        noticeTimer = noticeDuration;
    }

    private void RefreshScore()
    {
        scoreText.text = $"점수 {scoreKeeper.Score}";
        comboText.text = $"콤보 {scoreKeeper.Combo}  x{scoreKeeper.Multiplier:0.0}";
    }

    private void RefreshGauge(int count)
    {
        for (int i = 0; i < gaugeCells.Length; i++)
        {
            // 왼쪽부터 더미(빨강), 그 뒤로 패널티(주황), 나머지는 빈 칸
            if (i < gauge.PileCount) gaugeCells[i].sprite = pileSlotSprite;
            else if (i < count) gaugeCells[i].sprite = penaltySlotSprite;
            else gaugeCells[i].sprite = emptySlotSprite;
        }
    }

    private void RefreshMistake()
    {
        mistakeText.text = $"실수 {penalty.MistakeProgress}/{penalty.MistakesPerCell}";
    }
}
