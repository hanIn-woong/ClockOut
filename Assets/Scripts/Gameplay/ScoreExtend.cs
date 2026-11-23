using System;
using UnityEngine;

// 점수 회복 (docs/spec-jam-extend.md REV-2). 목숨이 줄어 있는 동안 점수가 step만큼 쌓일 때마다 목숨 +1.
// 목숨이 가득이면 게이지는 0에 머물고 그동안 번 점수는 쌓이지 않는다 (게이지가 찬 채로 있으면 사실상 목숨 6개가 되므로).
// 목숨을 잃은 순간부터 게이지가 0에서 새로 찬다. 점수는 건드리지 않고 읽기만 한다.
// 씬이 요일마다 다시 열리므로 게이지는 그날 시작 때 0으로 시작한다.
public class ScoreExtend : MonoBehaviour
{
    [SerializeField] private ScoreKeeper scoreKeeper;
    [SerializeField] private Gauge gauge;
    [SerializeField, Min(1)] private int extendPoints = 6000; // NORMAL 기준. 난이도 배율이 곱해진다

    private int step;       // 실제 기준 간격 (난이도 반영)
    private int baseScore;  // 지금 게이지가 0이었던 점수 (여기서부터 step만큼 쌓이면 +1)

    // 게이지 비율 (0~1). 목숨이 가득이면 항상 0.
    public float Progress => IsFull ? 0f : Mathf.Clamp01((scoreKeeper.Score - baseScore) / (float)step);

    private bool IsFull => gauge.Lives >= gauge.MaxLives;

    // 목숨이 실제로 늘었을 때 한 번 발생한다.
    public event Action Extended;

    // 게이지 비율이 바뀔 때마다 발생한다. HUD는 이 이벤트를 받아 다시 그린다.
    public event Action Changed;

    private void Awake()
    {
        step = Mathf.Max(1, Mathf.RoundToInt(extendPoints * GameSettings.ExtendThresholdMultiplier));
        baseScore = 0;
    }

    private void OnEnable()
    {
        scoreKeeper.Changed += OnScoreChanged;
        gauge.Changed += OnLivesChanged;
    }

    private void OnDisable()
    {
        scoreKeeper.Changed -= OnScoreChanged;
        gauge.Changed -= OnLivesChanged;
    }

    // 목숨이 바뀌었을 때: 가득이면 게이지를 비우고, 방금 잃었다면 지금 점수에서부터 새로 센다.
    // (가득인 동안은 점수가 바뀔 때마다 baseScore를 현재 점수로 당겨 두므로 잃은 순간 게이지는 0이다.)
    private void OnLivesChanged(int lives)
    {
        if (IsFull) baseScore = scoreKeeper.Score;
        Changed?.Invoke();
    }

    private void OnScoreChanged()
    {
        if (IsFull)
        {
            baseScore = scoreKeeper.Score; // 가득이면 쌓지 않는다
        }
        else
        {
            // 큰 점수 한 번에 여러 기준을 넘을 수 있어서 반복한다. 가득 차면 남는 점수는 버린다.
            while (!IsFull && scoreKeeper.Score - baseScore >= step)
            {
                baseScore += step;
                if (gauge.GainLife()) Extended?.Invoke();
                else break; // 이미 끝난 판(목숨 0)이면 더 하지 않는다
            }
            if (IsFull) baseScore = scoreKeeper.Score;
        }
        Changed?.Invoke();
    }
}
