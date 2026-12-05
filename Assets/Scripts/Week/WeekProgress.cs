using System.Collections.Generic;

// 주간 진행 상태 (PRD 2.12). static이라 씬을 다시 불러와도 값이 남는다.
// 요일 사이에 이어지는 것은 점수뿐이다. 더미·패널티·콤보는 씬과 함께 초기화된다.
public static class WeekProgress
{
    // 지금 근무할 요일 (0 = 월)
    public static int DayIndex { get; private set; }

    // 이번 주를 시작한 난이도. 주는 시작한 난이도에 묶인다 (저장 파일의 week 칸과 비교한다).
    public static DifficultyLevel Level { get; private set; }

    // 퇴근에 성공한 요일들의 점수 합계
    public static int CarriedScore { get; private set; }

    // 급여명세서용 기록 (PRD 2.12, 2.13): 요일별 점수, 주간 전체의 실수·선반 처리·폐기 횟수
    public static readonly List<int> DayScores = new List<int>();
    public static readonly List<bool> DayGoals = new List<bool>(); // 요일별 오늘의 목표 달성 여부 (DayScores와 같은 길이)
    public static int MistakeTotal { get; private set; }
    public static int ClearedTotal { get; private set; }
    public static int DroppedTotal { get; private set; } // 폐기된 부품 수 (급여명세서 공제02)

    // 이어할 진행이 있는가 (월요일 전이나 금요일 퇴근 뒤가 아니다)
    public static bool HasProgress => DayIndex >= 1 && DayIndex < SaveSystem.DaysPerWeek;

    public static void Reset()
    {
        Level = GameSettings.Level;
        DayIndex = 0;
        CarriedScore = 0;
        DayScores.Clear();
        DayGoals.Clear();
        MistakeTotal = 0;
        ClearedTotal = 0;
        DroppedTotal = 0;
    }

    // 저장 파일에서 주간 진행을 되살린다. 현재 요일과 합계는 저장하지 않고 요일별 점수에서 다시 계산한다.
    public static void Restore(DifficultyLevel level, int[] dayScores, bool[] dayGoals, int mistakes, int cleared, int dropped)
    {
        Reset();
        Level = level;
        DayScores.AddRange(dayScores);
        DayGoals.AddRange(dayGoals);
        foreach (int score in dayScores) CarriedScore += score;
        DayIndex = dayScores.Length;
        MistakeTotal = mistakes;
        ClearedTotal = cleared;
        DroppedTotal = dropped;
    }

    // 퇴근 성공 시 그날 점수를 더하고 다음 요일로 넘어간다. 라인 정지에는 호출하지 않는다(그날 점수 버림).
    public static void CompleteDay(int dayScore, int mistakes, int cleared, int dropped, bool goalMet)
    {
        CarriedScore += dayScore;
        DayScores.Add(dayScore);
        DayGoals.Add(goalMet);
        MistakeTotal += mistakes;
        ClearedTotal += cleared;
        DroppedTotal += dropped;
        DayIndex++;
    }
}
