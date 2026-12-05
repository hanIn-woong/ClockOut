using System;
using UnityEngine;

// 요일마다 켜고 끄는 콘텐츠 종류 (docs/spec-sub-content.md)
public enum ContentType { Interruption, Defective, Rush, BeltBreak }

// 콘텐츠의 요일별 역할 (모든 난이도 공통). 정수 값 순서(0, 1, 2)는 에셋에 저장된 값과 같아서 바꾸지 않는다.
//   Locked = 아직 안 열림, Learned = 앞선 요일에 열림, Featured = 오늘의 주력 (금요일은 전부)
public enum ContentRole { Locked, Learned, Featured }

// 요일별 오늘의 목표 종류 (WEEK-3). 목표 문구는 이 값과 goalTarget으로 코드(DailyGoal)에서 만든다.
public enum DailyGoalType { NoLifeLost, InterruptionsByInput, RushCompleted, JamsInTime, MistakesAtMost }

// 주 5일의 요일별 데이터 (PRD 2.12). 요일 순서대로 배열에 넣는다.
[CreateAssetMenu(fileName = "WeekData", menuName = "ClockOut/Week Data")]
public class WeekData : ScriptableObject
{
    [Serializable]
    public class Day
    {
        public string dayName = "MON";
        [Tooltip("난이도 곡선이 이 시점(초)부터 시작한다. 클수록 첫 순간부터 어렵다.")]
        public float startOffsetSeconds = 0f;

        [Header("작업 지시 (출근 화면)")]
        public string directive = "";   // 그날의 작업 지시 제목 (예: 사장 순시)
        [TextArea] public string notice = ""; // 작업 지시 아래 한 줄 설명

        [Header("마감 폭주 (0이면 없음)")]
        [Tooltip("퇴근 전 이 시간(초) 동안 부품 간격이 짧아진다.")]
        public float finalRushSeconds = 0f;
        [Tooltip("폭주 구간에서 1박 길이에 곱한다. 속도는 바꾸지 않는다(PRD 2.9).")]
        public float finalRushBeatMultiplier = 0.85f;

        [Header("오늘의 목표 (WEEK-3)")]
        public DailyGoalType goalType = DailyGoalType.NoLifeLost;
        [Tooltip("급한 주문 개수, 허용 실수 횟수. 다른 목표는 쓰지 않는다.")]
        public int goalTarget = 0;

        [Header("콘텐츠 역할 (모든 난이도 공통, 빈도는 난이도별 배율표로 정해진다)")]
        public ContentRole interruptions = ContentRole.Featured;   // 방해 이벤트(파리·사장)
        public ContentRole defectiveParts = ContentRole.Featured;  // 불량 부품
        public ContentRole rushOrders = ContentRole.Featured;      // 급한 주문 부품
        public ContentRole beltBreaks = ContentRole.Featured;      // 부품 끼임

        public ContentRole GetRole(ContentType type)
        {
            switch (type)
            {
                case ContentType.Interruption: return interruptions;
                case ContentType.Defective: return defectiveParts;
                case ContentType.Rush: return rushOrders;
                default: return beltBreaks;
            }
        }
    }

    // 난이도별 빈도 배율 (역할마다). 확률에는 곱하고, 이벤트 간격은 이 값으로 나눈다. Locked는 항상 0.
    [Serializable]
    public class RoleRates
    {
        public float learned = 1f;
        public float featured = 1f;
    }

    [Header("난이도 × 역할 빈도 배율 (쉬움 값은 예전 낮음 0.5 / 정상 1.0과 같다)")]
    public RoleRates easy = new RoleRates { learned = 0.5f, featured = 1f };
    public RoleRates normal = new RoleRates { learned = 1f, featured = 1.25f };
    public RoleRates hard = new RoleRates { learned = 1f, featured = 1.5f };

    public float RateOf(DifficultyLevel level, ContentRole role)
    {
        if (role == ContentRole.Locked) return 0f;
        RoleRates rates = level == DifficultyLevel.Easy ? easy : level == DifficultyLevel.Hard ? hard : normal;
        return role == ContentRole.Learned ? rates.learned : rates.featured;
    }

    [Tooltip("오늘의 목표를 달성한 날 1일분 수당(센트). 급여명세서와 결과 화면이 같이 읽는다.")]
    public int goalBonusCents = 100;

    public Day[] days;
}
