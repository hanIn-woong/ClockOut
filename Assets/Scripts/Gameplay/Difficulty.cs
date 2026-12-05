using System;
using UnityEngine;
using UnityEngine.Serialization;

// 난이도 곡선 (PRD 2.9). 근무 경과 시간으로 단계(0~5, 총 6단계)를 정한다.
// 단계는 부품·패턴 해금에, 연속 진행도(경과 ÷ rampSeconds)는 벨트 속도, 1박 길이, 패턴 사이 쉼에 쓴다.
// 속도·간격이 단계마다 한꺼번에 바뀌는 계단을 없애려는 것이다. 값만 계산하고 벨트를 직접 움직이지 않는다.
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
    [SerializeField] private float maxBeatLength = 1.75f;    // 진행도 0의 1박 길이 (초). 2.2 → 1.75: 초반 여유를 줄임
    [FormerlySerializedAs("minSpawnInterval")]
    [SerializeField] private float minBeatLength = 1.35f;    // 진행도 1의 1박 길이. 1.2 → 1.35: 후반 부품 간격을 넓힘
    [SerializeField] private float maxRestBeats = 1f;        // 0단계 패턴 사이 쉼 (박)
    [SerializeField] private float minRestBeats = 0.6f;      // 진행도 1의 패턴 사이 쉼
    [SerializeField] private float rampSeconds = 180f;       // 이 경과 시간에 속도·간격·쉼이 최대가 된다 (하루 길이)

    // 0단계(규칙을 익히는 구간) 길이. HUD 하단 조작 안내를 보여 주는 시간의 기준이다.
    public float FirstStepSeconds => firstStepSeconds;

    // 현재 단계. 0단계는 firstStepSeconds 동안 이어지고, 그 뒤로 stepSeconds마다 1단계씩 오른다.
    // maxStep을 넘지 않는다. 0단계는 규칙을 익히는 튜토리얼 구간이라 짧게 둔다.
    public int Step
    {
        get
        {
            // 요일 보정: 화요일이면 10초 지점의 난이도에서 시작한다. 하루 길이(Clock)는 그대로다.
            float elapsed = Elapsed;
            if (elapsed < firstStepSeconds) return 0;
            return Mathf.Min(1 + Mathf.FloorToInt((elapsed - firstStepSeconds) / stepSeconds), maxStep);
        }
    }

    // 요일 보정을 더한 경과 시간. Step과 Progress가 같은 값을 쓴다.
    private float Elapsed => clock.Elapsed + week.StartOffset;

    // 연속 진행도. 0에서 시작해 rampSeconds에 1이 된다. 단계와 달리 계단 없이 조금씩 오른다.
    private float Progress => Mathf.Clamp01(Elapsed / rampSeconds);

    public float Speed => Mathf.Lerp(minSpeed, maxSpeed, Progress) * GameSettings.SpeedMultiplier;
    // 1박의 길이(초). 부품 간격은 이 값에 박자 패턴의 숫자를 곱해 정한다.
    public float BeatLength => Mathf.Lerp(maxBeatLength, minBeatLength, Progress) * GameSettings.BeatMultiplier * (InFinalRush ? week.Today.finalRushBeatMultiplier : 1f);

    // 금요일 마감 폭주: 퇴근 전 finalRushSeconds 동안 부품 간격(1박)이 짧아진다. 속도는 그대로다.
    public bool InFinalRush => week.Today.finalRushSeconds > 0f && clock.Remaining <= week.Today.finalRushSeconds;

    public float FinalRushSeconds => week.Today.finalRushSeconds;

    // 폭주가 시작되는 순간 한 번 발생한다 (HUD가 "마감 30초 전!"을 띄운다).
    public event Action FinalRushStarted;
    private bool rushNotified;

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
        if (InFinalRush && !rushNotified)
        {
            rushNotified = true;
            Debug.Log($"[Difficulty] 마감 폭주 시작: 1박 {BeatLength:0.00}초");
            FinalRushStarted?.Invoke();
        }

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
