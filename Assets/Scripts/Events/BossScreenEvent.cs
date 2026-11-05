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

    [Header("화면 그림 (임시 도형, 그림을 바꿀 때는 SpriteRenderer만 바꾼다)")]
    [SerializeField] private Transform screen;          // 화면 전체 (이 컴포넌트와 다른 오브젝트. 보일 때만 켠다)
    [SerializeField] private Transform panel;           // 어두운 화면 면 (켜지고 꺼질 때 위아래로 펼쳐지고 접힌다)
    [SerializeField] private SpriteRenderer panelRenderer;
    [SerializeField] private Transform face;            // 사장 얼굴 전체 (호통칠 때만 보인다)
    [SerializeField] private Transform mouth;           // 입 (벌렸다 닫았다)

    [Header("연출 (임시 값)")]
    [SerializeField] private float turnOnDuration = 0.35f;   // 켜지는 시간 (초). 예고(1초) 안에 끝난다
    [SerializeField] private float turnOffDuration = 0.25f;  // 꺼지는 시간 (초)
    [SerializeField] private float lineHeight = 0.03f;       // 켜지기 직전·꺼지는 끝의 가는 선 높이 (panel 세로 비율)
    [SerializeField] private Color panelColor = new Color(0.06f, 0.06f, 0.06f, 1f);
    [SerializeField] private Color lineColor = new Color(0.95f, 0.95f, 0.95f, 1f);
    [SerializeField] private float shoutSpeed = 8f;          // 입 여닫는 빠르기 (초당 횟수)
    [SerializeField] private float mouthOpen = 0.34f;        // 입이 벌어졌을 때 높이
    [SerializeField] private float mouthClosed = 0.07f;      // 입이 닫혔을 때 높이
    [SerializeField] private float pulseScale = 0.14f;       // 해제 입력마다 얼굴이 움찔하는 크기
    [SerializeField] private float pulseDuration = 0.1f;     // 움찔하는 시간 (초)

    private ScreenState state = ScreenState.Off;
    private float stateTimer;
    private float pulseTimer = 999f;
    private float time;
    private Vector3 panelBaseScale;
    private Vector3 faceBaseScale;
    private Vector3 mouthBaseScale;

    private void Awake()
    {
        panelBaseScale = panel.localScale;
        faceBaseScale = face.localScale;
        mouthBaseScale = mouth.localScale;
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
        face.gameObject.SetActive(false);
        ApplyPanel(0f);
        screen.gameObject.SetActive(true);
    }

    private void OnBoundStarted(InterruptionData data)
    {
        if (data != bossData) return;

        // 예고보다 묶임이 먼저 시작되는 경우는 없지만, 켜지는 중이어도 바로 완전히 켜 둔다.
        ApplyPanel(1f);
        state = ScreenState.Shouting;
        face.gameObject.SetActive(true);
    }

    // 해제 입력이 인정될 때마다 얼굴이 움찔한다 (진행 0은 묶임이 막 시작된 알림이라 제외).
    private void OnProgress(int current, int needed)
    {
        if (state == ScreenState.Shouting && current > 0) pulseTimer = 0f;
    }

    private void OnReleased(InterruptionData data, bool byInput)
    {
        if (data != bossData) return;

        state = ScreenState.TurningOff;
        stateTimer = 0f;
        face.gameObject.SetActive(false);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        pulseTimer += dt;

        switch (state)
        {
            case ScreenState.TurningOn:
                stateTimer += dt;
                ApplyPanel(Mathf.Clamp01(stateTimer / turnOnDuration));
                if (stateTimer >= turnOnDuration) state = ScreenState.Idle;
                break;

            case ScreenState.Shouting:
                AnimateFace();
                break;

            case ScreenState.TurningOff:
                stateTimer += dt;
                float t = Mathf.Clamp01(stateTimer / turnOffDuration);
                ApplyPanel(1f - t);
                if (t >= 1f)
                {
                    state = ScreenState.Off;
                    screen.gameObject.SetActive(false);
                }
                break;
        }
    }

    // open 0 = 가는 선, 1 = 화면 가득. 옛날 TV처럼 선이 위아래로 펼쳐지고 접힌다.
    private void ApplyPanel(float open)
    {
        float eased = open * open * (3f - 2f * open);
        // 기본 크기(panelBaseScale)의 세로만 비율로 줄여서 선처럼 만든다.
        Vector3 scale = panelBaseScale;
        scale.y = panelBaseScale.y * Mathf.Lerp(lineHeight, 1f, eased);
        panel.localScale = scale;

        // 선일 때는 밝고, 펼쳐지면 어두운 화면 색이 된다. 켜지는 동안은 살짝 깜빡인다.
        Color c = Color.Lerp(lineColor, panelColor, eased);
        if (state == ScreenState.TurningOn && open < 1f && Random.value < 0.3f) c = Color.Lerp(c, lineColor, 0.4f);
        panelRenderer.color = c;
    }

    // 입을 벌렸다 닫으며 호통치고, 해제 입력마다 얼굴이 순간 커졌다 돌아온다.
    private void AnimateFace()
    {
        float open = Mathf.Abs(Mathf.Sin(time * shoutSpeed * Mathf.PI));
        Vector3 m = mouthBaseScale;
        m.y = Mathf.Lerp(mouthClosed, mouthOpen, open);
        mouth.localScale = m;

        float pulse = 0f;
        float p = pulseTimer / pulseDuration;
        if (p < 1f) pulse = Mathf.Sin(p * Mathf.PI) * pulseScale;
        face.localScale = faceBaseScale * (1f + pulse);
    }
}
