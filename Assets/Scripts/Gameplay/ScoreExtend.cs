using System;
using UnityEngine;

// 점수 회복 (docs/spec-jam-extend.md REV-2). 그날 점수가 기준에 닿을 때마다 목숨 +1.
// 기준은 일정 간격으로 반복된다 (예: 6,000 / 12,000 / 18,000). 점수는 건드리지 않고 읽기만 한다.
// 씬이 요일마다 다시 열리므로 다음 기준은 그날 시작 때 1개째로 시작한다.
public class ScoreExtend : MonoBehaviour
{
    [SerializeField] private ScoreKeeper scoreKeeper;
    [SerializeField] private Gauge gauge;
    [SerializeField, Min(1)] private int extendPoints = 6000; // NORMAL 기준. 난이도 배율이 곱해진다

    private int step;          // 실제 기준 간격 (난이도 반영)
    private int nextThreshold; // 다음 회복 점수

    // 직전 기준 → 다음 기준 사이의 비율 (0~1). 게이지 표시용.
    public float Progress => Mathf.Clamp01((scoreKeeper.Score - (nextThreshold - step)) / (float)step);

    // 목숨이 실제로 늘었을 때 한 번 발생한다. (가득 차서 넘어간 경우는 발생하지 않는다)
    public event Action Extended;

    // 게이지 비율이 바뀔 때마다 발생한다. HUD는 이 이벤트를 받아 다시 그린다.
    public event Action Changed;

    private void Awake()
    {
        step = Mathf.Max(1, Mathf.RoundToInt(extendPoints * GameSettings.ExtendThresholdMultiplier));
        nextThreshold = step;
    }

    private void OnEnable()
    {
        scoreKeeper.Changed += OnScoreChanged;
    }

    private void OnDisable()
    {
        scoreKeeper.Changed -= OnScoreChanged;
    }

    private void OnScoreChanged()
    {
        // 큰 점수 한 번에 여러 기준을 넘을 수 있어서 반복한다. 목숨이 가득이면 회복 없이 기준만 넘어간다.
        while (scoreKeeper.Score >= nextThreshold)
        {
            bool gained = gauge.GainLife();
            nextThreshold += step;
            if (gained) Extended?.Invoke();
        }
        Changed?.Invoke();
    }
}
