using TMPro;
using UnityEngine;

// 결과 화면 내용: 퇴근 성공 / 라인 정지 문구, 점수, 판정 횟수 (PRD 4.1).
// 판정 횟수는 Judge 이벤트를 세고, 점수는 ScoreKeeper에서 읽는다. 계산 규칙은 여기 두지 않는다.
public class ResultScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Judge judge;
    [SerializeField] private ScoreKeeper scoreKeeper;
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

        bool newBest = HighScore.Submit(scoreKeeper.Score);

        titleText.text = gameRoot.Reason == GameRoot.EndReason.ClockOut ? "SHIFT COMPLETE" : "LINE STOPPED";
        statsText.text = $"SCORE {scoreKeeper.Score}" + (newBest ? "  NEW BEST!" : "") + "\n" +
                         $"Perfect {perfectCount}   Good {goodCount}\n" +
                         $"Mistake {mistakeCount}   Pushed {pushedCount}   Cleared {clearedCount}\n" +
                         $"BEST {HighScore.Best}";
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
