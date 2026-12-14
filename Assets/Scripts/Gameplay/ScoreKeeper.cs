using System;
using UnityEngine;

// 점수와 콤보 (PRD 2.7). 판정 결과(Judged)를 받아서 점수와 콤보만 계산한다.
// 기본 점수 = 키 개수 × 키당 점수, 획득 점수 = 기본 점수 × 콤보 배율.
public class ScoreKeeper : MonoBehaviour
{
    [SerializeField] private Judge judge;

    [Header("점수 (PRD 2.7, 키 하나당)")]
    [SerializeField] private int perfectPoints = 100;
    [SerializeField] private int greatPoints = 75;
    [SerializeField] private int goodPoints = 50;
    [SerializeField] private int pileClearPoints = 50;  // 더미에서 처리한 부품 (등급 없음)
    [SerializeField] private int rejectPoints = 50;     // 불량 부품을 흘려보낸 선별 (키 개수와 무관, 고정)
    [SerializeField] private float rushScoreMultiplier = 2f; // 급한 주문을 벨트 위에서 완료하면 획득 점수에 곱한다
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
        Part.Revoked += OnRevoked;
    }

    private void OnDisable()
    {
        judge.Judged -= OnJudged;
        Part.Revoked -= OnRevoked;
    }

    private void OnJudged(JudgeResult result, int keyCount)
    {
        switch (result)
        {
            case JudgeResult.Perfect:
                Record(GainPoints(keyCount * perfectPoints, true, judge.LastWasRush));
                break;

            case JudgeResult.Great:
                Record(GainPoints(keyCount * greatPoints, true, judge.LastWasRush));
                break;

            case JudgeResult.Good:
                Record(GainPoints(keyCount * goodPoints, true, judge.LastWasRush));
                break;

            case JudgeResult.Rejected:
                // 선별은 키 개수와 무관하게 고정 점수, 콤보 +1.
                GainPoints(rejectPoints, true);
                break;

            case JudgeResult.Cleared:
                // 더미 처리는 콤보를 올리지도 끊지도 않는다.
                GainPoints(keyCount * pileClearPoints, false);
                break;

            case JudgeResult.Mistake:
            case JudgeResult.Pushed:
            case JudgeResult.RushLate:
                // 점수는 그대로 두고 콤보만 끊는다.
                Combo = 0;
                Changed?.Invoke();
                break;
        }
    }

    // 얻은 점수를 그 부품에 적어 둔다. 부품이 끼였다 불량이 되면 이만큼 되돌린다.
    private void Record(int gained)
    {
        if (judge.LastPart != null) judge.LastPart.AwardedPoints = gained;
    }

    // 완료가 취소된 부품: 그 부품으로 얻은 점수를 빼고, 그 완료로 오른 콤보 1단계를 내린다.
    private void OnRevoked(Part part)
    {
        Score = Mathf.Max(0, Score - part.AwardedPoints);
        part.AwardedPoints = 0;
        Combo = Mathf.Max(0, Combo - 1);
        Debug.Log($"[Score] 완료 취소 {Score} (콤보 {Combo})");
        Changed?.Invoke();
    }

    private int GainPoints(int basePoints, bool raiseCombo, bool rush = false)
    {
        // 배율은 이번 판정 전 콤보로 계산한 뒤 콤보를 올린다.
        // float 계산 오차(54.999…)로 1점이 줄지 않도록 아주 작은 값을 더한 뒤 버림한다.
        // 급한 주문이면 등급·콤보 배율을 계산한 뒤 마지막에 2배.
        float rushFactor = rush ? rushScoreMultiplier : 1f;
        int gained = Mathf.FloorToInt(basePoints * Multiplier * rushFactor + 0.0001f);
        Score += gained;
        if (raiseCombo) Combo++;

        // [임시 확인용] HUD가 붙기 전까지 점수와 콤보를 Console로 확인한다.
        Debug.Log($"[Score] {Score} (콤보 {Combo}, 배율 {Multiplier:0.0})");
        Changed?.Invoke();
        return gained;
    }
}
