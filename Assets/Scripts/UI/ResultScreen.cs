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
    [SerializeField] private GameObject panel;    // 결과 화면 전체 (결과 상태에서만 보인다)
    [SerializeField] private Button retryButton;  // 라벨이 상황에 따라 다시 하기 / 다음 날 / 새 주로 바뀐다
    [SerializeField] private Button titleButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private TMP_Text titleText;  // 퇴근 / 라인 정지
    [SerializeField] private TMP_Text statsText;  // 점수와 판정 횟수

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
        quitButton.onClick.AddListener(gameRoot.QuitGame);
    }

    private void OnEnable()
    {
        judge.Judged += OnJudged;
        pile.Dropped += OnDropped;
        gameRoot.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        judge.Judged -= OnJudged;
        pile.Dropped -= OnDropped;
        gameRoot.StateChanged -= OnStateChanged;
    }

    // 결과 화면은 timeScale과 상관없이 움직이도록 unscaledDeltaTime을 쓴다.
    private void Update()
    {
        UpdateTyping();

        if (currentFrames == null || currentFrames.Length == 0) return;
        frameTimer += Time.unscaledDeltaTime;
        workerImage.sprite = currentFrames[(int)(frameTimer / frameTime) % currentFrames.Length];
    }

    // 결과 상태일 때만 보이고, 들어온 순간에만 내용을 채운다. 최고 기록도 여기서 한 번만 저장한다.
    private void OnStateChanged(GameRoot.GameState state)
    {
        panel.SetActive(state == GameRoot.GameState.Result);
        if (state != GameRoot.GameState.Result) return;

        string dayName = week.Today.dayName;
        currentFrames = gameRoot.Reason == GameRoot.EndReason.LineStop ? lineStopFrames : clockOutFrames;
        frameTimer = 0f;
        TMP_Text retryLabel = retryButton.GetComponentInChildren<TMP_Text>();
        StartTyping();
        string stats = $"Perfect {perfectCount}   Great {greatCount}   Good {goodCount}\n" +
                       $"실수 {mistakeCount}   밀림 {pushedCount}   처리 {clearedCount}   폐기 {droppedCount}\n";

        if (gameRoot.Reason == GameRoot.EndReason.LineStop)
        {
            // 라인 정지: 그날 점수는 버리고 같은 요일을 처음부터 다시 한다 (PRD 2.12).
            titleText.text = "라인 정지";
            statsText.text = $"{dayName}  점수 {scoreKeeper.Score} (미반영)\n" + stats +
                             $"이번 주 {WeekProgress.CarriedScore}   최고 기록 {HighScore.Best}";
            retryLabel.text = "다시 하기";
            return;
        }

        bool lastDay = week.IsLastDay;
        int weekTotal = week.CompleteDay(scoreKeeper.Score, mistakeCount, clearedCount, droppedCount); // 이 호출 뒤로 DayIndex는 다음 요일이다

        if (lastDay)
        {
            // 금요일 퇴근: 주간 합계로 최고 기록을 갱신한다.
            bool newBest = HighScore.Submit(weekTotal);
            // 급여명세서 (PRD 2.12): 요일별 점수, 주간 합계, 최고 기록, 주간 전체 실수·더미 처리
            string days = "";
            for (int i = 0; i < WeekProgress.DayScores.Count; i++)
            {
                days += $"{week.DayNameAt(i)} {WeekProgress.DayScores[i]}" + (i == 2 ? "\n" : "   ");
            }

            titleText.text = "급여명세서";
            // 결과 화면 칸이 4줄까지만 들어가므로 (일수 2줄 + 합계 1줄 + 횟수 1줄) 최고 기록은 합계 줄에 붙인다.
            statsText.text = days + "\n" +
                             $"주간 합계 {weekTotal}   최고 기록 {HighScore.Best}" + (newBest ? " (갱신!)" : "") + "\n" +
                             $"실수 {WeekProgress.MistakeTotal}   호퍼 처리 {WeekProgress.ClearedTotal}";
            retryLabel.text = "새 주 시작";
        }
        else
        {
            titleText.text = $"{dayName} 퇴근!";
            statsText.text = $"{dayName} 점수 {scoreKeeper.Score}\n" + stats +
                             $"이번 주 {weekTotal}   최고 기록 {HighScore.Best}";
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

    private void OnJudged(JudgeResult result, int keyCount)
    {
        switch (result)
        {
            case JudgeResult.Perfect: perfectCount++; break;
            case JudgeResult.Great: greatCount++; break;
            case JudgeResult.Good: goodCount++; break;
            case JudgeResult.Mistake: mistakeCount++; break;
            case JudgeResult.Pushed: pushedCount++; break;
            case JudgeResult.Cleared: clearedCount++; break;
        }
    }
}
