using System;
using UnityEngine;

// 실수 패널티 (PRD 2.6): 실수가 쌓이면 패널티 칸이 하나 찬다. 키를 아무렇게나 연타하는 것을 막기 위한 규칙이다.
// 패널티 칸은 더미 개수와 합쳐서 게이지(Gauge)가 센다. 시간이 지나면 한 칸씩 회복한다.
// 판정 결과(Judged)를 받아서 칸 수만 계산한다.
public class MistakePenalty : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Judge judge;

    [Header("패널티 (PRD 2.6, 임시 값)")]
    [SerializeField, Min(1)] private int mistakesPerCell = 3;      // 실수 몇 번마다 칸이 차는가
    [SerializeField, Min(1f)] private float recoverSeconds = 20f;  // 칸 하나가 회복되는 데 걸리는 시간 (초)

    // 지금 찬 패널티 칸 수
    public int Cells { get; private set; }

    // 다음 칸이 차기까지 쌓인 실수 수 (0 ~ mistakesPerCell - 1)
    public int MistakeProgress { get; private set; }
    public int MistakesPerCell => mistakesPerCell;

    // 칸 수나 실수 누적이 바뀔 때마다 한 번 발생한다.
    public event Action Changed;

    private float recoverTimer; // 가장 오래된 칸이 회복될 때까지 남은 시간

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
        // 시간은 Time.deltaTime이라 일시정지(timeScale 0)에 멈춘다.
        if (!gameRoot.IsPlaying || Cells == 0) return;

        recoverTimer -= Time.deltaTime;
        if (recoverTimer > 0f) return;

        Cells--;
        recoverTimer = recoverSeconds; // 아직 칸이 남아 있으면 다음 칸의 회복을 이어서 센다
        Debug.Log($"[Penalty] 회복: 패널티 칸 {Cells}");
        Changed?.Invoke();
    }

    private void OnJudged(JudgeResult result, int keyCount)
    {
        if (result != JudgeResult.Mistake) return;

        MistakeProgress++;
        if (MistakeProgress >= mistakesPerCell)
        {
            MistakeProgress = 0;
            Cells++;
            if (Cells == 1) recoverTimer = recoverSeconds; // 첫 칸이 찰 때 회복 시간을 센다
            Debug.Log($"[Penalty] 패널티 칸 {Cells}");
        }

        Changed?.Invoke();
    }
}
