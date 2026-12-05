using System.Globalization;

// 점수 표기를 한곳에서 통일한다: 12340 → "12,340". 횟수와 시각에는 쓰지 않는다.
// InvariantCulture라서 PC 언어 설정과 상관없이 구분 기호가 항상 쉼표다.
public static class NumberFormat
{
    public static string Score(int value) => value.ToString("#,0", CultureInfo.InvariantCulture);

    // 금액(센트 단위 정수): 1달러 미만이면 "10¢", 아니면 "$4.00". 급여명세서와 결과 화면 수당 줄이 같이 쓴다.
    public static string Money(int cents)
    {
        if (cents > 0 && cents < 100) return cents + "¢";
        return $"${cents / 100}.{cents % 100:00}";
    }
}
