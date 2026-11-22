using System;
using UnityEngine;

// 목숨 (PRD 2.6). 호퍼에서 부품이 떨어지거나 실수가 3번 쌓이면 -1. 회복은 점수 회복(ScoreExtend)만 있고, 0이 되면 라인이 멈춘다.
// (클래스 이름은 옛 "경고 게이지" 그대로.) 값만 관리하고, HUD는 Changed 이벤트를 받아 아이콘을 표시한다.
public class Gauge : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Pile pile;
    [SerializeField] private MistakePenalty penalty;
    [SerializeField] private BeltBreak beltBreak; // 수리 기한을 넘기면 목숨 -1
    [SerializeField, Min(1)] private int maxLives = 5;

    public int Lives { get; private set; }
    public int MaxLives => maxLives;

    // 목숨이 바뀔 때마다 한 번 발생한다. 인자는 남은 목숨.
    public event Action<int> Changed;

    private void Awake()
    {
        Lives = maxLives;
    }

    private void OnEnable()
    {
        pile.Dropped += OnDropped;
        penalty.LifeLost += LoseLife;
        if (beltBreak != null) beltBreak.DeadlineMissed += LoseLife;
    }

    private void OnDisable()
    {
        pile.Dropped -= OnDropped;
        penalty.LifeLost -= LoseLife;
        if (beltBreak != null) beltBreak.DeadlineMissed -= LoseLife;
    }

    private void OnDropped(Vector3 position)
    {
        LoseLife();
    }

    // 점수 회복(ScoreExtend)이 부른다. 가득이거나 이미 끝난 판이면 무시하고, 실제로 늘었을 때만 true.
    public bool GainLife()
    {
        if (Lives <= 0 || Lives >= maxLives) return false;

        Lives++;
        Debug.Log($"[Gauge] 목숨 {Lives}/{maxLives}");
        Changed?.Invoke(Lives);
        return true;
    }

    private void LoseLife()
    {
        if (Lives <= 0) return;

        Lives--;
        Debug.Log($"[Gauge] 목숨 {Lives}/{maxLives}");
        Changed?.Invoke(Lives);

        // 목숨 0: 라인 정지. 상태 전환은 GameRoot가 맡는다.
        if (Lives <= 0) gameRoot.EndGame(GameRoot.EndReason.LineStop);
    }
}
