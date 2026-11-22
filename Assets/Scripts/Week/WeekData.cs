using System;
using UnityEngine;

// 요일마다 켜고 끄는 콘텐츠 종류 (docs/spec-sub-content.md)
public enum ContentType { Interruption, Defective, Rush, BeltBreak }

// 콘텐츠가 나오는 빈도 단계. 끔 = 안 나옴, 낮음 = 정상의 절반, 정상 = 그대로.
public enum ContentLevel { Off, Low, Full }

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
        [TextArea] public string notice = "";   // 오늘의 공지 (40번 출근 화면에서 표시)

        [Header("콘텐츠 빈도 (EASY에서만 쓰인다. NORMAL·HARD는 항상 Full)")]
        public ContentLevel interruptions = ContentLevel.Full;   // 방해 이벤트(파리·사장)
        public ContentLevel defectiveParts = ContentLevel.Full;  // 불량 부품
        public ContentLevel rushOrders = ContentLevel.Full;      // 급한 주문 부품
        public ContentLevel beltBreaks = ContentLevel.Full;      // 부품 끼임

        public ContentLevel GetLevel(ContentType type)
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

    [Tooltip("빈도 '낮음'일 때 곱하는 배율. 확률은 곱하고, 이벤트 간격은 이 값으로 나눈다.")]
    public float lowFrequencyMultiplier = 0.5f;

    public Day[] days;
}
