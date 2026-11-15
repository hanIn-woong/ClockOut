using UnityEngine;

// 상황 전달 효과음 (docs/audio-plan.md 1장 B등급): 목숨 감소, 방해 이벤트(파리·사장 화면), 해제 연타, 출근·퇴근·라인 정지.
// 손맛 효과음(SfxPlayer)과 나눠 둔 이유: 이쪽은 게임 흐름 이벤트에 붙고, 파리 소리처럼 반복(loop)되는 소리가 있다.
// 게임 규칙은 건드리지 않고 이벤트를 받아서 소리만 낸다.
public class EventSfxPlayer : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private InterruptionDirector interruptions;
    [SerializeField] private MistakePenalty penalty;
    [SerializeField] private AudioSource source;     // 한 번 재생하는 소리
    [SerializeField] private AudioSource loopSource; // 파리 윙윙 (반복)

    [Header("소리")]
    [SerializeField] private AudioClip lifeLostClip;    // 실수 3번 누적으로 목숨 -1 (폐기 낙하와 다른 소리)
    [SerializeField] private AudioClip flyBuzzClip;     // 파리가 나타나서 풀릴 때까지 반복
    [SerializeField] private AudioClip flySwatClip;     // 파리를 입력으로 쫓아냄
    [SerializeField] private AudioClip bossScreenClip;  // 사장 화면이 켜짐 (예고)
    [SerializeField] private AudioClip bossShoutClip;   // 사장 호통 (묶임 시작, 목소리 대신 경적)
    [SerializeField] private AudioClip releaseTapClip;  // 해제 입력이 인정될 때마다
    [SerializeField] private AudioClip clockInClip;     // 근무 시작 (공장 휘슬)
    [SerializeField] private AudioClip clockOutClip;    // 퇴근 성공
    [SerializeField] private AudioClip lineStopClip;    // 라인 정지 (목숨 0)

    [Header("볼륨")]
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;     // B등급 (audio-plan 3장)
    [SerializeField, Range(0f, 1f)] private float loopVolume = 0.35f; // 파리 소리는 계속 나므로 조금 작게

    private bool wasPaused;

    private void Awake()
    {
        loopSource.loop = true;
        loopSource.playOnAwake = false;
        loopSource.volume = loopVolume;
    }

    private void OnEnable()
    {
        gameRoot.StateChanged += OnStateChanged;
        interruptions.WarningStarted += OnWarningStarted;
        interruptions.BoundStarted += OnBoundStarted;
        interruptions.ProgressChanged += OnProgress;
        interruptions.Released += OnReleased;
        penalty.LifeLost += OnLifeLost;
    }

    private void OnDisable()
    {
        gameRoot.StateChanged -= OnStateChanged;
        interruptions.WarningStarted -= OnWarningStarted;
        interruptions.BoundStarted -= OnBoundStarted;
        interruptions.ProgressChanged -= OnProgress;
        interruptions.Released -= OnReleased;
        penalty.LifeLost -= OnLifeLost;
    }

    // 파리 소리는 반복이라 일시정지 때 같이 멈춰야 한다. (한 번 재생하는 소리는 짧아서 그대로 둔다)
    private void Update()
    {
        if (gameRoot.IsPaused == wasPaused) return;
        wasPaused = gameRoot.IsPaused;

        if (wasPaused) loopSource.Pause();
        else loopSource.UnPause();
    }

    private void OnStateChanged(GameRoot.GameState state)
    {
        if (state == GameRoot.GameState.Playing)
        {
            Play(clockInClip);
        }
        else if (state == GameRoot.GameState.Result)
        {
            loopSource.Stop(); // 파리가 남아 있어도 결과 화면에서는 끈다
            Play(gameRoot.Reason == GameRoot.EndReason.LineStop ? lineStopClip : clockOutClip);
        }
    }

    // 이벤트 종류는 해제 입력 방식으로 구분한다: ←/→ 번갈아 = 파리, Space 연타 = 사장 화면 (WorkerAnimator와 같은 방법).
    private static bool IsFly(InterruptionData data) => data.Input == InterruptionData.ReleaseInput.AlternateArrows;

    // 예고: 파리는 날아오는 동안부터 윙윙, 사장은 화면이 켜지는 소리.
    private void OnWarningStarted(InterruptionData data)
    {
        if (IsFly(data))
        {
            loopSource.clip = flyBuzzClip;
            if (flyBuzzClip != null) loopSource.Play();
        }
        else
        {
            Play(bossScreenClip);
        }
    }

    private void OnBoundStarted(InterruptionData data)
    {
        if (!IsFly(data)) Play(bossShoutClip);
    }

    // 진행 0은 묶임이 막 시작된 알림이라 소리를 내지 않는다.
    private void OnProgress(int current, int needed)
    {
        if (current > 0) Play(releaseTapClip);
    }

    // 파리는 입력으로 쫓아냈을 때만 "찰싹". 시간이 다 돼서 풀리면 윙윙만 끊는다.
    private void OnReleased(InterruptionData data, bool byInput)
    {
        if (!IsFly(data)) return;
        loopSource.Stop();
        if (byInput) Play(flySwatClip);
    }

    private void OnLifeLost()
    {
        Play(lifeLostClip);
    }

    private void Play(AudioClip clip)
    {
        if (clip == null) return;
        source.PlayOneShot(clip, volume);
    }
}
