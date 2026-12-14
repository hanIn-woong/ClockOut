using UnityEngine;

// 근무 시계 (PRD 2.5). 하루 길이(실제 초)가 게임 안 시작~퇴근 시각에 해당한다.
// 시계가 퇴근 시각에 닿으면 근무를 끝낸다.
public class Clock : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;

    [Header("근무 시계 (PRD 5장)")]
    [SerializeField] private float dayLength = 180f;  // 실제 초
    [SerializeField] private int startHour = 9;       // 임시 표기 (PRD 6장: 미정)
    [SerializeField] private int endHour = 18;

    private float elapsed;

    // 근무 시작 후 지난 실제 시간(초). 0 ~ dayLength.
    public float Elapsed => elapsed;

    // 퇴근까지 남은 실제 시간(초).
    public float Remaining => dayLength - elapsed;

    // 퇴근 시각 글자 (예: "18:00"). HUD가 "13:20 / 18:00"처럼 목표를 같이 보여 줄 때 쓴다.
    public string EndTimeText => $"{endHour:00}:00";

    // 게임 안 현재 시각을 분 단위로 준다 (0시부터). 글자가 바뀌는 때를 문자열을 만들지 않고 알아내는 데 쓴다.
    public int Minutes
    {
        get
        {
            int startMinutes = startHour * 60;
            int endMinutes = endHour * 60;
            float progress = elapsed / dayLength;
            return startMinutes + Mathf.FloorToInt(progress * (endMinutes - startMinutes));
        }
    }

    // 게임 안 현재 시각. 분 단위로 자르고 "HH:MM" 형식으로 준다.
    public string TimeText
    {
        get
        {
            int minutes = Minutes;
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }
    }

    private void Update()
    {
        if (!gameRoot.IsPlaying) return;
        Advance(Time.deltaTime);
    }

    // 실제 시간이 지난 만큼 시계를 진행한다. 퇴근 시각에 닿으면 근무를 끝낸다.
    public void Advance(float seconds)
    {
        if (!gameRoot.IsPlaying) return;

        elapsed = Mathf.Min(elapsed + seconds, dayLength);

        if (elapsed >= dayLength)
        {
            // [임시 확인용] 퇴근 성공과 라인 정지의 구분은 결과 화면 단계에서 추가한다.
            Debug.Log("[Clock] 퇴근 시각 도달");
            gameRoot.EndGame(GameRoot.EndReason.ClockOut);
        }
    }
}
