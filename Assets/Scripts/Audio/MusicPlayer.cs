using UnityEngine;

// 배경 음악 (docs/audio-plan.md 2장). 게임 상태에 맞는 곡을 반복 재생한다.
// 시작·출근 화면 = 타이틀 곡, 근무 중 = 근무 곡, 결과 화면 = 결과 곡.
// 게임 규칙은 건드리지 않고 GameRoot·Difficulty의 이벤트를 받아서 곡만 바꾼다.
// AudioSource는 timeScale과 무관하게 재생되므로 일시정지는 직접 Pause/UnPause한다.
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Difficulty difficulty;
    [SerializeField] private AudioSource source;

    [Header("곡 (크레딧은 docs/AssetCredits.md 6장)")]
    [SerializeField] private AudioClip titleClip;  // 시작·출근 화면: Hyperfun
    [SerializeField] private AudioClip workClip;   // 근무 중: Silent Movie 60 (1:14라 반복)
    [SerializeField] private AudioClip resultClip; // 결과 화면: Gold Rush

    [Header("볼륨·피치")]
    [SerializeField, Range(0f, 1f)] private float volume = 0.35f; // 효과음(0.6)보다 작게: 판단 피드백이 먼저 (audio-plan 3장)
    [SerializeField] private float pitchPerStep = 0.016f;          // 단계마다 근무 곡을 조금씩 빠르게 (5단계에서 1.08배)
    [SerializeField] private float resultDelay = 3f;               // 퇴근·라인 정지 효과음(약 3초)이 먼저 들리도록 결과 곡을 늦게 튼다

    private bool wasPaused;

    private void OnEnable()
    {
        gameRoot.StateChanged += OnStateChanged;
        difficulty.StepChanged += OnStepChanged;
    }

    private void OnDisable()
    {
        gameRoot.StateChanged -= OnStateChanged;
        difficulty.StepChanged -= OnStepChanged;
    }

    private void Awake()
    {
        source.loop = true;
        source.playOnAwake = false;
        source.volume = volume;
    }

    // 일시정지는 이벤트가 없어서 매 프레임 값이 바뀌었는지만 본다.
    private void Update()
    {
        if (gameRoot.IsPaused == wasPaused) return;
        wasPaused = gameRoot.IsPaused;

        if (wasPaused) source.Pause();
        else source.UnPause();
    }

    private void OnStateChanged(GameRoot.GameState state)
    {
        switch (state)
        {
            case GameRoot.GameState.Ready:
            case GameRoot.GameState.ClockIn:
                Play(titleClip, 1f, 0f);
                break;
            case GameRoot.GameState.Playing:
                Play(workClip, PitchOf(difficulty.Step), 0f);
                break;
            case GameRoot.GameState.Result:
                Play(resultClip, 1f, resultDelay);
                break;
        }
    }

    // 근무 중에 단계가 오르면 곡이 조금씩 빨라진다 (래그타임은 약간 빨라져도 어색하지 않다).
    private void OnStepChanged(int step)
    {
        if (gameRoot.State != GameRoot.GameState.Playing) return;
        source.pitch = PitchOf(step);
    }

    private float PitchOf(int step) => 1f + step * pitchPerStep;

    // 이미 같은 곡이 나오고 있으면 처음부터 다시 틀지 않는다 (시작 화면 → 출근 화면이 끊기지 않게).
    // delay초 뒤에 시작한다 (0이면 바로).
    private void Play(AudioClip clip, float pitch, float delay)
    {
        source.pitch = pitch;
        if (source.clip == clip && source.isPlaying) return;

        source.clip = clip;
        if (clip != null) source.PlayDelayed(delay);
        else source.Stop();
    }
}
