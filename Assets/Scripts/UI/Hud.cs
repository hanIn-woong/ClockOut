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
    [SerializeField] private GameObject noticePlate; // 알림 글자 뒤 어두운 판 (벽 위에서도 글자가 잘 보이게, 알림과 함께 켜고 끈다)
    [SerializeField] private Image[] gaugeCells;   // 목숨 아이콘 5개, 왼쪽부터
    [SerializeField] private TMP_Text mistakeText; // 실수 누적 (예: MISTAKE 2/3)

    [Header("단계 알림")]
    [SerializeField] private float noticeDuration = 1f;

    private float noticeTimer;

    [Header("목숨 아이콘 (플랫캡)")]
    [SerializeField] private Sprite lifeFullSprite;
    [SerializeField] private Sprite lifeEmptySprite;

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
        RefreshGauge(gauge.Lives);
        RefreshMistake();
        stageText.text = $"단계 {difficulty.Step}";
        SetNoticeVisible(false);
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
                SetNoticeVisible(false);
            }
        }
    }

    private void ShowStage(int step)
    {
        stageText.text = $"단계 {step}";
        noticeText.text = $"속도 증가!  단계 {step}";
        SetNoticeVisible(true);
        noticeTimer = noticeDuration;
    }

    private void SetNoticeVisible(bool visible)
    {
        noticeText.gameObject.SetActive(visible);
        if (noticePlate != null) noticePlate.SetActive(visible);
    }

    private void RefreshScore()
    {
        scoreText.text = $"점수 {scoreKeeper.Score}";
        comboText.text = $"콤보 {scoreKeeper.Combo}  x{scoreKeeper.Multiplier:0.0}";
    }

    private void RefreshGauge(int lives)
    {
        for (int i = 0; i < gaugeCells.Length; i++)
        {
            gaugeCells[i].sprite = i < lives ? lifeFullSprite : lifeEmptySprite;
        }
    }

    private void RefreshMistake()
    {
        mistakeText.text = $"실수 {penalty.MistakeProgress}/{penalty.MistakesPerCell}";
    }
}
