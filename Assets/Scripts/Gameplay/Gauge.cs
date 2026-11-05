using System;
using UnityEngine;

// 경고 게이지: 실수·놓침이 쌓이면 칸이 차고, 가득 차면 라인이 멈춘다 (PRD 2.3).
// 판정 결과(Judged)를 받아서 칸 수만 계산한다. 판정 자체는 Judge가 한다.
public class Gauge : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Judge judge;

    [Header("게이지 (PRD 5장)")]
    [SerializeField] private int maxCount = 5;            // 총 칸 수
    [SerializeField] private int perfectsToRecover = 10;  // 1칸 회복에 필요한 Perfect 연속 횟수

    // 현재 찬 칸 수. HUD는 Changed 이벤트를 받아 표시한다.
    public int Count { get; private set; }
    public int MaxCount => maxCount;
    public event Action<int> Changed;

    private int perfectStreak;

    private void OnEnable()
    {
        judge.Judged += OnJudged;
    }

    private void OnDisable()
    {
        judge.Judged -= OnJudged;
    }

    private void OnJudged(JudgeResult result)
    {
        switch (result)
        {
            case JudgeResult.Perfect:
                perfectStreak++;
                if (perfectStreak >= perfectsToRecover)
                {
                    perfectStreak = 0;
                    SetCount(Count - 1);
                }
                break;

            case JudgeResult.Good:
                perfectStreak = 0;
                break;

            case JudgeResult.Mistake:
                // 실수는 게이지를 올리지 않는다 (PRD 2.4). 연속 Perfect만 끊는다.
                perfectStreak = 0;
                break;

            case JudgeResult.Pushed:
                perfectStreak = 0;
                SetCount(Count + 1); // 29번에서 더미 개수로 교체된다
                break;
        }
    }

    private void SetCount(int value)
    {
        // 0칸 미만으로 내려가지 않는다.
        Count = Mathf.Clamp(value, 0, maxCount);
        Changed?.Invoke(Count);

        // [임시 확인용] HUD가 붙기 전까지 칸 수를 Console로 확인한다.
        Debug.Log($"[Gauge] {Count}/{maxCount}");

        // 가득 차면 라인 정지. 상태 전환은 GameRoot가 맡는다.
        if (Count >= maxCount)
        {
            gameRoot.EndGame(GameRoot.EndReason.LineStop);
        }
    }
}
