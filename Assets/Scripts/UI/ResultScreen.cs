using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 결과 화면 내용: 퇴근 성공 / 라인 정지 문구, 점수, 판정 횟수 (PRD 4.1).
// 판정 횟수는 Judge 이벤트를 세고, 점수는 ScoreKeeper에서 읽는다. 계산 규칙은 여기 두지 않는다.
public class ResultScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Judge judge;
    [SerializeField] private ScoreKeeper scoreKeeper;
    [SerializeField] private WeekRunner week;
    [SerializeField] private Button retryButton;  // 라벨이 상황에 따라 RETRY / NEXT DAY / NEW WEEK로 바뀐다
    [SerializeField] private TMP_Text titleText;  // SHIFT COMPLETE / LINE STOPPED
    [SerializeField] private TMP_Text statsText;  // 점수와 판정 횟수

    private int perfectCount;
    private int goodCount;
    private int mistakeCount;
    private int pushedCount;
    private int clearedCount;

    private void OnEnable()
    {
        judge.Judged += OnJudged;
        gameRoot.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        judge.Judged -= OnJudged;
        gameRoot.StateChanged -= OnStateChanged;
    }

    // 결과 상태에 들어온 순간에만 내용을 채운다. 최고 기록도 여기서 한 번만 저장한다.
    private void OnStateChanged(GameRoot.GameState state)
    {
        if (state != GameRoot.GameState.Result) return;

        string dayName = week.Today.dayName;
        TMP_Text retryLabel = retryButton.GetComponentInChildren<TMP_Text>();
        string stats = $"Perfect {perfectCount}   Good {goodCount}\n" +
                       $"Mistake {mistakeCount}   Pushed {pushedCount}   Cleared {clearedCount}\n";

        if (gameRoot.Reason == GameRoot.EndReason.LineStop)
        {
            // 라인 정지: 그날 점수는 버리고 같은 요일을 처음부터 다시 한다 (PRD 2.12).
            titleText.text = "LINE STOPPED";
            statsText.text = $"{dayName}  SCORE {scoreKeeper.Score} (not counted)\n" + stats +
                             $"WEEK {WeekProgress.CarriedScore}   BEST {HighScore.Best}";
            retryLabel.text = "RETRY";
            return;
        }

        bool lastDay = week.IsLastDay;
        int weekTotal = week.CompleteDay(scoreKeeper.Score, mistakeCount, clearedCount); // 이 호출 뒤로 DayIndex는 다음 요일이다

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

            titleText.text = "PAYSLIP";
            statsText.text = days + "\n" +
                             $"WEEK TOTAL {weekTotal}" + (newBest ? "  NEW BEST!" : "") + "\n" +
                             $"Mistake {WeekProgress.MistakeTotal}   Cleared {WeekProgress.ClearedTotal}\n" +
                             $"BEST {HighScore.Best}";
            retryLabel.text = "NEW WEEK";
        }
        else
        {
            titleText.text = $"{dayName} COMPLETE";
            statsText.text = $"{dayName} SCORE {scoreKeeper.Score}\n" + stats +
                             $"WEEK {weekTotal}   BEST {HighScore.Best}";
            retryLabel.text = "NEXT DAY";
        }
    }

    private void OnJudged(JudgeResult result, int keyCount)
    {
        switch (result)
        {
            case JudgeResult.Perfect: perfectCount++; break;
            case JudgeResult.Good: goodCount++; break;
            case JudgeResult.Mistake: mistakeCount++; break;
            case JudgeResult.Pushed: pushedCount++; break;
            case JudgeResult.Cleared: clearedCount++; break;
        }
    }
}
