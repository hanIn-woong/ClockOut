using UnityEngine;

// 파리 이벤트 연출 (PRD 3.2): 예고 때 머리로 날아오고, 묶임 동안 얼굴 주위를 돌고, 해제되면 날아가 사라진다.
// 진행(묶임, 해제 입력 집계)은 InterruptionDirector가 맡고, 여기서는 파리 그림의 움직임만 맡는다.
// 노동자가 허우적대는 동작은 WorkerAnimator가 같은 이벤트를 보고 따로 처리한다.
public class FlyEvent : MonoBehaviour
{
    private enum FlyState { Hidden, Approach, Orbit, Leave }

    [SerializeField] private InterruptionDirector director;
    [SerializeField] private InterruptionData flyData;   // 이 데이터의 이벤트일 때만 파리를 보여 준다
    [SerializeField] private Transform head;             // 노동자 머리 (파리가 따라다니는 기준)
    [SerializeField] private Transform fly;              // 파리 그림 전체 (이 컴포넌트와 다른 오브젝트. 보일 때만 켠다)

    [Header("파리 그림 (날개 위/아래 2프레임)")]
    [SerializeField] private SpriteRenderer flySprite;
    [SerializeField] private Sprite[] flapFrames;

    [Header("움직임 (임시 값)")]
    [SerializeField] private Vector2 startOffset = new Vector2(6f, 3f);  // 예고 때 머리 기준으로 처음 나타나는 위치
    [SerializeField] private float orbitRadius = 1.2f;     // 얼굴 주위를 도는 반지름 (units, 모자 바깥으로 돌게 넉넉히)
    [SerializeField] private float orbitSpeed = 9f;        // 도는 속도 (라디안/초)
    [SerializeField] private float orbitSquash = 0.8f;     // 세로를 찌그러뜨려 타원으로 돌게 함
    [SerializeField] private float leaveSpeed = 9f;        // 해제된 뒤 날아가는 속도 (units/초)
    [SerializeField] private float leaveDuration = 0.5f;   // 날아가서 사라지는 시간 (초)
    [SerializeField] private float flapInterval = 0.06f;   // 날개 2프레임이 바뀌는 간격 (초)
    [SerializeField] private float stepSeconds = 0.1f;     // 위치를 이 간격마다 한 번씩만 옮긴다 (계단식, 0이면 부드럽게). 위치는 1픽셀 격자에 맞춘다

    private FlyState state = FlyState.Hidden;
    private float stateTimer;
    private float angle;
    private float flapTimer;
    private int flapIndex;
    private Vector3 leaveDirection;
    private Vector3 pos;        // 계산상 파리 위치 (화면에는 간격마다 격자에 맞춰 옮긴다)
    private float stepTimer;

    private void Awake()
    {
        fly.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        director.WarningStarted += OnWarningStarted;
        director.BoundStarted += OnBoundStarted;
        director.Released += OnReleased;
    }

    private void OnDisable()
    {
        director.WarningStarted -= OnWarningStarted;
        director.BoundStarted -= OnBoundStarted;
        director.Released -= OnReleased;
    }

    private void OnWarningStarted(InterruptionData data)
    {
        if (data != flyData) return;

        state = FlyState.Approach;
        stateTimer = 0f;
        pos = head.position + (Vector3)startOffset;
        fly.position = Snapped(pos);
        stepTimer = 0f;
        fly.gameObject.SetActive(true);
    }

    private void OnBoundStarted(InterruptionData data)
    {
        if (data != flyData) return;
        state = FlyState.Orbit;
        stateTimer = 0f;
    }

    private void OnReleased(InterruptionData data, bool byInput)
    {
        if (data != flyData) return;

        state = FlyState.Leave;
        stateTimer = 0f;
        // 지금 위치에서 머리 바깥쪽 위로 날아간다.
        Vector3 away = pos - head.position;
        leaveDirection = (away.sqrMagnitude < 0.01f ? Vector3.right : away.normalized) + Vector3.up;
        leaveDirection.Normalize();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        Flap(dt);

        switch (state)
        {
            case FlyState.Approach:
                // 예고 시간 동안 시작 위치에서 얼굴 주위(돌기 시작 지점)로 다가간다. 노동자가 움직여도 머리를 따라간다.
                stateTimer += dt;
                float duration = Mathf.Max(0.1f, director.Current != null ? director.Current.WarningSeconds : 1f);
                float t = Mathf.Clamp01(stateTimer / duration);
                Vector3 start = head.position + (Vector3)startOffset;
                pos = Vector3.Lerp(start, OrbitPosition(), t * t * (3f - 2f * t));
                angle += orbitSpeed * 0.5f * dt;
                break;

            case FlyState.Orbit:
                angle += orbitSpeed * dt;
                pos = OrbitPosition();
                break;

            case FlyState.Leave:
                stateTimer += dt;
                pos += leaveDirection * (leaveSpeed * dt);
                if (stateTimer >= leaveDuration)
                {
                    state = FlyState.Hidden;
                    fly.gameObject.SetActive(false);
                }
                break;
        }

        ShowStepped(dt);
    }

    // 계산한 위치를 화면에 옮긴다. 계단식이면 간격마다 한 번만, 1픽셀 격자에 맞춰서 옮긴다 (그 사이에는 멈춰 있다).
    private void ShowStepped(float dt)
    {
        if (state == FlyState.Hidden) return;

        stepTimer += dt;
        if (stepSeconds > 0f && stepTimer < stepSeconds) return;

        stepTimer = 0f;
        fly.position = Snapped(pos);
    }

    // 계단식이면 1픽셀(1/30 unit) 격자에 맞춘 위치, 아니면 그대로.
    private Vector3 Snapped(Vector3 p)
    {
        if (stepSeconds <= 0f) return p;
        return new Vector3(Mathf.Round(p.x * 30f) / 30f, Mathf.Round(p.y * 30f) / 30f, p.z);
    }

    // 얼굴 주위 타원 위의 한 점. 머리가 움직이면 같이 움직인다.
    private Vector3 OrbitPosition()
    {
        Vector3 offset = new Vector3(Mathf.Cos(angle) * orbitRadius, Mathf.Sin(angle) * orbitRadius * orbitSquash, 0f);
        return head.position + offset;
    }

    // 날개 2프레임: 위/아래 그림을 짧은 간격으로 번갈아 보여 준다 (회전하지 않는다).
    private void Flap(float dt)
    {
        flapTimer += dt;
        if (flapTimer < flapInterval) return;

        flapTimer = 0f;
        flapIndex = (flapIndex + 1) % flapFrames.Length;
        flySprite.sprite = flapFrames[flapIndex];
    }
}
