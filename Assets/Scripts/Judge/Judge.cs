using System;
using UnityEngine;

// 판정 결과 종류. 게이지·점수·화면 표시는 Judged 이벤트를 받아서 처리한다.
public enum JudgeResult { Perfect, Good, Mistake, Missed }

// 작업 키 입력과 벨트 위 부품의 위치를 비교해서 판정한다 (PRD 2.2).
// 부품을 움직이거나 생성하지 않고, 판정 위치 근처 부품을 Conveyor에서 제거하기만 한다.
public class Judge : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Conveyor conveyor;
    [SerializeField] private WorkerInput workerInput;

    [Header("판정 (PRD 5장)")]
    [SerializeField] private float judgeX = -2.5f;        // 판정 위치 (노동자 정면, 노동자 x와 같음)
    [SerializeField] private float perfectRange = 0.3f;  // |d| 이하이면 Perfect
    [SerializeField] private float goodRange = 0.8f;     // |d| 이하이면 Good 범위

    // 판정 구역 표시(JudgeZoneView)가 값을 읽을 수 있도록 공개한다. 값의 원본은 위 필드 하나뿐이다.
    public float JudgeX => judgeX;
    public float PerfectRange => perfectRange;
    public float GoodRange => goodRange;

    // 판정 결과가 나올 때마다 한 번 발생한다.
    public event Action<JudgeResult> Judged;

    // 결과와 함께 판정이 난 부품의 위치를 알린다. 판정 글자 표시처럼 위치가 필요한 쪽이 쓴다.
    public event Action<JudgeResult, Vector3> JudgedAt;

    private void OnEnable()
    {
        workerInput.KeyPressed += OnKeyPressed;
    }

    private void OnDisable()
    {
        workerInput.KeyPressed -= OnKeyPressed;
    }

    private void Update()
    {
        if (!gameRoot.IsPlaying) return;

        // 판정 범위를 진행 방향으로 지나간 부품은 처리되지 않은 것이므로 놓침.
        // 뒤에서부터 돌아야 목록에서 지워도 순서가 꼬이지 않는다.
        for (int i = conveyor.Parts.Count - 1; i >= 0; i--)
        {
            Part part = conveyor.Parts[i];
            if (part.State != PartState.Waiting) continue; // 이미 처리된 부품은 다시 판정하지 않는다

            if (Progress(part) > goodRange)
            {
                // 놓친 부품은 사라지지 않고 어두워진 채 벨트를 타고 계속 간다.
                part.MarkMissed();
                Notify(JudgeResult.Missed, part.transform.position);
            }
        }
    }

    private void OnKeyPressed(PartType type)
    {
        Part target = FindTarget();

        // 범위 안에 부품이 없으면 헛손질이므로 벌점 없이 무시한다.
        if (target == null) return;

        float distance = Mathf.Abs(Progress(target));
        Vector3 position = target.transform.position;

        // 맞는 키가 아니면 실수. 부품은 튕겨 나가는 연출과 함께 목록에서 빠진다.
        if (target.Type != type)
        {
            conveyor.Eject(target);
            Notify(JudgeResult.Mistake, position);
            return;
        }

        // 맞는 키: 부품은 완료 상태가 되어 벨트를 타고 계속 간다.
        target.MarkDone();
        Notify(distance <= perfectRange ? JudgeResult.Perfect : JudgeResult.Good, position);
    }

    // Good 범위 안 부품 중 진행 방향으로 가장 앞선(먼저 들어온) 부품을 찾는다.
    private Part FindTarget()
    {
        Part best = null;
        float bestProgress = 0f;

        foreach (Part part in conveyor.Parts)
        {
            if (part.State != PartState.Waiting) continue; // 완료·놓침 부품은 판정 대상이 아니다
            float progress = Progress(part);
            if (Mathf.Abs(progress) > goodRange) continue;
            if (best == null || progress > bestProgress)
            {
                best = part;
                bestProgress = progress;
            }
        }

        return best;
    }

    // 진행 거리: 0이면 판정 위치 정중앙, 양수면 판정 위치를 지나간 것, 음수면 아직 오는 중.
    // 벨트 방향(Conveyor.Direction)을 곱해서, 어느 쪽으로 흘러가도 같은 코드로 판정한다.
    private float Progress(Part part)
    {
        return (part.transform.position.x - judgeX) * conveyor.Direction;
    }

    private void Notify(JudgeResult result, Vector3 position)
    {
        // [임시 확인용] 게이지·점수가 붙기 전까지 판정 결과를 Console로 확인한다.
        Debug.Log($"[Judge] {result}");
        Judged?.Invoke(result);
        JudgedAt?.Invoke(result, position);
    }
}
