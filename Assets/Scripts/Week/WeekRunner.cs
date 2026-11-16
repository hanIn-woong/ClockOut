using UnityEngine;

// 현재 요일의 데이터를 알려 주고, 하루가 끝났을 때 주간 진행을 갱신한다.
public class WeekRunner : MonoBehaviour
{
    [SerializeField] private WeekData data;

    // 금요일 퇴근 뒤 DayIndex가 끝을 넘어가 있으면(RETRY로 새 주 시작) 월요일로 돌린다.
    private void Awake()
    {
        if (WeekProgress.DayIndex >= data.days.Length) WeekProgress.Reset();
    }

    // 금요일 퇴근 직후 결과 화면에서는 DayIndex가 끝을 넘어가므로 마지막 요일로 고정해 읽는다.
    public WeekData.Day Today => data.days[Mathf.Min(WeekProgress.DayIndex, data.days.Length - 1)];
    public float StartOffset => Today.startOffsetSeconds;
    public string DayNameAt(int index) => data.days[index].dayName;
    public bool IsLastDay => WeekProgress.DayIndex == data.days.Length - 1;

    // 퇴근 성공 시 호출. 그날 점수를 누적하고 주간 합계를 돌려준다.
    public int CompleteDay(int dayScore, int mistakes, int cleared, int dropped)
    {
        WeekProgress.CompleteDay(dayScore, mistakes, cleared, dropped);
        return WeekProgress.CarriedScore;
    }
}
