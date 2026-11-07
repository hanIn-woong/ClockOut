// 주간 진행 상태 (PRD 2.12). static이라 씬을 다시 불러와도 값이 남는다.
// 요일 사이에 이어지는 것은 점수뿐이다. 더미·패널티·콤보는 씬과 함께 초기화된다.
public static class WeekProgress
{
    // 지금 근무할 요일 (0 = 월)
    public static int DayIndex { get; private set; }

    // 퇴근에 성공한 요일들의 점수 합계
    public static int CarriedScore { get; private set; }

    public static void Reset()
    {
        DayIndex = 0;
        CarriedScore = 0;
    }

    // 퇴근 성공 시 그날 점수를 더하고 다음 요일로 넘어간다. 라인 정지에는 호출하지 않는다(그날 점수 버림).
    public static void CompleteDay(int dayScore)
    {
        CarriedScore += dayScore;
        DayIndex++;
    }
}
