using System;
using UnityEngine;

// 부품 끼임 진행 (docs/spec-jam-extend.md REV-3). 코드 이름은 옛 이름 BeltBreak 그대로 (씬 참조 보호).
// 대기 → 예고 → 끼일 부품 기다림(Catching) → 끼임(Broken, 부품 정체) → 빼냄 → 대기.
// 언제 어느 구역이 고장 날지, 수리 입력(Space/패드 A 꾹 누르기)과 수리 기한만 맡는다.
// 부품이 멈추는 것은 Conveyor가, 그림과 게이지는 BeltBreakView가 이 클래스의 값을 읽어서 처리한다.
// 구조는 InterruptionDirector와 같다 (상태 + 타이머 + 이벤트). 시간은 Time.deltaTime이라 일시정지 중에는 멈춘다.
public class BeltBreak : MonoBehaviour
{
    // Catching: 예고가 끝나고 입구(BlockX)에 처음 닿는 부품이 끼기를 기다리는 중 (기한은 아직 안 흐른다)
    public enum Phase { Idle, Warning, Catching, Broken }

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
    [SerializeField, Range(0f, 1f)] private float jamDefectChance = 0.5f; // 빼낸 부품이 불량이 될 확률 (0이면 항상 일반)

    public Phase CurrentPhase { get; private set; }
    // 예고 중이거나 고장 중이다 (방해 이벤트가 이 값을 보고 기다린다).
    public bool IsActive => CurrentPhase != Phase.Idle;
    public bool IsBroken => CurrentPhase == Phase.Broken;
    public bool IsCatching => CurrentPhase == Phase.Catching;
    // 끼인 부품 (Broken 동안에만 있다)
    public Part JammedPart { get; private set; }
    // 예고 중이거나 고장 난 구역 번호 (0~3, 구역1~4)
    public int BrokenZone { get; private set; } = -1;
    // 고장 지점 x: 그 구역의 들어오는 쪽(기계 쪽) 끝
    public float BlockX => worker.GetStandX(BrokenZone) - conveyor.Direction * worker.ZoneWidth * 0.5f;
    public float RepairProgress { get; private set; }      // 0~1
    public float DeadlineRemaining { get; private set; }   // 지금 기한에서 남은 시간 (초)
    public float DeadlineTotal { get; private set; }

    public event Action<int> WarningStarted;               // 인자: 구역
    public event Action<int> Broke;
    public event Action<Part> Jammed;                      // 부품이 끼인 순간 (연출용)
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
                if (phaseTimer <= 0f) CurrentPhase = Phase.Catching; // 끼일 부품은 Conveyor가 Jam으로 알려 준다
                if (UpdateRepair()) EndBroken(); // 끼이기 전에 미리 고치기
                break;

            case Phase.Catching:
                if (UpdateRepair()) EndBroken();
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
        RepairProgress = 0f;
        repairTime = 0f;

        Debug.Log($"[BeltBreak] 예고: 구역{BrokenZone + 1}");
        WarningStarted?.Invoke(BrokenZone);
    }

    // Conveyor가 부른다: 입구(BlockX)에 처음 닿은 부품이 끼었다. 이 순간부터 수리 기한이 흐른다.
    public void Jam(Part part)
    {
        if (CurrentPhase != Phase.Catching) return;

        JammedPart = part;
        part.SetJammed(true);
        BeginBroken();
        Jammed?.Invoke(part);
    }

    private void BeginBroken()
    {
        CurrentPhase = Phase.Broken; // 예고 중에 눌러 둔 수리 진행(RepairProgress)은 그대로 이어진다
        DeadlineTotal = repairDeadline * GameSettings.RepairDeadlineMultiplier;
        DeadlineRemaining = DeadlineTotal;

        Debug.Log($"[BeltBreak] 부품 끼임: 구역{BrokenZone + 1} (기한 {DeadlineTotal:0}초)");
        Broke?.Invoke(BrokenZone);
        RepairProgressChanged?.Invoke(RepairProgress);
    }

    private void UpdateBroken()
    {
        if (UpdateRepair())
        {
            EndBroken();
            return;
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

    // 수리: 고장 난 구역에 서서 연타 키를 꾹 누르는 동안 게이지가 찬다. 이동하거나 떼면 끊기지만 진행은 남는다.
    // 예고·대기(Catching) 중에도 같은 규칙이다 (부품이 끼기 전에 미리 고치는 것). 다 찼으면 true.
    private bool UpdateRepair()
    {
        bool canRepair = worker.ZoneIndex == BrokenZone
            && (worker.State == Worker.WorkerState.Idle || worker.State == Worker.WorkerState.Repairing)
            && input.IsMashHeld;
        worker.SetRepairing(canRepair);
        if (!canRepair) return false;

        repairTime += Time.deltaTime;
        RepairProgress = Mathf.Clamp01(repairTime / repairSeconds);
        RepairProgressChanged?.Invoke(RepairProgress);
        return RepairProgress >= 1f;
    }

    // 수리 끝. 끼인 부품이 있으면 빼내고(없으면 미리 고친 것), 다음 고장 일정을 잡는다.
    private void EndBroken()
    {
        worker.SetRepairing(false);
        bool wasJammed = JammedPart != null;
        ReleaseJammedPart();
        int zone = BrokenZone;
        lastZone = zone;
        CurrentPhase = Phase.Idle;
        BrokenZone = -1;
        countdown = NextInterval();

        Debug.Log($"[BeltBreak] 수리 완료: 구역{zone + 1} (끼인 부품 {(wasJammed ? "있음" : "없음, 미리 고침")})");
        Repaired?.Invoke(zone);
    }

    // 빼낸 부품을 원래 그림으로 돌리고, 확률로 불량이 되게 한다 (docs/spec-jam-extend.md REV-3).
    // 원래 불량이면 그대로 불량. 처리를 마친 부품이 불량이 되면 완료가 취소된다. 급한 주문이 불량이 되면 꼬리표가 떨어진다 (SetVariant가 이전 표식을 지운다).
    // 이 날 불량 규칙이 꺼져 있으면(DefectRate 0) 불량으로 바꾸지 않는다.
    private void ReleaseJammedPart()
    {
        Part part = JammedPart;
        JammedPart = null;
        if (part == null) return;

        part.SetJammed(false);

        if (part.Variant == PartVariant.Defective) return;
        if (week != null && week.DefectRate <= 0f) return;
        if (UnityEngine.Random.value < jamDefectChance)
        {
            part.SetVariant(PartVariant.Defective, conveyor.DefectMarkFor(part.Type));
            part.RevokeDone(); // 이미 처리를 마친 부품이면 완료를 취소해 일반 불량품처럼 만든다 (점수도 되돌림)
        }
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
