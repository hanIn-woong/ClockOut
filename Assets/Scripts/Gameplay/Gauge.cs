using System;
using UnityEngine;

// 경고 게이지 = 더미 개수 (PRD 2.6). 더미가 가득 차면 라인이 멈춘다.
// 개수는 Pile에서 읽기만 하고, HUD는 이 클래스의 Changed 이벤트를 받아 칸을 표시한다.
// 1.x의 판정 결과로 칸을 올리고 Perfect 10연속으로 회복하던 규칙은 없어졌다. 더미를 직접 치우는 것이 회복이다.
public class Gauge : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Pile pile;

    // 현재 찬 칸 수 = 더미 개수. 총 칸 수는 더미 한도와 같다.
    public int Count => pile.Count;
    public int MaxCount => pile.Capacity;
    public event Action<int> Changed;

    private void OnEnable()
    {
        pile.CountChanged += OnPileChanged;
    }

    private void OnDisable()
    {
        pile.CountChanged -= OnPileChanged;
    }

    private void OnPileChanged(int count)
    {
        Changed?.Invoke(count);

        // [임시 확인용] 칸 수를 Console로 확인한다.
        Debug.Log($"[Gauge] {count}/{MaxCount}");

        // 가득 차면 라인 정지. 상태 전환은 GameRoot가 맡는다.
        if (count >= MaxCount)
        {
            gameRoot.EndGame(GameRoot.EndReason.LineStop);
        }
    }
}
