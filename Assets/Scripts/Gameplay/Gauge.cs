using System;
using UnityEngine;

// 경고 게이지 = 더미 개수 + 실수 패널티 칸 (PRD 2.6). 합이 한도에 닿으면 라인이 멈춘다.
// 개수는 Pile과 MistakePenalty에서 읽기만 하고, HUD는 이 클래스의 Changed 이벤트를 받아 칸을 표시한다.
// 1.x의 판정 결과로 칸을 올리고 Perfect 10연속으로 회복하던 규칙은 없어졌다. 더미를 치우거나 시간이 지나면 줄어든다.
public class Gauge : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Pile pile;
    [SerializeField] private MistakePenalty penalty;

    // 찬 칸 수 = 더미 + 패널티. 총 칸 수는 더미 한도와 같다.
    public int PileCount => pile.Count;
    public int PenaltyCount => penalty.Cells;
    public int Count => PileCount + PenaltyCount;
    public int MaxCount => pile.Capacity;

    // 칸 수가 바뀔 때마다 한 번 발생한다. 인자는 합계.
    public event Action<int> Changed;

    private void OnEnable()
    {
        pile.CountChanged += OnSourceChanged;
        penalty.Changed += OnPenaltyChanged;
    }

    private void OnDisable()
    {
        pile.CountChanged -= OnSourceChanged;
        penalty.Changed -= OnPenaltyChanged;
    }

    private void OnPenaltyChanged()
    {
        OnSourceChanged(PileCount);
    }

    private void OnSourceChanged(int ignored)
    {
        Changed?.Invoke(Count);

        // [임시 확인용] 칸 수를 Console로 확인한다.
        Debug.Log($"[Gauge] {Count}/{MaxCount} (더미 {PileCount} + 패널티 {PenaltyCount})");

        // 가득 차면 라인 정지. 상태 전환은 GameRoot가 맡는다.
        if (Count >= MaxCount)
        {
            gameRoot.EndGame(GameRoot.EndReason.LineStop);
        }
    }
}
