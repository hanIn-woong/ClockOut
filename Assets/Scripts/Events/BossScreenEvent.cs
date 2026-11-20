using UnityEngine;

// 감시 화면 속 사장 이벤트 연출 (PRD 3.2): 벽 화면은 근무 내내 꺼진 모니터로 걸려 있고,
// 예고 때 사장 얼굴이 나타나고, 묶임 동안 호통치고, 해제되면 얼굴이 사라진다.
// 화면 자체가 갑자기 생기지 않고 배경으로 계속 있어서, 사장만 나오고 들어가는 것으로 보인다.
// 진행(묶임, 해제 입력 집계)은 InterruptionDirector가 맡고, 여기서는 화면과 얼굴의 움직임만 맡는다.
// 노동자가 굽신거리는 동작은 WorkerAnimator가 같은 이벤트를 보고 따로 처리한다.
public class BossScreenEvent : MonoBehaviour
{
    private enum ScreenState { Off, TurningOn, Idle, Shouting }

    [SerializeField] private InterruptionDirector director;
    [SerializeField] private InterruptionData bossData;   // 이 데이터의 이벤트일 때만 화면을 켠다

    [Header("화면 그림 (0 꺼진 화면 / 1 화난 얼굴 / 2 호통치는 얼굴)")]
    [SerializeField] private Transform screen;          // 화면 전체 (이 컴포넌트와 다른 오브젝트. 항상 켜 둔다)
    [SerializeField] private SpriteRenderer screenRenderer;
    [SerializeField] private Sprite[] frames;

    [Header("연출 (임시 값)")]
    [SerializeField] private float appearDelay = 0.35f;      // 예고가 시작되고 사장 얼굴이 나타나기까지 (초). 예고(1초) 안에 끝난다
    [SerializeField] private float shoutSpeed = 8f;          // 입 여닫는 빠르기 (초당 횟수)
    [SerializeField] private float pulseDuration = 0.1f;     // 해제 입력마다 호통 그림을 보여 주는 시간 (초)

    private ScreenState state = ScreenState.Off;
    private float stateTimer;
    private float pulseTimer = 999f;
    private float time;

    // 화면은 항상 켜 두고 꺼진 모니터 그림을 보여 준다. 근무를 다시 시작할 때마다 처음 상태로 돌린다.
    private void ShowOffScreen()
    {
        state = ScreenState.Off;
        screenRenderer.sprite = frames[0];
        screenRenderer.enabled = true;
        screen.gameObject.SetActive(true);
    }

    private void Awake()
    {
        ShowOffScreen();
    }

    private void OnEnable()
    {
        ShowOffScreen(); // 이벤트 도중 근무가 끝났어도 얼굴이 남지 않게 한다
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

        // 꺼진 모니터 그대로 두었다가 appearDelay 뒤에 얼굴이 한 번에 나타난다 (Update).
        state = ScreenState.TurningOn;
        stateTimer = 0f;
    }

    private void OnBoundStarted(InterruptionData data)
    {
        if (data != bossData) return;

        // 예고보다 묶임이 먼저 시작되는 경우는 없지만, 얼굴이 나타나는 중이어도 바로 호통 단계로 간다.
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

        // 얼굴이 사라지고 꺼진 모니터로 돌아온다. 화면은 그대로 둔다.
        ShowOffScreen();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        pulseTimer += dt;

        switch (state)
        {
            case ScreenState.TurningOn:
                // 사장 얼굴이 단계 전환 없이 한 번에 나타난다 (깜빡임 없음).
                stateTimer += dt;
                if (stateTimer >= appearDelay)
                {
                    state = ScreenState.Idle;
                    screenRenderer.sprite = frames[1];
                }
                break;

            case ScreenState.Shouting:
                // 화난 얼굴과 호통 얼굴을 번갈아 보여 준다 (입 여닫기). 해제 입력 직후에는 호통 그림을 고정한다.
                bool shout = pulseTimer < pulseDuration || Mathf.Sin(time * shoutSpeed * Mathf.PI) > 0f;
                screenRenderer.sprite = frames[shout ? 2 : 1];
                break;
        }
    }
}
