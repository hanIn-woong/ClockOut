using UnityEngine;

// 노동자 종이인형 동작 (PRD 5.2). 머리·몸통·팔·다리를 따로 움직여서 대기·이동·작업·실수 경직을 보여 준다.
// Animator 대신 코드로 각도를 정한다: 동작이 몇 개 안 되고, 시간(0.12초, 0.3초)을 Worker와 같은 값으로 맞추기 쉽다.
// 게임 규칙은 건드리지 않고 Worker 상태와 입력을 읽기만 한다. 시간은 Time.deltaTime이라 일시정지에 멈춘다.
public class WorkerAnimator : MonoBehaviour
{
    [SerializeField] private Worker worker;
    [SerializeField] private WorkerInput input;

    [Header("인형 부위 (그림을 바꿀 때는 각 부위의 SpriteRenderer만 바꾼다)")]
    [SerializeField] private Transform doll;     // 인형 전체 (기울기·위아래 움직임)
    [SerializeField] private Transform head;
    [SerializeField] private Transform armLeft;  // 팔은 어깨, 다리는 엉덩이가 회전 중심(피벗)
    [SerializeField] private Transform armRight;
    [SerializeField] private Transform legLeft;
    [SerializeField] private Transform legRight;

    [Header("동작 크기 (임시 값)")]
    [SerializeField] private float idleBob = 0.02f;        // 대기 때 위아래 움직임 (units)
    [SerializeField] private float idleArmSway = 4f;       // 대기 때 팔 흔들림 (도)
    [SerializeField] private float restArmAngle = 8f;      // 팔이 몸 바깥으로 벌어진 기본 각도
    [SerializeField] private float moveLean = 10f;         // 이동 때 기우는 각도
    [SerializeField] private float moveLegSwing = 25f;     // 이동 때 다리 각도
    [SerializeField] private float workSwingDuration = 0.12f; // 작업 키 한 번의 팔 왕복 시간 (초)
    [SerializeField] private float workArmSwing = 60f;     // 작업 때 팔이 안쪽으로 접히는 각도
    [SerializeField] private float staggerArmCross = 50f;  // 경직 때 팔이 꼬이는 각도
    [SerializeField] private float staggerShake = 10f;     // 경직 때 떨림 (도)

    private float time;            // 대기 동작용 누적 시간
    private float moveTimer = 999f; // 이동 시작 후 지난 시간
    private float moveDirection;   // 이동 방향 -1(왼쪽) / +1(오른쪽)
    private float workTimer = 999f; // 마지막 작업 키 후 지난 시간
    private int workSide;          // 다음에 움직일 팔 (0 왼쪽, 1 오른쪽). 키를 누를 때마다 바뀐다.
    private int activeArm;         // 지금 움직이는 팔

    private void OnEnable()
    {
        worker.MoveStarted += OnMoveStarted;
        input.KeyPressed += OnKeyPressed;
    }

    private void OnDisable()
    {
        worker.MoveStarted -= OnMoveStarted;
        input.KeyPressed -= OnKeyPressed;
    }

    private void OnMoveStarted(int zoneIndex)
    {
        // 이 이벤트는 Worker가 위치를 바꾸기 전에 발생하므로, 지금 x와 목적지 x로 방향을 정한다.
        moveDirection = Mathf.Sign(worker.GetStandX(zoneIndex) - worker.transform.position.x);
        moveTimer = 0f;
    }

    private void OnKeyPressed(WorkKey key)
    {
        // 작업할 수 없는 상태(이동·경직)에서 누른 키는 판정에서도 무시되므로 동작도 보이지 않는다.
        if (!worker.CanWork) return;

        activeArm = workSide;
        workSide = 1 - workSide;
        workTimer = 0f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        moveTimer += dt;
        workTimer += dt;

        // 기본 자세(대기): 몸이 살짝 위아래로, 팔은 조금 벌어진 채 흔들린다.
        float sway = Mathf.Sin(time * 2.5f) * idleArmSway;
        float bob = Mathf.Sin(time * 3f) * idleBob;
        float armL = -restArmAngle - sway;   // 왼쪽 팔: 음수가 바깥쪽
        float armR = restArmAngle + sway;    // 오른쪽 팔: 양수가 바깥쪽
        float legL = 0f;
        float legR = 0f;
        float lean = 0f;
        float headTilt = 0f;

        // 이동: 방향으로 기울고 다리를 번갈아 움직인다.
        float moveProgress = moveTimer / worker.MoveDuration;
        if (moveProgress < 1f)
        {
            float wave = Mathf.Sin(moveProgress * Mathf.PI);
            lean = -moveDirection * moveLean * wave;
            legL = moveLegSwing * wave;
            legR = -moveLegSwing * wave;
        }

        // 작업: 키를 누를 때마다 한쪽 팔이 안쪽으로 접혔다 돌아온다.
        float workProgress = workTimer / workSwingDuration;
        if (workProgress < 1f)
        {
            float wave = Mathf.Sin(workProgress * Mathf.PI) * workArmSwing;
            if (activeArm == 0) armL += wave;  // 왼쪽 팔은 양수가 안쪽
            else armR -= wave;                 // 오른쪽 팔은 음수가 안쪽
        }

        // 실수 경직: 양팔이 안쪽으로 꼬이고 떨며, 머리가 흔들린다.
        if (worker.State == Worker.WorkerState.Staggered)
        {
            float shake = Mathf.Sin(time * 70f) * staggerShake;
            armL = staggerArmCross + shake;
            armR = -staggerArmCross - shake;
            headTilt = Mathf.Sin(time * 45f) * staggerShake;
            lean = Mathf.Sin(time * 35f) * 3f;
        }

        doll.localPosition = new Vector3(0f, bob, 0f);
        doll.localRotation = Quaternion.Euler(0f, 0f, lean);
        head.localRotation = Quaternion.Euler(0f, 0f, headTilt);
        armLeft.localRotation = Quaternion.Euler(0f, 0f, armL);
        armRight.localRotation = Quaternion.Euler(0f, 0f, armR);
        legLeft.localRotation = Quaternion.Euler(0f, 0f, legL);
        legRight.localRotation = Quaternion.Euler(0f, 0f, legR);
    }
}
