using UnityEngine;

// 노동자 프레임 애니메이션 (PRD 5.2). 동작마다 그림 2장을 번갈아 보여 준다 (이동만 4장: 도약·상승·정점·착지).
// 도트 그림은 회전·크기 변경을 하지 않는다. 상태에 맞는 그림 한 장을 골라 SpriteRenderer에 넣기만 한다.
// 게임 규칙은 건드리지 않고 Worker 상태와 입력을 읽기만 한다. 시간은 Time.deltaTime이라 일시정지에 멈춘다.
public class WorkerAnimator : MonoBehaviour
{
    [SerializeField] private Worker worker;
    [SerializeField] private WorkerInput input;
    [SerializeField] private InterruptionDirector director; // 묶임 동작을 이벤트 종류에 맞추기 위해
    [SerializeField] private SpriteRenderer body;

    [Header("동작별 그림 (이동 4장, 나머지 2장)")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] moveFrames;    // 이동 시간(0.12초)을 장수만큼 나눠 차례로 한 번 보여 준다
    [SerializeField] private Sprite[] workFrames;    // 0 왼쪽 팔 / 1 오른쪽 팔
    [SerializeField] private Sprite[] mistakeFrames;
    [SerializeField] private Sprite[] flyFrames;     // 파리에 묶임
    [SerializeField] private Sprite[] bossFrames;    // 사장 화면에 묶임: 0 서 있음 / 1 꾸벅
    [SerializeField] private Sprite[] pryFrames;     // 부품 끼임 빼내기: 스패너를 지렛대처럼 거는 포즈 2장 (비어 있으면 작업 그림)

    [Header("시간 (초)")]
    [SerializeField] private float idleFrameTime = 0.5f;
    [SerializeField] private float workPoseTime = 0.12f;   // 작업 키 한 번에 작업 그림을 보여 주는 시간
    [SerializeField] private float staggerFrameTime = 0.07f;
    [SerializeField] private float flyFrameTime = 0.1f;
    [SerializeField] private float bowTime = 0.1f;
    [SerializeField] private float repairFrameTime = 0.15f; // 수리 중 양팔을 번갈아 보여 주는 간격

    private float time;
    private float moveTimer = 999f;
    private float workTimer = 999f;
    private int workSide;        // 다음에 쓸 팔. 키를 누를 때마다 바뀐다.
    private int activeSide;
    private float bowTimer = 999f;

    private void OnEnable()
    {
        worker.MoveStarted += OnMoveStarted;
        input.KeyPressed += OnKeyPressed;
        director.ProgressChanged += OnReleaseProgress;
    }

    private void OnDisable()
    {
        worker.MoveStarted -= OnMoveStarted;
        input.KeyPressed -= OnKeyPressed;
        director.ProgressChanged -= OnReleaseProgress;
    }

    private void OnMoveStarted(int zoneIndex)
    {
        moveTimer = 0f;
    }

    // 사장 화면(Space 연타)은 해제 입력마다 꾸벅한다. 진행 0은 묶임이 막 시작된 알림이라 제외.
    private void OnReleaseProgress(int current, int needed)
    {
        if (current <= 0) return;
        if (director.Current != null && director.Current.Input == InterruptionData.ReleaseInput.MashSpace) bowTimer = 0f;
    }

    private void OnKeyPressed(WorkKey key)
    {
        // 작업할 수 없는 상태(이동·경직)에서 누른 키는 판정에서도 무시되므로 동작도 보이지 않는다.
        if (!worker.CanWork) return;
        activeSide = workSide;
        workSide = 1 - workSide;
        workTimer = 0f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        moveTimer += dt;
        workTimer += dt;
        bowTimer += dt;

        body.sprite = Pick();
    }

    // 우선순위: 묶임 > 경직 > 이동 > 작업 > 대기
    private Sprite Pick()
    {
        if (worker.State == Worker.WorkerState.Bound && director.Current != null)
        {
            if (director.Current.Input == InterruptionData.ReleaseInput.MashSpace)
            {
                return Frame(bossFrames, bowTimer < bowTime ? 1 : 0);
            }
            return Frame(flyFrames, (int)(time / flyFrameTime));
        }

        if (worker.State == Worker.WorkerState.Staggered)
        {
            return Frame(mistakeFrames, (int)(time / staggerFrameTime));
        }

        // 끼인 부품을 빼내는 중에는 지렛대 포즈 2장을 번갈아 보여 준다 (그림이 없으면 작업 동작을 재사용).
        if (worker.State == Worker.WorkerState.Repairing)
        {
            Sprite[] frames = pryFrames != null && pryFrames.Length > 0 ? pryFrames : workFrames;
            return Frame(frames, (int)(time / repairFrameTime));
        }

        float moveProgress = moveTimer / worker.MoveDuration;
        // 이동 시간을 그림 장수로 똑같이 나눈다. Worker.moveSteps와 장수가 같으면 위치가 한 칸 옮겨질 때마다 그림도 바뀐다.
        if (moveProgress < 1f) return Frame(moveFrames, (int)(moveProgress * moveFrames.Length));

        if (workTimer < workPoseTime) return Frame(workFrames, activeSide);

        return Frame(idleFrames, (int)(time / idleFrameTime));
    }

    private static Sprite Frame(Sprite[] frames, int index)
    {
        if (frames == null || frames.Length == 0) return null;
        return frames[index % frames.Length];
    }
}
