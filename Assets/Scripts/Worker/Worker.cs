using System;
using UnityEngine;

// 노동자의 위치와 상태를 관리한다. 벨트 앞 5곳(구역1~4, 더미)을 ←/→로 한 칸씩 오간다.
// 시간은 Time.deltaTime으로 센다. 일시정지가 timeScale = 0이라 이동도 함께 멈춘다.
public class Worker : MonoBehaviour
{
    public enum WorkerState { Idle, Moving }

    [SerializeField] private WorkerInput input;

    [Header("서는 곳의 x (PRD 2.1). 0~3 = 구역1~4, 4 = 더미")]
    [SerializeField] private float[] standX = { 3.7f, 1.1f, -1.5f, -4.1f, -6.7f };

    [SerializeField] private float zoneWidth = 2.6f; // 구역 폭 (PRD 2.1). 더미 위치도 같은 폭으로 본다

    [Header("이동")]
    [SerializeField] private float moveDuration = 0.12f; // PRD 2.2
    [SerializeField] private int startIndex = 1;         // 시작은 구역2

    public const int PileIndex = 4;

    public WorkerState State { get; private set; }
    public bool IsMoving => State == WorkerState.Moving;

    // 지금 서 있는(이동 중이면 목적지) 곳의 번호.
    public int ZoneIndex { get; private set; }
    public bool AtPile => ZoneIndex == PileIndex;

    // 이동을 시작할 때 한 번 발생한다. 인자는 목적지 번호.
    public event Action<int> MoveStarted;

    private float fromX;
    private float toX;
    private float moveTimer;

    private void Awake()
    {
        ZoneIndex = startIndex;
        SetX(standX[ZoneIndex]);
    }

    private void OnEnable()
    {
        input.MoveRequested += OnMoveRequested;
    }

    private void OnDisable()
    {
        input.MoveRequested -= OnMoveRequested;
    }

    private void Update()
    {
        if (State != WorkerState.Moving) return;

        moveTimer += Time.deltaTime;
        float t = Mathf.Clamp01(moveTimer / moveDuration);
        // 휙 미끄러지는 느낌: 처음에 빠르고 끝에서 느려지는 곡선.
        float eased = 1f - (1f - t) * (1f - t);
        SetX(Mathf.Lerp(fromX, toX, eased));

        if (t >= 1f) State = WorkerState.Idle;
    }

    // 구역 중심 x. 구역 표시와 작업 대상 계산(28번)이 같은 값을 쓰도록 공개한다.
    public float GetStandX(int index) => standX[index];
    public int PlaceCount => standX.Length;
    public float ZoneWidth => zoneWidth;

    // x가 노동자가 서 있는(이동 중이면 목적지) 구역 안인지. 작업 대상 계산(28번)과 키 순서 표시가 쓴다.
    public bool IsInZone(float x)
    {
        return Mathf.Abs(x - standX[ZoneIndex]) <= zoneWidth * 0.5f;
    }

    private void OnMoveRequested(int direction)
    {
        if (IsMoving) return; // 이동 중에는 새 이동 입력을 무시한다

        // direction은 화면 방향(-1 왼쪽, +1 오른쪽). 번호는 오른쪽(구역1)이 0이고 왼쪽으로 갈수록 커지므로 부호를 뒤집는다.
        int next = ZoneIndex - direction;
        if (next < 0 || next >= standX.Length) return; // 양 끝에서 바깥쪽 입력은 무시

        ZoneIndex = next;
        fromX = transform.position.x;
        toX = standX[next];
        moveTimer = 0f;
        State = WorkerState.Moving;
        MoveStarted?.Invoke(next);
    }

    private void SetX(float x)
    {
        Vector3 p = transform.position;
        p.x = x;
        transform.position = p;
    }
}
