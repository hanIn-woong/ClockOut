using System;
using System.Collections.Generic;
using UnityEngine;

// 방해 이벤트 진행 (PRD 3.1, 3.3): 대기 → 예고 → 묶임 → 해제 → 대기.
// 언제 어떤 이벤트를 낼지, 해제 입력을 세는 것만 맡는다. 이벤트별 그림·연출은 이 클래스의 이벤트를 받아서 따로 붙인다.
// 시간은 Time.deltaTime으로 센다. 일시정지(timeScale 0) 중에는 이벤트 시간도 멈춘다.
public class InterruptionDirector : MonoBehaviour
{
    public enum Phase { Idle, Warning, Bound }

    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Difficulty difficulty;
    [SerializeField] private Worker worker;
    [SerializeField] private WorkerInput input;
    [SerializeField] private BeltBreak beltBreak;   // 벨트 고장과 겹치지 않게 서로 기다린다
    [SerializeField] private WeekRunner week;   // 오늘 방해 이벤트 빈도(끔·낮음·정상)

    [Header("나올 수 있는 이벤트")]
    [SerializeField] private InterruptionData[] interruptions;

    [Header("발생 규칙 (PRD 3.3)")]
    [SerializeField] private int startStep = 2;            // 이 단계부터 발생
    [SerializeField] private float firstDelay = 5f;        // 시작 단계가 된 뒤 첫 이벤트까지 (초)
    [SerializeField] private float minInterval = 20f;      // 이벤트가 끝난 뒤 다음 이벤트까지 (초)
    [SerializeField] private float maxInterval = 30f;
    [SerializeField] private int maxSameInRow = 2;         // 같은 이벤트가 이 횟수를 넘겨 연속으로 나오지 않는다

    public Phase CurrentPhase { get; private set; }
    public InterruptionData Current { get; private set; }
    public int ReleaseProgress { get; private set; }
    // 이번 묶임에서 필요한 해제 횟수 (이벤트 값 × 난이도 배율)
    private int requiredCount;

    // 예고가 시작될 때 (머리 위 "!", 경고 효과음)
    public event Action<InterruptionData> WarningStarted;
    // 묶임이 시작될 때
    public event Action<InterruptionData> BoundStarted;
    // 해제 입력이 인정될 때마다. 인자: 지금까지 횟수, 필요한 횟수
    public event Action<int, int> ProgressChanged;
    // 묶임이 풀릴 때. 인자: 이벤트, 입력으로 풀었는지(true) 시간이 다 돼서 풀렸는지(false)
    public event Action<InterruptionData, bool> Released;

    private float phaseTimer;     // 예고·묶임이 끝날 때까지 남은 시간
    private float countdown;      // 다음 이벤트까지 남은 시간
    private bool scheduled;       // 시작 단계에 들어와서 countdown을 정했는가
    private int lastDirection;    // 번갈아 입력에서 직전 방향
    private InterruptionData lastType;
    private int sameCount;

    private void OnEnable()
    {
        input.MoveRequested += OnMoveRequested;
        input.MashPressed += OnMashPressed;
    }

    private void OnDisable()
    {
        input.MoveRequested -= OnMoveRequested;
        input.MashPressed -= OnMashPressed;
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
                if (phaseTimer <= 0f) BeginBound();
                break;

            case Phase.Bound:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f) EndBound(false); // 최대 지속 시간이 지나면 자동으로 풀린다
                break;
        }
    }

    // 시작 단계 전에는 세지 않고, 시작 단계가 되면 첫 지연 뒤에 이벤트를 낸다.
    private void UpdateSchedule()
    {
        if (interruptions == null || interruptions.Length == 0) return;

        // 오늘 이 콘텐츠가 꺼져 있으면(EASY 튜토리얼 주간 월요일) 내지 않는다.
        float rate = week != null ? week.InterruptionRate : 1f;
        if (rate <= 0f) return;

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
        if (countdown <= 0f && !(beltBreak != null && beltBreak.IsActive)) Trigger(PickNext()); // 벨트 고장 중이면 끝날 때까지 기다린다
    }

    // 예고를 시작한다. 이미 이벤트가 진행 중이면 무시한다(겹치지 않음).
    public void Trigger(InterruptionData data)
    {
        if (CurrentPhase != Phase.Idle || data == null) return;

        Current = data;
        CurrentPhase = Phase.Warning;
        phaseTimer = data.WarningSeconds;

        // 같은 종류가 연속으로 나온 횟수를 센다.
        sameCount = (data == lastType) ? sameCount + 1 : 1;
        lastType = data;

        Debug.Log($"[Interruption] 예고: {data.DisplayName}");
        WarningStarted?.Invoke(data);
    }

    private void BeginBound()
    {
        CurrentPhase = Phase.Bound;
        phaseTimer = Current.MaxBoundSeconds;
        ReleaseProgress = 0;
        lastDirection = 0;
        requiredCount = Mathf.Max(1, Mathf.RoundToInt(Current.ReleaseCount * GameSettings.ReleaseCountMultiplier));

        worker.Bind();

        Debug.Log($"[Interruption] 묶임: {Current.DisplayName} (해제 {requiredCount}회, 최대 {Current.MaxBoundSeconds}초)");
        BoundStarted?.Invoke(Current);
        ProgressChanged?.Invoke(0, requiredCount);
    }

    private void EndBound(bool byInput)
    {
        InterruptionData finished = Current;

        worker.Release();
        CurrentPhase = Phase.Idle;
        Current = null;
        countdown = NextInterval();

        Debug.Log($"[Interruption] 해제: {finished.DisplayName} ({(byInput ? "입력" : "시간 초과")})");
        Released?.Invoke(finished, byInput);
    }

    // 다음 이벤트까지 간격. 난이도 배율을 곱하고, 오늘 빈도가 낮음이면 그만큼 늘린다(0.5면 2배).
    private float NextInterval()
    {
        float rate = week != null ? Mathf.Max(week.InterruptionRate, 0.01f) : 1f;
        return UnityEngine.Random.Range(minInterval, maxInterval) * GameSettings.InterruptionIntervalMultiplier / rate;
    }

    // 파리: ← / → 를 번갈아. 같은 방향을 계속 누르는 것은 횟수에 세지 않는다.
    private void OnMoveRequested(int direction)
    {
        if (CurrentPhase != Phase.Bound || Current.Input != InterruptionData.ReleaseInput.AlternateArrows) return;
        if (direction == lastDirection) return;

        lastDirection = direction;
        CountRelease();
    }

    // 사장 화면: Space 연타
    private void OnMashPressed()
    {
        if (CurrentPhase != Phase.Bound || Current.Input != InterruptionData.ReleaseInput.MashSpace) return;
        CountRelease();
    }

    private void CountRelease()
    {
        ReleaseProgress++;
        ProgressChanged?.Invoke(ReleaseProgress, requiredCount);

        if (ReleaseProgress >= requiredCount) EndBound(true);
    }

    // 무작위로 고르되, 같은 이벤트가 maxSameInRow번을 넘겨 연속으로 나오지 않게 한다.
    private InterruptionData PickNext()
    {
        var candidates = new List<InterruptionData>();
        foreach (InterruptionData data in interruptions)
        {
            if (data == lastType && sameCount >= maxSameInRow) continue;
            candidates.Add(data);
        }

        // 이벤트가 하나뿐이라 후보가 비면, 어쩔 수 없이 전체에서 고른다.
        if (candidates.Count == 0) candidates.AddRange(interruptions);

        return candidates[UnityEngine.Random.Range(0, candidates.Count)];
    }
}
