using System;
using UnityEngine;

// 점수와 콤보 (PRD 2.4). 판정 결과(Judged)를 받아서 점수와 콤보만 계산한다.
public class ScoreKeeper : MonoBehaviour
{
    [SerializeField] private Judge judge;

    [Header("점수 (PRD 5장)")]
    [SerializeField] private int perfectPoints = 100;
    [SerializeField] private int goodPoints = 50;
    [SerializeField] private int comboPerStep = 10;       // 배율이 한 단계 오르는 콤보 수
    [SerializeField] private float multiplierStep = 0.1f; // 한 단계당 배율 증가량
    [SerializeField] private float maxMultiplier = 2f;

    public int Score { get; private set; }
    public int Combo { get; private set; }

    // 현재 콤보 기준 배율. 예: 콤보 10~19 → 1.1배
    public float Multiplier => Mathf.Min(1f + (Combo / comboPerStep) * multiplierStep, maxMultiplier);

    // 점수나 콤보가 바뀔 때마다 한 번 발생한다. HUD는 이 이벤트를 받아 값을 다시 읽는다.
    public event Action Changed;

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
                GainPoints(perfectPoints);
                break;

            case JudgeResult.Good:
                GainPoints(goodPoints);
                break;

            case JudgeResult.Mistake:
            case JudgeResult.Pushed:
                // 점수는 그대로 두고 콤보만 끊는다.
                Combo = 0;
                Changed?.Invoke();
                break;
        }
    }

    private void GainPoints(int basePoints)
    {
        // 배율은 이번 판정 전 콤보로 계산한 뒤 콤보를 올린다.
        // float 계산 오차(54.999…)로 1점이 줄지 않도록 아주 작은 값을 더한 뒤 버림한다.
        Score += Mathf.FloorToInt(basePoints * Multiplier + 0.0001f);
        Combo++;

        // [임시 확인용] HUD가 붙기 전까지 점수와 콤보를 Console로 확인한다.
        Debug.Log($"[Score] {Score} (콤보 {Combo}, 배율 {Multiplier:0.0})");
        Changed?.Invoke();
    }
}
