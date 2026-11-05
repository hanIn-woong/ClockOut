using UnityEngine;

// 방해 이벤트 한 종류의 데이터 (PRD 3.2, 3.3). 코드에 숫자를 박지 않고 에셋으로 둔다.
// 파리, 감시 화면 속 사장 같은 종류마다 에셋 하나씩 만든다.
[CreateAssetMenu(fileName = "Interruption", menuName = "ClockOut/Interruption Data")]
public class InterruptionData : ScriptableObject
{
    // 묶임을 푸는 입력 방식
    // AlternateArrows: ← / → 를 번갈아 (같은 방향 연타는 세지 않음) / MashSpace: Space 연타
    public enum ReleaseInput { AlternateArrows, MashSpace }

    [SerializeField] private string displayName = "Interruption";
    [SerializeField] private ReleaseInput releaseInput = ReleaseInput.MashSpace;
    [SerializeField, Min(1)] private int releaseCount = 10;       // 해제에 필요한 입력 횟수
    [SerializeField, Min(0f)] private float warningSeconds = 1f;  // 예고 시간 (이 동안은 평소처럼 움직일 수 있다)
    [SerializeField, Min(0.1f)] private float maxBoundSeconds = 4f; // 못 풀어도 이 시간이 지나면 자동으로 풀린다

    public string DisplayName => displayName;
    public ReleaseInput Input => releaseInput;
    public int ReleaseCount => releaseCount;
    public float WarningSeconds => warningSeconds;
    public float MaxBoundSeconds => maxBoundSeconds;
}
