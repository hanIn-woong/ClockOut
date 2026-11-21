using System;
using UnityEngine;

// 벨트 고장 진행 (docs/spec-sub-content.md SUB-3): 대기 → 예고 → 고장(부품 정체) → 수리 완료 → 대기.
// 언제 어느 구역이 고장 날지, 수리 입력(Space/패드 A 꾹 누르기)과 수리 기한만 맡는다.
// 부품이 멈추는 것은 Conveyor가, 그림과 게이지는 BeltBreakView가 이 클래스의 값을 읽어서 처리한다.
// 구조는 InterruptionDirector와 같다 (상태 + 타이머 + 이벤트). 시간은 Time.deltaTime이라 일시정지 중에는 멈춘다.
public class BeltBreak : MonoBehaviour
{
    public enum Phase { Idle, Warning, Broken }

    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Difficulty difficulty;
    [SerializeField] private Clock clock;
    [SerializeField] private Worker worker;
    [SerializeField] private WorkerInput input;
    [SerializeField] private Conveyor conveyor;
    [SerializeField] private InterruptionDirector interruptions; // 방해 이벤트와 겹치지 않게 서로 기다린다
    [SerializeField] private WeekRunner week;                    // 오늘 고장 빈도(끔·낮음·정상)

    [Header("발생 규칙")]
    [SerializeField] private int startStep = 3;           // 이 단계부터 발생
    [SerializeField] private float firstDelay = 8f;       // 시작 단계가 된 뒤 첫 고장까지 (초)
    [SerializeField] private float minInterval = 35f;     // 수리가 끝난 뒤 다음 고장까지 (초, NORMAL 기준)
    [SerializeField] private float maxInterval = 50f;
    [SerializeField] private float noBreakBeforeEnd = 15f; // 퇴근까지 이만큼 미만이 남았으면 새 고장을 내지 않는다
    [SerializeField, Range(0f, 1f)] private float sameZoneWeight = 0.25f; // 직전에 고장 난 구역의 가중치 (완전히 막지는 않는다)

    [Header("예고·수리")]
    [SerializeField] private float warningSeconds = 1.5f;
    [SerializeField] private float repairSeconds = 1.5f;   // 꾹 누르는 시간 합계. 중간에 떼도 진행은 남는다
    [SerializeField] private float repairDeadline = 8f;    // NORMAL 기준. 이 시간이 지날 때마다 목숨 -1 (난이도 배율이 곱해진다)

    public Phase CurrentPhase { get; private set; }
    // 예고 중이거나 고장 중이다 (방해 이벤트가 이 값을 보고 기다린다).
    public bool IsActive => CurrentPhase != Phase.Idle;
    public bool IsBroken => CurrentPhase == Phase.Broken;
    // 예고 중이거나 고장 난 구역 번호 (0~3, 구역1~4)
    public int BrokenZone { get; private set; } = -1;
    // 고장 지점 x: 그 구역의 들어오는 쪽(기계 쪽) 끝
    public float BlockX => worker.GetStandX(BrokenZone) - conveyor.Direction * worker.ZoneWidth * 0.5f;
    public float RepairProgress { get; private set; }      // 0~1
    public float DeadlineRemaining { get; private set; }   // 지금 기한에서 남은 시간 (초)
    public float DeadlineTotal { get; private set; }

    public event Action<int> WarningStarted;               // 인자: 구역
    public event Action<int> Broke;
    public event Action<float> RepairProgressChanged;      // 0~1
    public event Action DeadlineMissed;
    public event Action<int> Repaired;

    private float phaseTimer;
    private float countdown;
    private bool scheduled;
    private int lastZone = -1;
    private float repairTime;   // 지금까지 누른 시간 합계

    private void OnDisable()
    {
        worker.SetRepairing(false);
    }

