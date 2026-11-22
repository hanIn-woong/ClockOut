using UnityEngine;
using UnityEngine.Serialization;

// 핵심 효과음 (PRD 5.3, docs/audio-plan.md 1장 A등급): 키 입력, 실수, 이동, 완료, 게이트가 선반으로 올림, 방해 이벤트 예고,
// 선반에서 폐기 호퍼로 떨어짐, 덮개 타이머 마지막 구간 째깍.
// 게임 규칙은 건드리지 않고, Judge와 Worker의 이벤트를 받아서 소리만 낸다.
// 소리 파일은 인스펙터에서 바꿔 끼우면 된다 (지금은 직접 합성한 임시 소리).
public class SfxPlayer : MonoBehaviour
{
    [SerializeField] private Judge judge;
    [SerializeField] private Worker worker;
    [SerializeField] private InterruptionDirector interruptions;
    [SerializeField] private BeltBreak beltBreak; // 부품 끼임: 예고·끼임·빼냄 소리 (새 소리 파일이 생기기 전까지 기존 소리를 쓴다)
    [SerializeField] private ScoreExtend scoreExtend; // 점수 회복: 목숨 +1 소리 (기존 완료 소리를 먼저 쓴다)
    [SerializeField] private Pile pile;
    [SerializeField] private HopperView hopper;
    [SerializeField] private AudioSource source;

    [Header("소리")]
    [SerializeField] private AudioClip keyClip;       // 맞는 키를 누름
    [SerializeField] private AudioClip mistakeClip;   // 틀린 키
    [SerializeField] private AudioClip moveClip;      // 구역 이동
    [SerializeField] private AudioClip completeClip;  // 부품 완료 (더미 처리 포함)
    [FormerlySerializedAs("pileDropClip")]
    [SerializeField] private AudioClip gateLiftClip;  // 밀림: 검사 게이트가 부품을 선반으로 올림
    [SerializeField] private AudioClip alertClip;     // 방해 이벤트 예고
    [SerializeField] private AudioClip trapdoorClip;  // 선반 바닥이 열려 폐기 호퍼로 떨어짐 (목숨 -1)
    [SerializeField] private AudioClip timerTickClip; // 덮개 타이머 마지막 구간, 바늘 깜빡임마다

    [Header("볼륨")]
    [SerializeField, Range(0f, 1f)] private float volume = 0.6f;

    private void OnEnable()
    {
        judge.KeyHit += OnKeyHit;
        judge.Judged += OnJudged;
        worker.MoveStarted += OnMoveStarted;
        interruptions.WarningStarted += OnWarningStarted;
        if (beltBreak != null)
        {
            beltBreak.WarningStarted += OnBeltWarning;
            beltBreak.Broke += OnBeltBroke;
            beltBreak.Repaired += OnBeltRepaired;
        }
        if (scoreExtend != null) scoreExtend.Extended += OnExtended;
        pile.Dropped += OnDropped;
        hopper.WarnBlinked += OnWarnBlinked;
    }

    private void OnDisable()
    {
        judge.KeyHit -= OnKeyHit;
        judge.Judged -= OnJudged;
        worker.MoveStarted -= OnMoveStarted;
        interruptions.WarningStarted -= OnWarningStarted;
        if (beltBreak != null)
        {
            beltBreak.WarningStarted -= OnBeltWarning;
            beltBreak.Broke -= OnBeltBroke;
            beltBreak.Repaired -= OnBeltRepaired;
        }
        if (scoreExtend != null) scoreExtend.Extended -= OnExtended;
        pile.Dropped -= OnDropped;
        hopper.WarnBlinked -= OnWarnBlinked;
    }

    private void OnExtended() { Play(completeClip); }

    // 끼인 부품을 빼내는 동안 간격마다 "깡" 소리 (새 소리가 생기기 전까지 완료음을 쓴다). Time.deltaTime이라 일시정지 중에는 멈춘다.
    private const float PrySoundInterval = 0.3f;
    private float pryTimer;

    private void Update()
    {
        if (beltBreak == null || worker.State != Worker.WorkerState.Repairing)
        {
            pryTimer = 0f;
            return;
        }

        pryTimer -= Time.deltaTime;
        if (pryTimer <= 0f)
        {
            pryTimer = PrySoundInterval;
            Play(completeClip);
        }
    }

    private void OnKeyHit()
    {
        Play(keyClip);
    }

    private void OnBeltWarning(int zone) { Play(alertClip); }
    private void OnBeltBroke(int zone) { Play(gateLiftClip); }
    private void OnBeltRepaired(int zone) { Play(completeClip); }

    private void OnWarningStarted(InterruptionData data)
    {
        Play(alertClip);
    }

    private void OnMoveStarted(int zoneIndex)
    {
        Play(moveClip);
    }

    private void OnJudged(JudgeResult result, int keyCount)
    {
        switch (result)
        {
            case JudgeResult.Perfect:
            case JudgeResult.Great:
            case JudgeResult.Good:
            case JudgeResult.Cleared:
            case JudgeResult.Rejected: // 선별은 일단 처리와 같은 소리
                Play(completeClip);
                break;
            case JudgeResult.Mistake:
                Play(mistakeClip);
                break;
            case JudgeResult.Pushed:
            case JudgeResult.RushLate:
                Play(gateLiftClip);
                break;
        }
    }

    private void OnDropped(Vector3 position)
    {
        Play(trapdoorClip);
    }

    private void OnWarnBlinked()
    {
        Play(timerTickClip);
    }

    // 여러 소리가 겹쳐도 끊기지 않도록 PlayOneShot을 쓴다.
    private void Play(AudioClip clip)
    {
        if (clip == null) return;
        source.PlayOneShot(clip, volume);
    }
}
