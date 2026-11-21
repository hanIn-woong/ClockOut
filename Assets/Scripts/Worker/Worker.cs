using System;
using UnityEngine;

// 노동자의 위치와 상태를 관리한다. 벨트 앞 5곳(구역1~4, 더미)을 ←/→로 한 칸씩 오간다.
// 시간은 Time.deltaTime으로 센다. 일시정지가 timeScale = 0이라 이동도 함께 멈춘다.
public class Worker : MonoBehaviour
{
    // Idle 대기 / Moving 이동 중 / Staggered 실수로 손이 꼬여 경직 / Bound 방해 이벤트로 묶임 / Repairing 벨트 수리 중(꾹 누르는 동안)
    public enum WorkerState { Idle, Moving, Staggered, Bound, Repairing }

    [SerializeField] private WorkerInput input;

    [Header("서는 곳의 x (PRD 2.1). 0~3 = 구역1~4, 4 = 더미")]
    [SerializeField] private float[] standX = { 3.7f, 1.1f, -1.5f, -4.1f, -6.7f };

    [SerializeField] private float zoneWidth = 2.6f; // 구역 폭 (PRD 2.1). 더미 위치도 같은 폭으로 본다

    [Header("이동")]
    [SerializeField] private float moveDuration = 0.12f; // PRD 2.2
    [SerializeField, Min(1)] private int moveSteps = 3;  // 이동을 몇 칸으로 끊어서 보여 줄지 (도트 느낌: 매 프레임 보간하지 않는다)
    [SerializeField] private float pixelsPerUnit = 30f;  // 칸 위치를 픽셀 격자에 맞추기 위한 값 (PPU 30)
    [SerializeField] private int startIndex = 1;         // 시작은 구역2
    [SerializeField] private float staggerDuration = 0.3f; // 실수 경직 시간 (PRD 2.4)

    public const int PileIndex = 4;

    // 동작 연출(WorkerAnimator)이 같은 시간을 쓰도록 공개한다. 값의 원본은 위 필드 하나뿐이다.
    public float MoveDuration => moveDuration;
    public float StaggerDuration => staggerDuration;

    public WorkerState State { get; private set; }
    public bool IsMoving => State == WorkerState.Moving;

    // 작업 키를 받을 수 있는 상태. 이동 중과 경직 중에는 작업하지 못한다 (PRD 2.2, 2.4).
    public bool CanWork => State == WorkerState.Idle;

    // 지금 서 있는(이동 중이면 목적지) 곳의 번호.
    public int ZoneIndex { get; private set; }
    public bool AtPile => ZoneIndex == PileIndex;

    // 이동을 시작할 때 한 번 발생한다. 인자는 목적지 번호.
    public event Action<int> MoveStarted;

    private float fromX;
    private float toX;
    private float moveTimer;
    private float staggerTimer;
    private bool bindAfterMove;
    private int lastReleaseFrame = -1;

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

    // 실수했을 때 Judge가 호출한다. 이동·작업 입력을 잠깐 막는다.
    public void Stagger()
    {
        if (State == WorkerState.Bound) return; // 묶여 있으면 이미 모든 입력이 막혀 있다
        State = WorkerState.Staggered;
        staggerTimer = staggerDuration;
    }

    // 벨트 수리 중으로 바꾸거나 되돌린다. 수리 중에는 작업 키를 받지 않고(CanWork는 Idle일 때만), 이동하면 끊긴다.
    public void SetRepairing(bool repairing)
    {
        if (repairing && State == WorkerState.Idle) State = WorkerState.Repairing;
        else if (!repairing && State == WorkerState.Repairing) State = WorkerState.Idle;
    }

    // 방해 이벤트가 노동자를 묶는다. 이동 중이면 이동이 끝난 뒤에 묶여서, 중간 위치에 멈추지 않게 한다.
    public void Bind()
    {
        if (State == WorkerState.Moving)
        {
            bindAfterMove = true;
            return;
        }
        State = WorkerState.Bound;
    }

    // 묶임을 푼다. 해제 입력이 같은 프레임에 이동으로 이어지지 않도록 이 프레임의 이동 입력은 무시한다.
    public void Release()
    {
        bindAfterMove = false;
        if (State == WorkerState.Bound) State = WorkerState.Idle;
        lastReleaseFrame = Time.frameCount;
    }

    private void Update()
    {
        if (State == WorkerState.Staggered)
        {
            staggerTimer -= Time.deltaTime;
            if (staggerTimer <= 0f) State = WorkerState.Idle;
            return;
        }

        if (State != WorkerState.Moving) return;

        moveTimer += Time.deltaTime;
        SetX(SteppedX(moveTimer));

        if (moveTimer >= moveDuration)
        {
            State = bindAfterMove ? WorkerState.Bound : WorkerState.Idle;
            bindAfterMove = false;
        }
    }

    // 구역 중심 x. 구역 표시와 작업 대상 계산(28번)이 같은 값을 쓰도록 공개한다.
    public float GetStandX(int index) => standX[index];
    public int PlaceCount => standX.Length;
    public float ZoneWidth => zoneWidth;

    // 구역4의 왼쪽 끝 x(= 벨트 끝). 처리되지 않은 부품이 여기에 닿으면 밀림이다 (PRD 2.4).
    public float BeltEndX => standX[PileIndex - 1] - zoneWidth * 0.5f;

    // x가 노동자가 서 있는(이동 중이면 목적지) 구역 안인지. 작업 대상 계산(28번)과 키 순서 표시가 쓴다.
    public bool IsInZone(float x)
    {
        return Mathf.Abs(x - standX[ZoneIndex]) <= zoneWidth * 0.5f;
    }

    private void OnMoveRequested(int direction)
    {
        if (State != WorkerState.Idle && State != WorkerState.Repairing) return; // 이동 중·경직 중·묶임 중에는 이동 입력을 무시한다 (수리 중에는 이동해서 끊을 수 있다)
        if (Time.frameCount == lastReleaseFrame) return; // 방금 묶임을 푼 해제 입력은 이동으로 쓰지 않는다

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

    // 이동 중 위치를 계단식으로 정한다. 0.12초 3칸이면 0초·0.04초·0.08초에 한 칸씩 뚝뚝 옮긴다.
    // 첫 칸은 누르자마자 움직여서 반응이 늦어 보이지 않게 하고, 마지막 칸은 정확히 목적지다.
    // 도트 게임은 위치와 그림이 같은 박자로 끊겨 움직이므로, 매 프레임 부드럽게 보간하면 미끄러져 보인다.
    private float SteppedX(float timer)
    {
        int step = Mathf.Min(Mathf.FloorToInt(timer / moveDuration * moveSteps) + 1, moveSteps);
        if (step >= moveSteps) return toX;

        float x = Mathf.Lerp(fromX, toX, (float)step / moveSteps);
        return Mathf.Round(x * pixelsPerUnit) / pixelsPerUnit; // 중간 칸은 픽셀 격자에 맞춘다
    }

    private void SetX(float x)
    {
        Vector3 p = transform.position;
        p.x = x;
        transform.position = p;
    }
}
