using System;
using UnityEngine;

// 출근 화면에 띄우는 명언 목록 (docs/spec-clockin-quote.md).
// 왜 따로: 명언은 요일과 상관없이 뽑고, 문장만 따로 고치기 쉽게 하려고 요일 데이터(WeekData)와 분리했다.
[CreateAssetMenu(fileName = "Quotes", menuName = "ClockOut/Quote Set")]
public class QuoteSet : ScriptableObject
{
    [Serializable]
    public class Quote
    {
        [TextArea] public string text;   // 문장 (따옴표는 코드에서 붙이므로 넣지 않는다)
        public string source;            // 출처
    }

    public Quote[] quotes;
}