    private void Update()
    {
        if (!gameRoot.IsPlaying) return;

        switch (CurrentPhase)
        {
            case Phase.Idle:
                UpdateSchedule();
                break;

            case Phase.Warning:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f) BeginBroken();
                break;

            case Phase.Broken:
                UpdateBroken();
                break;
        }
    }

    // 시작 단계 전에는 세지 않고, 시작 단계가 되면 첫 지연 뒤에 고장을 낸다.
    private void UpdateSchedule()
    {
        float rate = week != null ? week.BeltBreakRate : 1f;
        if (rate <= 0f) return; // 오늘은 꺼져 있다

        if (difficulty.Step < startStep)
        {
            scheduled = false;
            return;
        }

        if (!scheduled)
        {
            scheduled = true;
            countdown = firstDelay;
        }

        countdown -= Time.deltaTime;
        if (countdown > 0f) return;

        // 방해 이벤트가 진행 중이면 끝날 때까지 기다린다. 퇴근이 가까우면 내지 않는다.
        if (interruptions != null && interruptions.CurrentPhase != InterruptionDirector.Phase.Idle) return;
        if (clock != null && clock.Remaining < noBreakBeforeEnd) return;

        Trigger(PickZone());
    }

    // 예고를 시작한다. 이미 진행 중이면 무시한다.
    public void Trigger(int zone)
    {
        if (CurrentPhase != Phase.Idle) return;

        BrokenZone = Mathf.Clamp(zone, 0, Worker.PileIndex - 1);
        CurrentPhase = Phase.Warning;
        phaseTimer = warningSeconds;

        Debug.Log($"[BeltBreak] 예고: 구역{BrokenZone + 1}");
        WarningStarted?.Invoke(BrokenZone);
    }

    private void BeginBroken()
    {
        CurrentPhase = Phase.Broken;
        RepairProgress = 0f;
        repairTime = 0f;
        DeadlineTotal = repairDeadline * GameSettings.RepairDeadlineMultiplier;
        DeadlineRemaining = DeadlineTotal;

        // 고장 순간 그 구역에 서 있던 노동자는 경직된다.
        if (worker.ZoneIndex == BrokenZone) worker.Stagger();

        Debug.Log($"[BeltBreak] 고장: 구역{BrokenZone + 1} (기한 {DeadlineTotal:0}초)");
        Broke?.Invoke(BrokenZone);
        RepairProgressChanged?.Invoke(0f);
    }

    private void UpdateBroken()
    {
        // 수리: 고장 난 구역에 서서 연타 키를 꾹 누르는 동안 게이지가 찬다. 이동하거나 떼면 끊기지만 진행은 남는다.
        bool canRepair = worker.ZoneIndex == BrokenZone
            && (worker.State == Worker.WorkerState.Idle || worker.State == Worker.WorkerState.Repairing)
            && input.IsMashHeld;
        worker.SetRepairing(canRepair);

        if (canRepair)
        {
            repairTime += Time.deltaTime;
            RepairProgress = Mathf.Clamp01(repairTime / repairSeconds);
            RepairProgressChanged?.Invoke(RepairProgress);

            if (RepairProgress >= 1f)
            {
                EndBroken();
                return;
            }
        }

        // 기한: 지날 때마다 목숨 -1, 기한은 처음부터 다시.
        DeadlineRemaining -= Time.deltaTime;
        if (DeadlineRemaining <= 0f)
        {
            Debug.Log("[BeltBreak] 수리 기한 초과");
            DeadlineRemaining = DeadlineTotal;
            DeadlineMissed?.Invoke();
        }
    }

    private void EndBroken()
    {
        worker.SetRepairing(false);
        int zone = BrokenZone;
        lastZone = zone;
        CurrentPhase = Phase.Idle;
        BrokenZone = -1;
        countdown = NextInterval();

        Debug.Log($"[BeltBreak] 수리 완료: 구역{zone + 1}");
        Repaired?.Invoke(zone);
    }

    // 다음 고장까지 간격. 난이도 배율을 곱하고, 오늘 빈도가 낮음이면 그만큼 늘린다(0.5면 2배).
    private float NextInterval()
    {
        float rate = week != null ? Mathf.Max(week.BeltBreakRate, 0.01f) : 1f;
        return UnityEngine.Random.Range(minInterval, maxInterval) * GameSettings.BeltBreakIntervalMultiplier / rate;
    }

    // 구역 1~4 중 무작위. 노동자가 서 있는 구역도 후보. 직전에 고장 난 구역은 가중치를 낮춘다.
    private int PickZone()
    {
        int zones = Worker.PileIndex; // 구역 수 (더미 제외)
        float total = 0f;
        var weights = new float[zones];
        for (int i = 0; i < zones; i++)
        {
            weights[i] = i == lastZone ? sameZoneWeight : 1f;
            total += weights[i];
        }

        float pick = UnityEngine.Random.value * total;
        for (int i = 0; i < zones; i++)
        {
            pick -= weights[i];
            if (pick <= 0f) return i;
        }
        return zones - 1;
    }
}
