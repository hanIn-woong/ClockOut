using UnityEngine;

// 노동자 종이인형 동작 (PRD 5.2). 머리·몸통·팔·다리를 따로 움직여서 대기·이동·작업·실수 경직을 보여 준다.
// Animator 대신 코드로 각도를 정한다: 동작이 몇 개 안 되고, 시간(0.12초, 0.3초)을 Worker와 같은 값으로 맞추기 쉽다.
// 게임 규칙은 건드리지 않고 Worker 상태와 입력을 읽기만 한다. 시간은 Time.deltaTime이라 일시정지에 멈춘다.
public class WorkerAnimator : MonoBehaviour
{
    [SerializeField] private Worker worker;
    [SerializeField] private WorkerInput input;
    [SerializeField] private InterruptionDirector director; // 묶임 동작을 이벤트 종류에 맞추기 위해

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
    [SerializeField] private float flailSwing = 55f;       // 파리에 묶였을 때 팔 휘젓는 폭 (도)
    [SerializeField] private float flailSpeed = 28f;       // 팔 휘젓는 빠르기
    [SerializeField] private float headShakeAngle = 28f;   // 해제 입력 한 번마다 고개를 흔드는 각도
    [SerializeField] private float headShakeDuration = 0.14f; // 고개 한 번 흔드는 시간 (초)
    [SerializeField] private float cringeSquash = 0.06f;   // 사장에게 묶였을 때 기본으로 웅크리는 정도 (세로 비율)
    [SerializeField] private float bowSquash = 0.16f;      // 해제 입력(Space) 한 번마다 꾸벅하며 눌리는 정도
    [SerializeField] private float bowDrop = 0.12f;        // 꾸벅할 때 아래로 내려가는 거리 (units)
    [SerializeField] private float bowDuration = 0.1f;     // 꾸벅 한 번 시간 (초)

    private float time;            // 대기 동작용 누적 시간
    private float moveTimer = 999f; // 이동 시작 후 지난 시간
    private float moveDirection;   // 이동 방향 -1(왼쪽) / +1(오른쪽)
    private float workTimer = 999f; // 마지막 작업 키 후 지난 시간
    private int workSide;          // 다음에 움직일 팔 (0 왼쪽, 1 오른쪽). 키를 누를 때마다 바뀐다.
    private int activeArm;         // 지금 움직이는 팔
    private float headShakeTimer = 999f; // 마지막 해제 입력 후 지난 시간
    private float headShakeSign = 1f;    // 고개 흔드는 방향 (입력마다 번갈아)
    private float bowTimer = 999f;       // 마지막 굽신 입력 후 지난 시간
    private Vector3 dollBaseScale;       // 인형 기본 크기 (Inspector에서 정한 값)

    private void Awake()
    {
        dollBaseScale = doll.localScale;
    }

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
        // 이 이벤트는 Worker가 위치를 바꾸기 전에 발생하므로, 지금 x와 목적지 x로 방향을 정한다.
        moveDirection = Mathf.Sign(worker.GetStandX(zoneIndex) - worker.transform.position.x);
        moveTimer = 0f;
    }

    // 해제 입력이 인정될 때마다 이벤트에 맞는 동작을 한 번 한다 (진행 0은 묶임이 막 시작된 알림이라 제외).
    // 파리(← → 번갈아): 고개 흔들기 / 사장 화면(Space 연타): 굽신
    private void OnReleaseProgress(int current, int needed)
    {
        if (current <= 0) return;

        if (director.Current != null && director.Current.Input == InterruptionData.ReleaseInput.MashSpace)
        {
            bowTimer = 0f;
        }
        else
        {
            headShakeSign = -headShakeSign;
            headShakeTimer = 0f;
        }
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
        headShakeTimer += dt;
        bowTimer += dt;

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

        // 파리에 묶임: 팔을 마구 휘젓고, 해제 입력마다 고개를 좌우로 흔든다. (사장 화면의 굽신은 37번)
        if (worker.State == Worker.WorkerState.Bound && director.Current != null
            && director.Current.Input == InterruptionData.ReleaseInput.AlternateArrows)
        {
            armL = -restArmAngle + Mathf.Sin(time * flailSpeed) * flailSwing;
            armR = restArmAngle + Mathf.Sin(time * flailSpeed * 0.9f + 1.3f) * flailSwing;
            lean = Mathf.Sin(time * flailSpeed * 0.5f) * 4f;

            float shakeProgress = headShakeTimer / headShakeDuration;
            if (shakeProgress < 1f) headTilt = headShakeSign * headShakeAngle * Mathf.Sin(shakeProgress * Mathf.PI);
        }

        // 사장 화면에 묶임: 몸을 웅크리고 손을 모으고, 해제 입력(Space)마다 꾸벅 눌린다.
        float squash = 1f;
        float drop = 0f;
        if (worker.State == Worker.WorkerState.Bound && director.Current != null
            && director.Current.Input == InterruptionData.ReleaseInput.MashSpace)
        {
            armL = 25f;
            armR = -25f;
            squash = 1f - cringeSquash;

            float bowProgress = bowTimer / bowDuration;
            if (bowProgress < 1f)
            {
                float wave = Mathf.Sin(bowProgress * Mathf.PI);
                squash -= bowSquash * wave;
                drop = bowDrop * wave;
            }
        }

        doll.localScale = new Vector3(dollBaseScale.x, dollBaseScale.y * squash, dollBaseScale.z);
        doll.localPosition = new Vector3(0f, bob - drop, 0f);
        doll.localRotation = Quaternion.Euler(0f, 0f, lean);
        head.localRotation = Quaternion.Euler(0f, 0f, headTilt);
        armLeft.localRotation = Quaternion.Euler(0f, 0f, armL);
        armRight.localRotation = Quaternion.Euler(0f, 0f, armR);
        legLeft.localRotation = Quaternion.Euler(0f, 0f, legL);
        legRight.localRotation = Quaternion.Euler(0f, 0f, legR);
    }
}
