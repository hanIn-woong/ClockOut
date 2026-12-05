using UnityEngine;

// 현재 요일의 데이터를 알려 주고, 하루가 끝났을 때 주간 진행을 갱신한다.
public class WeekRunner : MonoBehaviour
{
    [SerializeField] private WeekData data;

    // 금요일 퇴근 뒤 DayIndex가 끝을 넘어가 있으면(RETRY로 새 주 시작) 월요일로 돌린다.
    private void Awake()
    {
        if (data.days.Length != SaveSystem.DaysPerWeek)
            Debug.LogError($"[WeekRunner] 요일 수({data.days.Length})가 SaveSystem.DaysPerWeek({SaveSystem.DaysPerWeek})와 다릅니다. 상수를 고치세요.", this);
        if (WeekProgress.DayIndex >= data.days.Length) WeekProgress.Reset();
    }

    // 금요일 퇴근 직후 결과 화면에서는 DayIndex가 끝을 넘어가므로 마지막 요일로 고정해 읽는다.
    public WeekData.Day Today => data.days[Mathf.Min(WeekProgress.DayIndex, data.days.Length - 1)];
    public float StartOffset => Today.startOffsetSeconds;
    public string DayNameAt(int index) => data.days[index].dayName;
    public int DayCount => data.days.Length;
    public int GoalBonusCents => data.goalBonusCents;
    public int TodayIndex => DayIndexToday; // 금요일 퇴근 직후에도 마지막 요일로 고정
    public bool IsLastDay => WeekProgress.DayIndex == data.days.Length - 1;

    // 오늘 이 콘텐츠의 역할. 모든 난이도가 요일 데이터대로 열린다 (난이도는 숫자만 바꾼다).
    public ContentRole RoleOf(ContentType type) => RoleAt(DayIndexToday, type);

    // 빈도 배율 = 난이도 × 역할 표(WeekData). 확률에는 곱하고, 간격은 이 값으로 나눈다.
    public float RateOf(ContentType type) => data.RateOf(GameSettings.Level, RoleOf(type));

    public float InterruptionRate => RateOf(ContentType.Interruption);
    public float DefectRate => RateOf(ContentType.Defective);
    public float RushRate => RateOf(ContentType.Rush);
    public float BeltBreakRate => RateOf(ContentType.BeltBreak);

    // 오늘 처음 켜진 콘텐츠인가 (이번 주 앞선 요일에는 한 번도 안 켜졌다). 출근 화면의 NEW 표시용.
    public bool IsNewToday(ContentType type)
    {
        int today = DayIndexToday;
        if (RoleAt(today, type) == ContentRole.Locked) return false;
        for (int i = 0; i < today; i++)
        {
            if (RoleAt(i, type) != ContentRole.Locked) return false;
        }
        return true;
    }

    private int DayIndexToday => Mathf.Min(WeekProgress.DayIndex, data.days.Length - 1);

    private ContentRole RoleAt(int dayIndex, ContentType type) => data.days[dayIndex].GetRole(type);

    // 퇴근 성공 시 호출. 그날 점수를 누적하고 주간 합계를 돌려준다.
    public int CompleteDay(int dayScore, int mistakes, int cleared, int dropped, bool goalMet)
    {
        WeekProgress.CompleteDay(dayScore, mistakes, cleared, dropped, goalMet);
        return WeekProgress.CarriedScore;
    }
}
