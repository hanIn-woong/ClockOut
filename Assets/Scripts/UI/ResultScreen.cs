using TMPro;
using UnityEngine;

// 결과 화면 내용: 퇴근 성공 / 라인 정지 문구, 점수, 판정 횟수 (PRD 3.1).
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
    private int missedCount;

    // 최고 기록은 결과 화면에 처음 들어왔을 때 한 번만 저장한다.
    private bool recorded;
    private bool newBest;

    private void OnEnable()
    {
        judge.Judged += OnJudged;
    }

    private void OnDisable()
    {
        judge.Judged -= OnJudged;
    }

    private void Update()
    {
        // 결과 화면에서만 내용을 채운다. 판정 횟수는 씬을 다시 불러올 때 함께 0이 된다.
        if (gameRoot.State != GameRoot.GameState.Result)
        {
            recorded = false;
            return;
        }

        if (!recorded)
        {
            recorded = true;
            newBest = HighScore.Submit(scoreKeeper.Score);
        }

        titleText.text = gameRoot.Reason == GameRoot.EndReason.ClockOut ? "SHIFT COMPLETE" : "LINE STOPPED";
        statsText.text = $"SCORE {scoreKeeper.Score}" + (newBest ? "  NEW BEST!" : "") + "\n" +
                         $"Perfect {perfectCount}   Good {goodCount}\n" +
                         $"Mistake {mistakeCount}   Missed {missedCount}\n" +
                         $"BEST {HighScore.Best}";
    }

    private void OnJudged(JudgeResult result)
    {
        switch (result)
        {
            case JudgeResult.Perfect: perfectCount++; break;
            case JudgeResult.Good: goodCount++; break;
            case JudgeResult.Mistake: mistakeCount++; break;
            case JudgeResult.Missed: missedCount++; break;
        }
    }
}
