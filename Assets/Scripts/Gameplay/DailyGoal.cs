using System;
using UnityEngine;

public enum GoalState { InProgress, Achieved, Failed }

// 오늘의 목표 (WEEK-3, docs/spec-week-content.md). 요일마다 목표 하나를 집계하고 상태를 판정한다.
// 판정은 여기서만 하고, HUD·결과 화면은 읽기만 한다. 퇴근에 성공한 날만 인정된다(라인 정지면 ResultScreen이 쓰지 않는다).
// 기존 이벤트를 구독만 하므로 다른 규칙 스크립트는 건드리지 않는다.
public class DailyGoal : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private WeekRunner week;
    [SerializeField] private Gauge gauge;
    [SerializeField] private Judge judge;
    [SerializeField] private InterruptionDirector interruptions;
    [SerializeField] private BeltBreak beltBreak;

    public DailyGoalType Type => week.Today.goalType;
    public int Target => week.Today.goalTarget;
    public GoalState State { get; private set; } = GoalState.InProgress;

    // 진행 수: 급한 주문 완료, 직접 턴 방해, 제때 뺀 끼임, 실수 횟수 (목표 종류에 따라 다르다)
    public int Count { get; private set; }

    // 상태나 진행 수가 바뀔 때마다 알린다.
    public event Action Changed;

    private int lastLives;

    private void OnEnable()
    {
        gameRoot.StateChanged += OnStateChanged;
        gauge.Changed += OnLives;
        judge.Judged += OnJudged;
        Part.Revoked += OnRevoked;
        interruptions.Released += OnReleased;
        beltBreak.Repaired += OnRepaired;
        beltBreak.DeadlineMissed += OnDeadlineMissed;
    }

    private void OnDisable()
    {
        gameRoot.StateChanged -= OnStateChanged;
        gauge.Changed -= OnLives;
        judge.Judged -= OnJudged;
        Part.Revoked -= OnRevoked;
        interruptions.Released -= OnReleased;
        beltBreak.Repaired -= OnRepaired;
        beltBreak.DeadlineMissed -= OnDeadlineMissed;
    }

    // 근무가 시작될 때마다 새로 시작한다 (일시정지는 상태 전환이 아니라서 이어진다).
    private void OnStateChanged(GameRoot.GameState state)
    {
        if (state != GameRoot.GameState.Playing) return;
        State = GoalState.InProgress;
        Count = 0;
        lastLives = gauge.Lives;
        Changed?.Invoke();
    }

    // 퇴근 때 아직 진행 중인 목표를 조건으로 최종 판정한다. 달성했으면 true.
    public bool Finalize()
    {
        if (State == GoalState.InProgress)
        {
            switch (Type)
            {
                case DailyGoalType.NoLifeLost: Set(GoalState.Achieved); break;
                case DailyGoalType.MistakesAtMost: Set(GoalState.Achieved); break; // 넘으면 그 순간 이미 실패했다
                case DailyGoalType.RushCompleted: Set(GoalState.Failed); break;    // 목표 수에 닿으면 그 순간 달성했다
                // 방해·끼임은 한 번도 안 나온 날은 공짜 달성을 막으려고 실패 (스펙 WEEK-3)
                default: Set(Count >= 1 ? GoalState.Achieved : GoalState.Failed); break;
            }
        }
        return State == GoalState.Achieved;
    }

    private bool Active => gameRoot.State == GameRoot.GameState.Playing && State == GoalState.InProgress;

    // 목숨이 줄면 실패 (점수 회복으로 되찾아도 이미 실패)
    private void OnLives(int lives)
    {
        bool lost = lives < lastLives;
        lastLives = lives;
        if (lost && Active && Type == DailyGoalType.NoLifeLost) Set(GoalState.Failed);
    }

    private void OnJudged(JudgeResult result, int keyCount)
    {
        if (!Active) return;

        if (Type == DailyGoalType.MistakesAtMost && result == JudgeResult.Mistake)
        {
            Count++;
            Set(Count > Target ? GoalState.Failed : GoalState.InProgress);
        }
        // 급한 주문은 벨트에서 등급을 받고 끝낸 것만 센다. 선반 처리(Cleared)는 LastWasRush가 false라 제외된다.
        else if (Type == DailyGoalType.RushCompleted && judge.LastWasRush
                 && (result == JudgeResult.Perfect || result == JudgeResult.Great || result == JudgeResult.Good))
        {
            Count++;
            Set(Count >= Target ? GoalState.Achieved : GoalState.InProgress);
        }
    }

    // 급한 주문으로 완료했던 부품이 취소되면 센 것을 하나 뺀다 (이미 달성한 뒤에는 그대로).
    private void OnRevoked(Part part)
    {
        if (!Active || Type != DailyGoalType.RushCompleted || !part.GradedAsRush) return;
        Count = Mathf.Max(0, Count - 1);
        Set(GoalState.InProgress);
    }

    private void OnReleased(InterruptionData data, bool byInput)
    {
        if (!Active || Type != DailyGoalType.InterruptionsByInput) return;
        if (!byInput) { Set(GoalState.Failed); return; }
        Count++;
        Set(GoalState.InProgress);
    }

    private void OnRepaired(int zone)
    {
        if (!Active || Type != DailyGoalType.JamsInTime) return;
        Count++;
        Set(GoalState.InProgress);
    }

    private void OnDeadlineMissed()
    {
        if (Active && Type == DailyGoalType.JamsInTime) Set(GoalState.Failed);
    }

    // 상태를 바꾸고 알린다. 상태가 같아도 진행 수가 바뀐 경우라 알린다.
    private void Set(GoalState next)
    {
        State = next;
        Changed?.Invoke();
    }

    // 출근 화면용: "급한 주문 5개 완료"
    public string TargetText
    {
        get
        {
            switch (Type)
            {
                case DailyGoalType.NoLifeLost: return "목숨을 잃지 않고 퇴근";
                case DailyGoalType.InterruptionsByInput: return "방해 이벤트를 모두 직접 털기";
                case DailyGoalType.RushCompleted: return $"급한 주문 {Target}개 완료";
                case DailyGoalType.JamsInTime: return "벨트 고장을 모두 기한 안에 수리하기";
                default: return $"실수 {Target}회 이하";
            }
        }
    }

    // HUD용 짧은 문구: "목표 급한 주문 3/5". 상태는 끝에 붙인다.
    public string HudText
    {
        get
        {
            string body;
            switch (Type)
            {
                case DailyGoalType.NoLifeLost: body = "목숨 유지"; break;
                case DailyGoalType.InterruptionsByInput: body = $"방해 직접 털기 {Count}회"; break;
                case DailyGoalType.RushCompleted: body = $"급한 주문 {Count}/{Target}"; break;
                case DailyGoalType.JamsInTime: body = $"고장 제때 수리 {Count}회"; break;
                default: body = $"실수 {Count}/{Target} 이하"; break;
            }
            return "목표 " + body + (State == GoalState.Achieved ? " 달성" : State == GoalState.Failed ? " 실패" : "");
        }
    }
}
