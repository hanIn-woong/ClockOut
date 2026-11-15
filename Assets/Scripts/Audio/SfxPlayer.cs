using UnityEngine;

// 핵심 효과음 (PRD 5.3): 키 입력, 실수, 이동, 완료, 더미 낙하, 방해 이벤트 예고.
// 게임 규칙은 건드리지 않고, Judge와 Worker의 이벤트를 받아서 소리만 낸다.
// 소리 파일은 인스펙터에서 바꿔 끼우면 된다 (지금은 직접 합성한 임시 소리).
public class SfxPlayer : MonoBehaviour
{
    [SerializeField] private Judge judge;
    [SerializeField] private Worker worker;
    [SerializeField] private InterruptionDirector interruptions;
    [SerializeField] private AudioSource source;

    [Header("소리")]
    [SerializeField] private AudioClip keyClip;       // 맞는 키를 누름
    [SerializeField] private AudioClip mistakeClip;   // 틀린 키
    [SerializeField] private AudioClip moveClip;      // 구역 이동
    [SerializeField] private AudioClip completeClip;  // 부품 완료 (더미 처리 포함)
    [SerializeField] private AudioClip pileDropClip;  // 밀려서 더미로 떨어짐
    [SerializeField] private AudioClip alertClip;     // 방해 이벤트 예고

    [Header("볼륨")]
    [SerializeField, Range(0f, 1f)] private float volume = 0.6f;

    private void OnEnable()
    {
        judge.KeyHit += OnKeyHit;
        judge.Judged += OnJudged;
        worker.MoveStarted += OnMoveStarted;
        interruptions.WarningStarted += OnWarningStarted;
    }

    private void OnDisable()
    {
        judge.KeyHit -= OnKeyHit;
        judge.Judged -= OnJudged;
        worker.MoveStarted -= OnMoveStarted;
        interruptions.WarningStarted -= OnWarningStarted;
    }

    private void OnKeyHit()
    {
        Play(keyClip);
    }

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
                Play(completeClip);
                break;
            case JudgeResult.Mistake:
                Play(mistakeClip);
                break;
            case JudgeResult.Pushed:
                Play(pileDropClip);
                break;
        }
    }

    // 여러 소리가 겹쳐도 끊기지 않도록 PlayOneShot을 쓴다.
    private void Play(AudioClip clip)
    {
        if (clip == null) return;
        source.PlayOneShot(clip, volume);
    }
}
