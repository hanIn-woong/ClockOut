using System;
using UnityEngine;

// 실수 누적 (PRD 2.6): 실수가 mistakesPerLife번 쌓일 때마다 목숨 -1 (누적은 0으로). 키를 아무렇게나 연타하는 것을 막는 규칙이다.
// 1.x의 패널티 칸과 20초 회복은 없어졌다. 판정 결과(Judged)를 받아서 누적만 센다.
// 목숨을 실제로 깎는 것은 LifeLost를 받는 Gauge다.
public class MistakePenalty : MonoBehaviour
{
    [SerializeField] private Judge judge;

    [Header("실수 (PRD 2.6)")]
    [SerializeField, Min(1)] private int mistakesPerLife = 3; // 실수 몇 번마다 목숨이 줄어드는가

    // 다음 목숨이 줄기까지 쌓인 실수 수 (0 ~ mistakesPerLife - 1)
    public int MistakeProgress { get; private set; }
    public int MistakesPerCell => mistakesPerLife;

    // 실수 누적이 바뀔 때마다 한 번 발생한다.
    public event Action Changed;

    // 실수가 한도에 차서 목숨이 줄어야 할 때 한 번 발생한다.
    public event Action LifeLost;

    private void OnEnable()
    {
        judge.Judged += OnJudged;
    }

    private void OnDisable()
    {
        judge.Judged -= OnJudged;
    }

    private void OnJudged(JudgeResult result, int keyCount)
    {
        // 틀린 키(Mistake)와 급한 주문을 놓친 것(RushLate) 모두 실수로 센다.
        if (result != JudgeResult.Mistake && result != JudgeResult.RushLate) return;

        MistakeProgress++;
        bool lost = MistakeProgress >= mistakesPerLife;
        if (lost) MistakeProgress = 0;

        Changed?.Invoke();
        if (lost) LifeLost?.Invoke();
    }
}
