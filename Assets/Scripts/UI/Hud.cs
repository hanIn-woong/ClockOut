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
    [SerializeField] private ScoreExtend scoreExtend;

    [Header("화면 요소")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text goalText;    // 오른쪽 판 아래 오늘의 목표 한 줄 (WEEK-3)
    [SerializeField] private DailyGoal dailyGoal;
    [SerializeField] private TMP_Text noticeText;  // 단계 전환 알림 (중앙)
    [SerializeField] private GameObject keyGuide;  // 하단 조작 안내 (쉬움은 항상, 보통·어려움은 근무 시작 후 0단계 길이만큼만)
    [SerializeField] private Image[] gaugeCells;   // 목숨 아이콘 5개, 왼쪽부터
    [SerializeField] private TMP_Text mistakeText; // 실수 누적 (예: MISTAKE 2/3)
    [SerializeField] private TMP_Text extendText;  // 다음 회복까지 게이지 (예: 회복 ■■□□□), 회복 순간에는 잠깐 "+1 회복"

    [Header("점수 회복 표시")]
    [SerializeField, Min(1)] private int extendCells = 5;
    [SerializeField] private float extendFlashSeconds = 1f; // "+1 회복" 글자를 보이는 시간

    [Header("단계 알림")]
    [SerializeField] private float noticeDuration = 1f;

    private float noticeTimer;
    private float goalFlashTimer;                  // 달성 강조색을 보이는 남은 시간
    private const float goalFlashSeconds = 1f;
    private float extendFlashTimer;

    private Vector2[] cellBase;   // 아이콘 원래 위치
    private int shownLives = -1;  // 직전에 그린 목숨 수
    private int lostIndex = -1;   // 방금 잃은 칸
    private float lossTimer;

    [Header("목숨 아이콘 (플랫캡)")]
    [SerializeField] private Sprite lifeFullSprite;
    [SerializeField] private Sprite lifeEmptySprite;

    [Header("마지막 1개 신호 (색 변화 없이 천천히 위아래로 1도트)")]
    [SerializeField] private float lastBobInterval = 0.5f;
    [SerializeField] private float lastBobPixels = 4f; // 캔버스 단위 (도트 1칸 = 4)

    [Header("목숨 잃을 때 신호 (깜빡임 없이 1픽셀씩 흔들기)")]
    [SerializeField] private float lossShakeSeconds = 0.5f;
    [SerializeField] private float lossShakeInterval = 0.1f;
    [SerializeField] private float lossShakePixels = 4f; // 캔버스 단위 (도트 1칸 = 4)

    private void OnEnable()
    {
        scoreKeeper.Changed += RefreshScore;
        gauge.Changed += RefreshGauge;
        penalty.Changed += RefreshMistake;
        scoreExtend.Changed += RefreshExtend;
        scoreExtend.Extended += OnExtended;
        dailyGoal.Changed += RefreshGoal;
        difficulty.StepChanged += ShowStage;
        difficulty.FinalRushStarted += OnFinalRush;
        gameRoot.StateChanged += ShowForState;
    }

    private void OnDisable()
    {
        scoreKeeper.Changed -= RefreshScore;
        gauge.Changed -= RefreshGauge;
        penalty.Changed -= RefreshMistake;
        scoreExtend.Changed -= RefreshExtend;
        scoreExtend.Extended -= OnExtended;
        dailyGoal.Changed -= RefreshGoal;
        difficulty.StepChanged -= ShowStage;
        difficulty.FinalRushStarted -= OnFinalRush;
        gameRoot.StateChanged -= ShowForState;
    }

    private void Start()
    {
        cellBase = new Vector2[gaugeCells.Length];
        for (int i = 0; i < gaugeCells.Length; i++) cellBase[i] = gaugeCells[i].rectTransform.anchoredPosition;

        RefreshScore();
        RefreshGauge(gauge.Lives);
        RefreshMistake();
        RefreshExtend();
        RefreshGoal();
        noticeText.gameObject.SetActive(false);
    }

    // 시작 화면에서는 HUD를 숨기고, 근무와 결과 화면에서는 보인다.
    private void ShowForState(GameRoot.GameState state)
    {
        hudPanel.SetActive(state != GameRoot.GameState.Ready && state != GameRoot.GameState.ClockIn);
    }

    private int shownMinutes = -1; // 시계 글자에 마지막으로 넣은 시각(분). 글자는 분이 바뀔 때만 다시 만든다.

    private void Update()
    {
        // 시계는 이벤트 없이 읽어서 갱신한다. 글자는 분 단위로만 바뀌므로 바뀔 때만 문자열을 만든다.
        int minutes = clock.Minutes;
        if (minutes != shownMinutes)
        {
            shownMinutes = minutes;
            timeText.text = clock.TimeText + " / " + clock.EndTimeText; // 퇴근 시각을 같이 보여 목표까지 남은 양이 보이게
        }

        // 하단 조작 안내: 기준은 단계가 아니라 그날 근무 경과 시간이다 (금요일은 1단계에서 시작해도 똑같이 보인다).
        // 경과 시간은 줄어들지 않으므로 한 번 숨기면 다시 보이지 않는다. 깜빡이거나 서서히 사라지지 않고 한 번에 꺼진다.
        bool showGuide = GameSettings.Level == DifficultyLevel.Easy || clock.Elapsed < difficulty.FirstStepSeconds;
        if (keyGuide.activeSelf != showGuide) keyGuide.SetActive(showGuide);

        AnimateLoss();
        AnimateLast();

        // "+1 회복" 글자는 잠깐 보인 뒤 게이지로 돌아간다 (일시정지 중에는 deltaTime이 0이라 멈춘다).
        if (extendFlashTimer > 0f)
        {
            extendFlashTimer -= Time.deltaTime;
            if (extendFlashTimer <= 0f) RefreshExtend();
        }

        // 달성 강조색은 잠깐만 보이고 흰색으로 돌아간다.
        if (goalFlashTimer > 0f)
        {
            goalFlashTimer -= Time.deltaTime;
            if (goalFlashTimer <= 0f) goalText.text = dailyGoal.HudText;
        }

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
        ShowNotice("작업량 증가!"); // 실제로는 속도보다 부품 간격·종류가 바뀐다 (PRD 2.9)
    }

    private void OnFinalRush()
    {
        ShowNotice($"마감 {Mathf.RoundToInt(difficulty.FinalRushSeconds)}초 전!"); // 금요일 마감 폭주 시작 (WEEK-2), 초는 요일 데이터에서
    }

    // 가운데 알림을 noticeDuration 동안 보인다 (단계 알림과 같은 자리).
    private void ShowNotice(string message)
    {
        noticeText.text = message;
        noticeText.gameObject.SetActive(true);
        noticeTimer = noticeDuration;
    }

    // 목표 문구는 DailyGoal이 만든다. 달성은 1초만 강조색, 실패는 흐린 회색 (강조색은 "지금 여기를 봐"에만 쓴다).
    private void RefreshGoal()
    {
        string text = dailyGoal.HudText;
        if (dailyGoal.State == GoalState.Achieved) text = "<color=#E8A33D>" + text + "</color>";
        else if (dailyGoal.State == GoalState.Failed) text = "<color=#8A8A8A>" + text + "</color>";
        goalText.text = text;
        goalFlashTimer = dailyGoal.State == GoalState.Achieved ? goalFlashSeconds : 0f;
    }

    private void RefreshScore()
    {
        scoreText.text = $"점수 {NumberFormat.Score(scoreKeeper.Score)}";
        // 콤보 2 이상일 때만 보인다. 글자만 끄고 판 크기는 그대로 둬서 화면이 흔들려 보이지 않게 한다.
        comboText.enabled = scoreKeeper.Combo >= 2;
        comboText.text = $"콤보 {scoreKeeper.Combo}  x{scoreKeeper.Multiplier:0.0}";
    }

    private void RefreshGauge(int lives)
    {
        // 남은 목숨은 강조색 그림, 잃은 칸은 어두운 그림
        for (int i = 0; i < gaugeCells.Length; i++)
        {
            gaugeCells[i].sprite = i < lives ? lifeFullSprite : lifeEmptySprite;
        }

        // 목숨이 줄었으면 방금 잃은 칸(맨 오른쪽 남은 칸 바로 다음)을 잠깐 흔든다.
        if (shownLives > lives && lives >= 0)
        {
            ResetCellPositions(); // 앞 칸이 아직 흔들리고 있었다면 먼저 제자리로
            lostIndex = lives;
            lossTimer = lossShakeSeconds;
        }
        else if (shownLives < lives)
        {
            ResetCellPositions();
            if (shownLives >= 0)
            {
                // 점수 회복으로 돌아온 칸: 잃을 때와 같은 흔들기로 강조 (깜빡임 금지 규칙)
                lostIndex = lives - 1;
                lossTimer = lossShakeSeconds;
            }
            else
            {
                lostIndex = -1; // 처음 그릴 때: 신호를 끈다
            }
        }
        shownLives = lives;
    }

    // 잃은 칸을 간격마다 좌우로 한 도트씩 번갈아 옮겼다가 제자리로 돌려놓는다 (색·크기는 그대로).
    private void AnimateLoss()
    {
        if (lostIndex < 0 || cellBase == null) return;

        lossTimer -= Time.deltaTime;
        if (lossTimer <= 0f)
        {
            lostIndex = -1;
            ResetCellPositions();
            return;
        }

        bool right = (int)(lossTimer / lossShakeInterval) % 2 == 0;
        gaugeCells[lostIndex].rectTransform.anchoredPosition = cellBase[lostIndex] + new Vector2(right ? lossShakePixels : -lossShakePixels, 0f);
    }

    // 목숨이 1개 남으면 그 아이콘이 천천히(간격마다 한 번) 위아래로 한 도트씩 움직인다. 색이 바뀌거나 깜빡이지 않는다.
    // Time.time이라 일시정지 중에는 멈춘다.
    private void AnimateLast()
    {
        if (cellBase == null || shownLives != 1) return;

        bool up = (int)(Time.time / lastBobInterval) % 2 == 0;
        gaugeCells[0].rectTransform.anchoredPosition = cellBase[0] + new Vector2(0f, up ? lastBobPixels : 0f);
    }

    private void ResetCellPositions()
    {
        if (cellBase == null) return;
        for (int i = 0; i < gaugeCells.Length; i++) gaugeCells[i].rectTransform.anchoredPosition = cellBase[i];
    }

    // 다음 회복까지: 회복 게이지 비율만큼 ■를 채운다. 목숨이 가득이면 비어 있다.
    private void RefreshExtend()
    {
        if (extendFlashTimer > 0f) return; // "+1 회복"이 보이는 동안은 건드리지 않는다
        int filled = Mathf.Clamp(Mathf.FloorToInt(scoreExtend.Progress * extendCells), 0, extendCells);
        string cells = "";
        for (int i = 0; i < extendCells; i++) cells += i < filled ? "■" : "□"; // 칸 사이를 띄우면 HUD 판 밖으로 나간다
        extendText.text = "회복 " + cells;
    }

    private void OnExtended()
    {
        extendFlashTimer = extendFlashSeconds;
        extendText.text = "+1 회복";
    }

    private void RefreshMistake()
    {
        // 실수 칸: 채워진 만큼 ■, 나머지는 □ (가득 차면 목숨 -1이 되고 0으로 돌아간다)
        int filled = Mathf.Clamp(penalty.MistakeProgress, 0, penalty.MistakesPerCell);
        string cells = "";
        for (int i = 0; i < penalty.MistakesPerCell; i++) cells += (i > 0 ? " " : "") + (i < filled ? "■" : "□");
        mistakeText.text = "실수 " + cells;
    }
}
