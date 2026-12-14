using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 결과 화면 내용: 퇴근 성공 / 라인 정지 문구, 점수, 판정 횟수 (PRD 4.1).
// 판정 횟수는 Judge 이벤트를 세고, 점수는 ScoreKeeper에서 읽는다. 계산 규칙은 여기 두지 않는다.
// 화면 켜고 끄기와 버튼 연결도 여기서 한다.
public class ResultScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Judge judge;
    [SerializeField] private ScoreKeeper scoreKeeper;
    [SerializeField] private Pile pile;
    [SerializeField] private WeekRunner week;
    [SerializeField] private DailyGoal dailyGoal; // 오늘의 목표 (퇴근 때 최종 판정을 받는다)
    [SerializeField] private GameObject panel;    // 결과 화면 전체 (결과 상태에서만 보인다)
    [SerializeField] private GameObject resultCard; // 월~목 퇴근·라인 정지에 쓰는 자막 카드 (카드·글자·노동자·버튼)
    [SerializeField] private Payslip payslip;       // 금요일 퇴근에만 쓰는 급여명세서 (PRD 2.13)
    [SerializeField] private Button retryButton;  // 라벨이 상황에 따라 다시 하기 / 다음 날 / 새 주로 바뀐다
    [SerializeField] private Button titleButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private ConfirmDialog quitConfirm; // 종료 버튼은 확인 창을 연다
    [SerializeField] private TMP_Text titleText;  // 퇴근 / 라인 정지
    [SerializeField] private TMP_Text statsText;  // 점수와 판정 횟수

    [Header("버튼 입력 잠금")]
    [SerializeField] private float inputLockSeconds = 1f; // 결과 카드가 뜬 뒤 이 시간 동안 버튼을 누를 수 없다 (연타하던 키가 바로 눌러 넘어가거나 종료되지 않게). 금요일 급여명세서는 도장 뒤에 열리므로 따로 잠그지 않는다

    [Header("노동자 그림 (각 2장을 번갈아 보여 준다)")]
    [SerializeField] private Image workerImage;
    [SerializeField] private Sprite[] clockOutFrames;  // 퇴근 성공
    [SerializeField] private Sprite[] lineStopFrames;  // 라인 정지
    [SerializeField] private float frameTime = 0.5f;

    [Header("타자기 (점수 글자가 한 글자씩 찍힘, audio-plan 19번)")]
    [SerializeField] private AudioSource typeSource;
    [SerializeField] private AudioClip typeKeyClip;      // 글자가 찍힐 때
    [SerializeField] private AudioClip typeBellClip;     // 다 찍으면 "땡"
    [SerializeField] private float charInterval = 0.025f; // 한 글자 간격 (초)
    [SerializeField] private float keySoundInterval = 0.07f; // 글자가 빨라도 타자 소리는 이 간격보다 촘촘하지 않게
    [SerializeField, Range(0f, 1f)] private float typeVolume = 0.3f;

    private Sprite[] currentFrames;
    private float frameTimer;

    private bool typing;
    private float typeTimer;
    private float keySoundTimer;
    private int shownChars;
    private float lockTimer;

    private int perfectCount;
    private int greatCount;
    private int goodCount;
    private int mistakeCount;
    private int pushedCount;
    private int clearedCount;
    private int droppedCount; // 선반에서 폐기 호퍼로 떨어진 부품 수

    private void Awake()
    {
        retryButton.onClick.AddListener(gameRoot.OnRetryButton);
        titleButton.onClick.AddListener(gameRoot.OnRestartButton);
        quitButton.onClick.AddListener(OnQuitButton);
        if (!GameSettings.CanQuit) // 웹에서는 종료할 수 없다: 종료 버튼 자리를 반으로 나눠 남은 버튼을 가운데로 모은다
        {
            quitButton.gameObject.SetActive(false);
            RectTransform quitRect = (RectTransform)quitButton.transform;
            RectTransform titleRect = (RectTransform)titleButton.transform;
            Vector2 shift = Vector2.right * ((quitRect.anchoredPosition.x - titleRect.anchoredPosition.x) / 2f);
            ((RectTransform)retryButton.transform).anchoredPosition += shift;
            titleRect.anchoredPosition += shift;
        }
    }

    private void OnQuitButton()
    {
        if (quitConfirm != null) quitConfirm.Open();
        else gameRoot.QuitGame();
    }

    private void OnEnable()
    {
        judge.Judged += OnJudged;
        Part.Revoked += OnRevoked;
        pile.Dropped += OnDropped;
        gameRoot.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        judge.Judged -= OnJudged;
        Part.Revoked -= OnRevoked;
        pile.Dropped -= OnDropped;
        gameRoot.StateChanged -= OnStateChanged;
    }

    // 결과 화면은 timeScale과 상관없이 움직이도록 unscaledDeltaTime을 쓴다.
    private void Update()
    {
        UpdateTyping();
        UpdateInputLock();

        if (currentFrames == null || currentFrames.Length == 0) return;
        frameTimer += Time.unscaledDeltaTime;
        workerImage.sprite = currentFrames[(int)(frameTimer / frameTime) % currentFrames.Length];
    }

    // 결과 카드의 버튼을 잠깐 잠그고, 시간이 지나면 푼다. 시간은 timeScale과 상관없이 흐른다.
    private void UpdateInputLock()
    {
        if (lockTimer <= 0f) return;

        lockTimer -= Time.unscaledDeltaTime;
        if (lockTimer <= 0f) SetCardButtons(true);
    }

    private void LockCardButtons()
    {
        SetCardButtons(false);
        lockTimer = inputLockSeconds;
        if (inputLockSeconds <= 0f) SetCardButtons(true);
    }

    private void SetCardButtons(bool interactable)
    {
        retryButton.interactable = interactable;
        titleButton.interactable = interactable;
        quitButton.interactable = interactable;
    }

    // 결과 상태일 때만 보이고, 들어온 순간에만 내용을 채운다. 최고 기록도 여기서 한 번만 저장한다.
    private void OnStateChanged(GameRoot.GameState state)
    {
        panel.SetActive(state == GameRoot.GameState.Result);
        if (state != GameRoot.GameState.Result)
        {
            lockTimer = 0f;
            SetCardButtons(true); // 다음에 결과 화면이 열릴 때를 위해 풀어 둔다
            return;
        }

        PerfCounters.LogSummary();
        string dayName = week.Today.dayName;
        currentFrames = gameRoot.Reason == GameRoot.EndReason.LineStop ? lineStopFrames : clockOutFrames;
        frameTimer = 0f;
        TMP_Text retryLabel = retryButton.GetComponentInChildren<TMP_Text>();
        bool payday = gameRoot.Reason == GameRoot.EndReason.ClockOut && week.IsLastDay; // 금요일 퇴근
        resultCard.SetActive(!payday);
        if (payday) currentFrames = null; // 카드의 노동자 그림은 안 보이므로 움직이지 않는다
        else { payslip.Hide(); StartTyping(); LockCardButtons(); }
        string stats = $"Perfect {perfectCount}   Great {greatCount}   Good {goodCount}\n" +
                       $"실수 {mistakeCount}   밀림 {pushedCount}   처리 {clearedCount}   폐기 {droppedCount}\n";

        if (gameRoot.Reason == GameRoot.EndReason.LineStop)
        {
            // 라인 정지: 그날 점수는 버리고 같은 요일을 처음부터 다시 한다 (PRD 2.12).
            titleText.text = "라인 정지";
            statsText.text = $"{dayName}  점수 {NumberFormat.Score(scoreKeeper.Score)} (미반영)\n" + stats +
                             $"이번 주 {NumberFormat.Score(WeekProgress.CarriedScore)}   최고 기록 {NumberFormat.Score(HighScore.Best)}";
            retryLabel.text = "다시 하기";
            return;
        }

        bool lastDay = week.IsLastDay;
        bool goalMet = dailyGoal.Finalize(); // 오늘의 목표: 퇴근 때 진행 중이던 목표를 조건으로 최종 판정 (퇴근 성공한 날만 인정)
        int weekTotal = week.CompleteDay(scoreKeeper.Score, mistakeCount, clearedCount, droppedCount, goalMet); // 이 호출 뒤로 DayIndex는 다음 요일이다

        if (lastDay)
        {
            // 금요일 퇴근: 주간 합계로 최고 기록을 갱신하고, 결과 카드 대신 급여명세서를 보여 준다 (PRD 2.13).
            bool newBest = HighScore.Submit(weekTotal);
            SaveSystem.Save(); // 주가 끝났으므로 주간 진행은 빈 칸으로 저장된다
            payslip.Show(newBest);
        }
        else
        {
            SaveSystem.Save(); // 퇴근 성공 지점을 파일에 남긴다. 다음 실행은 다음 요일 아침부터 시작한다
            titleText.text = $"{dayName} 퇴근!";
            statsText.text = $"{dayName} 점수 {NumberFormat.Score(scoreKeeper.Score)}\n" + stats +
                             $"이번 주 {NumberFormat.Score(weekTotal)}   최고 기록 {NumberFormat.Score(HighScore.Best)}\n" +
                             (goalMet ? $"오늘의 목표 달성  수당 +{NumberFormat.Money(week.GoalBonusCents)}" : "오늘의 목표 실패");
            retryLabel.text = "다음 날";
        }
    }

    // 글자를 모두 숨기고 처음부터 찍기 시작한다. 글자 내용은 그 뒤에 넣어도 숨긴 상태가 유지된다.
    private void StartTyping()
    {
        typing = true;
        typeTimer = 0f;
        keySoundTimer = keySoundInterval;
        shownChars = 0;
        statsText.maxVisibleCharacters = 0;
    }

    // 시간에 맞춰 보이는 글자 수를 늘리고, 새 글자가 찍힐 때 타자 소리를 낸다. 다 찍으면 종소리.
    // 글자 수(characterCount)는 TMP가 글자 배치를 끝낸 뒤에 알 수 있으므로, 0이면 아직 기다린다.
    private void UpdateTyping()
    {
        if (!typing) return;

        float dt = Time.unscaledDeltaTime;
        typeTimer += dt;
        keySoundTimer += dt;

        int total = statsText.textInfo.characterCount;
        if (total == 0) return;

        int shown = Mathf.Min((int)(typeTimer / charInterval), total);
        if (shown > shownChars && keySoundTimer >= keySoundInterval)
        {
            PlayType(typeKeyClip);
            keySoundTimer = 0f;
        }
        shownChars = shown;
        statsText.maxVisibleCharacters = shown;

        if (shown >= total)
        {
            typing = false;
            PlayType(typeBellClip);
        }
    }

    private void PlayType(AudioClip clip)
    {
        if (clip != null) typeSource.PlayOneShot(clip, typeVolume);
    }

    private void OnDropped(Vector3 position)
    {
        droppedCount++;
    }

    // 완료가 취소된 부품의 등급 집계를 되돌린다.
    private void OnRevoked(Part part)
    {
        switch (part.Grade)
        {
            case JudgeResult.Perfect: perfectCount = Mathf.Max(0, perfectCount - 1); break;
            case JudgeResult.Great: greatCount = Mathf.Max(0, greatCount - 1); break;
            case JudgeResult.Good: goodCount = Mathf.Max(0, goodCount - 1); break;
        }
    }

    private void OnJudged(JudgeResult result, int keyCount)
    {
        switch (result)
        {
            case JudgeResult.Perfect: perfectCount++; break;
            case JudgeResult.Great: greatCount++; break;
            case JudgeResult.Good: goodCount++; break;
            case JudgeResult.Mistake: mistakeCount++; break;
            case JudgeResult.Pushed:
            case JudgeResult.RushLate: pushedCount++; break; // 지연도 밀림 수에 함께 센다
            case JudgeResult.Cleared: clearedCount++; break;
        }
    }
}
