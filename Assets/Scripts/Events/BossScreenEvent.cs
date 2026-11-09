using UnityEngine;

// 감시 화면 속 사장 이벤트 연출 (PRD 3.2): 예고 때 벽 화면이 켜지고, 묶임 동안 사장 얼굴이 호통치고,
// 해제되면 얼굴이 사라지며 화면이 꺼진다.
// 진행(묶임, 해제 입력 집계)은 InterruptionDirector가 맡고, 여기서는 화면과 얼굴의 움직임만 맡는다.
// 노동자가 굽신거리는 동작은 WorkerAnimator가 같은 이벤트를 보고 따로 처리한다.
public class BossScreenEvent : MonoBehaviour
{
    private enum ScreenState { Off, TurningOn, Idle, Shouting, TurningOff }

    [SerializeField] private InterruptionDirector director;
    [SerializeField] private InterruptionData bossData;   // 이 데이터의 이벤트일 때만 화면을 켠다

    [Header("화면 그림 (0 꺼진 화면 / 1 화난 얼굴 / 2 호통치는 얼굴)")]
    [SerializeField] private Transform screen;          // 화면 전체 (이 컴포넌트와 다른 오브젝트. 보일 때만 켠다)
    [SerializeField] private SpriteRenderer screenRenderer;
    [SerializeField] private Sprite[] frames;

    [Header("연출 (임시 값)")]
    [SerializeField] private float turnOnDuration = 0.35f;   // 켜지는 시간 (초). 예고(1초) 안에 끝난다
    [SerializeField] private float turnOffDuration = 0.25f;  // 꺼지는 시간 (초)
    [SerializeField] private float flickerInterval = 0.05f;  // 켜지고 꺼질 때 화면이 깜빡이는 간격 (초)
    [SerializeField] private float shoutSpeed = 8f;          // 입 여닫는 빠르기 (초당 횟수)
    [SerializeField] private float pulseDuration = 0.1f;     // 해제 입력마다 호통 그림을 보여 주는 시간 (초)

    private ScreenState state = ScreenState.Off;
    private float stateTimer;
    private float pulseTimer = 999f;
    private float time;

    private void Awake()
    {
        screen.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        director.WarningStarted += OnWarningStarted;
        director.BoundStarted += OnBoundStarted;
        director.ProgressChanged += OnProgress;
        director.Released += OnReleased;
    }

    private void OnDisable()
    {
        director.WarningStarted -= OnWarningStarted;
        director.BoundStarted -= OnBoundStarted;
        director.ProgressChanged -= OnProgress;
        director.Released -= OnReleased;
    }

    private void OnWarningStarted(InterruptionData data)
    {
        if (data != bossData) return;

        state = ScreenState.TurningOn;
        stateTimer = 0f;
        screenRenderer.sprite = frames[0];
        screenRenderer.enabled = false;
        screen.gameObject.SetActive(true);
    }

    private void OnBoundStarted(InterruptionData data)
    {
        if (data != bossData) return;

        // 예고보다 묶임이 먼저 시작되는 경우는 없지만, 켜지는 중이어도 바로 완전히 켜 둔다.
        screenRenderer.enabled = true;
        state = ScreenState.Shouting;
    }

    // 해제 입력이 인정될 때마다 호통 그림이 잠깐 보인다 (진행 0은 묶임이 막 시작된 알림이라 제외).
    private void OnProgress(int current, int needed)
    {
        if (state == ScreenState.Shouting && current > 0) pulseTimer = 0f;
    }

    private void OnReleased(InterruptionData data, bool byInput)
    {
        if (data != bossData) return;

        state = ScreenState.TurningOff;
        stateTimer = 0f;
        screenRenderer.sprite = frames[0];
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        pulseTimer += dt;

        switch (state)
        {
            case ScreenState.TurningOn:
                // 꺼진 화면이 깜빡이다 켜진다.
                stateTimer += dt;
                screenRenderer.enabled = Flicker();
                if (stateTimer >= turnOnDuration)
                {
                    state = ScreenState.Idle;
                    screenRenderer.enabled = true;
                }
                break;

            case ScreenState.Shouting:
                // 화난 얼굴과 호통 얼굴을 번갈아 보여 준다 (입 여닫기). 해제 입력 직후에는 호통 그림을 고정한다.
                bool shout = pulseTimer < pulseDuration || Mathf.Sin(time * shoutSpeed * Mathf.PI) > 0f;
                screenRenderer.sprite = frames[shout ? 2 : 1];
                break;

            case ScreenState.TurningOff:
                stateTimer += dt;
                screenRenderer.enabled = Flicker();
                if (stateTimer >= turnOffDuration)
                {
                    state = ScreenState.Off;
                    screen.gameObject.SetActive(false);
                }
                break;
        }
    }

    private bool Flicker()
    {
        return (int)(stateTimer / flickerInterval) % 2 == 0;
    }
}
