using System;
using UnityEngine;
using UnityEngine.Serialization;

// 난이도 곡선 (PRD 2.9). 근무 경과 시간으로 단계(0~5, 총 6단계)를 정하고,
// 단계에 따라 벨트 속도, 1박 길이, 패턴 사이 쉼을 선형으로 바꾼다. 값만 계산하고 벨트를 직접 움직이지 않는다.
public class Difficulty : MonoBehaviour
{
    [SerializeField] private Clock clock;
    [SerializeField] private WeekRunner week;   // 요일마다 곡선 시작 시점을 앞당긴다 (PRD 2.12)

    [Header("난이도 (PRD 5장)")]
    [SerializeField] private float firstStepSeconds = 20f;   // 0단계(튜토리얼 구간) 길이 (초)
    [SerializeField] private float stepSeconds = 32f;        // 1단계부터의 단계 간격 (초). 25 → 32: 후반 상승을 완만하게 (5단계는 148초)
    [SerializeField] private int maxStep = 5;                // 0~5
    [SerializeField] private float minSpeed = 2.0f;          // 0단계 벨트 속도 (units/초, 플레이 테스트로 PRD 2.9의 1.4에서 상향)
    [SerializeField] private float maxSpeed = 2.4f;          // 5단계 벨트 속도
    [FormerlySerializedAs("maxSpawnInterval")]
    [SerializeField] private float maxBeatLength = 2.2f;     // 0단계 1박 길이 (초, PRD 2.9)
    [FormerlySerializedAs("minSpawnInterval")]
    [SerializeField] private float minBeatLength = 1.2f;     // 5단계 1박 길이. 1.0 → 1.2: 후반 부품 간격을 넓힘
    [SerializeField] private float maxRestBeats = 1f;        // 0단계 패턴 사이 쉼 (박)
    [SerializeField] private float minRestBeats = 0.5f;      // 5단계 패턴 사이 쉼

    // 현재 단계. 0단계는 firstStepSeconds 동안 이어지고, 그 뒤로 stepSeconds마다 1단계씩 오른다.
    // maxStep을 넘지 않는다. 0단계는 규칙을 익히는 튜토리얼 구간이라 짧게 둔다.
    public int Step
    {
        get
        {
            // 요일 보정: 화요일이면 10초 지점의 난이도에서 시작한다. 하루 길이(Clock)는 그대로다.
            float elapsed = clock.Elapsed + week.StartOffset;
            if (elapsed < firstStepSeconds) return 0;
            return Mathf.Min(1 + Mathf.FloorToInt((elapsed - firstStepSeconds) / stepSeconds), maxStep);
        }
    }

    // 0단계에서 0, 최대 단계에서 1
    private float Progress => (float)Step / maxStep;

    public float Speed => Mathf.Lerp(minSpeed, maxSpeed, Progress) * GameSettings.SpeedMultiplier;
    // 1박의 길이(초). 부품 간격은 이 값에 박자 패턴의 숫자를 곱해 정한다.
    public float BeatLength => Mathf.Lerp(maxBeatLength, minBeatLength, Progress) * GameSettings.BeatMultiplier;

    // 패턴이 끝난 뒤 다음 패턴까지의 쉼 (박)
    public float RestBeats => Mathf.Lerp(maxRestBeats, minRestBeats, Progress);

    // 단계가 바뀔 때 한 번 발생한다. 새 단계 번호를 알려 준다.
    public event Action<int> StepChanged;

    private int lastStep;

    private void Start()
    {
        LogStep();
    }

    private void Update()
    {
        if (Step == lastStep) return;

        lastStep = Step;
        LogStep();
        StepChanged?.Invoke(lastStep);
    }

    // [임시 확인용] 단계가 바뀔 때 난이도 값을 Console에 남긴다 (단계별 값 확인).
    private void LogStep()
    {
        Debug.Log($"[Difficulty] 단계 {Step}: 속도 {Speed:0.00}, 1박 {BeatLength:0.00}초, 쉼 {RestBeats:0.00}박");
    }
}
