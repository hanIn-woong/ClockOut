using UnityEngine;

// 난이도 곡선 (PRD 2.6). 근무 경과 시간으로 단계(0~5, 총 6단계)를 정하고,
// 단계에 따라 벨트 속도와 생성 간격을 선형으로 바꾼다. 값만 계산하고 벨트를 직접 움직이지 않는다.
public class Difficulty : MonoBehaviour
{
    [SerializeField] private Clock clock;

    [Header("난이도 (PRD 5장)")]
    [SerializeField] private float stepSeconds = 30f;        // 단계 간격 (초)
    [SerializeField] private int maxStep = 5;                // 0~5
    [SerializeField] private float minSpeed = 3f;            // 0단계 벨트 속도 (units/초)
    [SerializeField] private float maxSpeed = 6f;            // 5단계 벨트 속도
    [SerializeField] private float maxSpawnInterval = 1.5f;  // 0단계 생성 간격 (초)
    [SerializeField] private float minSpawnInterval = 0.7f;  // 5단계 생성 간격

    // 현재 단계. 근무 경과 시간을 단계 간격으로 나눈 몫이며, maxStep을 넘지 않는다.
    public int Step => Mathf.Min(Mathf.FloorToInt(clock.Elapsed / stepSeconds), maxStep);

    // 0단계에서 0, 최대 단계에서 1
    private float Progress => (float)Step / maxStep;

    public float Speed => Mathf.Lerp(minSpeed, maxSpeed, Progress);
    public float SpawnInterval => Mathf.Lerp(maxSpawnInterval, minSpawnInterval, Progress);

    private int lastStep = -1;

    private void Update()
    {
        // [임시 확인용] 단계가 바뀔 때만 Console에 값을 남긴다. 속도 변화를 눈으로 확인하는 용도.
        if (Step == lastStep) return;

        lastStep = Step;
        Debug.Log($"[Difficulty] {Step}단계 · 속도 {Speed:0.00} · 생성 간격 {SpawnInterval:0.00}");
    }
}
