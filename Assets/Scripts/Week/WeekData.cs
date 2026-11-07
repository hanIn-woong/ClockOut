using System;
using UnityEngine;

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
    }

    public Day[] days;
}
