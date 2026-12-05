using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// 출근 화면 (PRD 2.12): 요일과 랜덤 명언을 보여 주고, CLOCK IN 버튼(또는 확인 입력: Space / 패드 A)으로 근무를 시작한다.
// 화면 켜고 끄기와 버튼 연결도 여기서 한다.
public class ClockInScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private MenuInput menuInput;  // 확인 입력 (Space / 패드 A)
    [SerializeField] private WeekRunner week;
    [SerializeField] private GameObject panel;     // 출근 화면 전체 (출근 상태에서만 보인다)
    [SerializeField] private Button clockInButton;
    [SerializeField] private TMP_Text dayText;     // 요일
    [SerializeField] private TMP_Text weekStripText; // 주간 진행 두 줄 (월 화 [수] 목 금 / 난이도 · 이번 주 점수)
    [FormerlySerializedAs("noticeText")]
    [SerializeField] private TMP_Text quoteText;   // 오늘의 명언 (문장 + 출처)
    [SerializeField] private TMP_Text ruleText;    // 규칙 안내 줄 (EASY의 NEW)
    [SerializeField] private TMP_Text goalText;    // 오늘의 목표 한 줄 (WEEK-3)
    [SerializeField] private DailyGoal dailyGoal;
    [SerializeField] private QuoteSet quotes;      // 명언 목록

    // 셔플 백: 목록을 섞어 순서대로 하나씩 꺼내고, 다 쓰면 다시 섞는다. (실행 중에만 유지, 저장 안 함)
    // 왜: 한 주가 5일뿐이라 같은 문장이 연달아 나오면 바로 티가 난다.
    private List<int> bag = new List<int>();
    private int lastIndex = -1;  // 직전에 보여 준 명언 번호

    private void Awake()
    {
        clockInButton.onClick.AddListener(gameRoot.OnClockInButton);
    }

    private void OnEnable()
    {
        gameRoot.StateChanged += OnStateChanged;

        if (menuInput == null)
        {
            Debug.LogError("[ClockInScreen] MenuInput이 연결되지 않았습니다. 확인 입력으로 출근할 수 없습니다.", this);
            return;
        }
        menuInput.ConfirmPressed += OnConfirmPressed;
    }

    private void OnDisable()
    {
        gameRoot.StateChanged -= OnStateChanged;
        if (menuInput != null) menuInput.ConfirmPressed -= OnConfirmPressed;
    }

    // 출근 상태일 때만 보이고, 들어올 때 내용을 채운다.
    private void OnStateChanged(GameRoot.GameState state)
    {
        panel.SetActive(state == GameRoot.GameState.ClockIn);
        if (state != GameRoot.GameState.ClockIn) return;

        dayText.text = week.Today.dayName;
        weekStripText.text = BuildWeekStrip();
        quoteText.text = BuildQuote(NextQuote());
        ruleText.text = BuildRuleLines();
        goalText.text = "오늘의 목표: " + dailyGoal.TargetText;
    }

    // 1줄: 요일 첫 글자 다섯 개. 지난 요일은 회색 취소선(도장 찍은 느낌), 오늘은 [수] 강조색, 남은 요일은 흰색.
    // 2줄: 난이도 · 이번 주 점수 (월요일은 첫 출근). 강조색은 "지금 여기를 봐"에만 쓰는 규칙이라 오늘 표시에만 쓴다.
    private string BuildWeekStrip()
    {
        int today = week.TodayIndex;
        var days = new List<string>();
        for (int i = 0; i < week.DayCount; i++)
        {
            string letter = week.DayNameAt(i).Substring(0, 1);
            if (i < today) days.Add($"<color=#8A8A8A><s>{letter}</s></color>");
            else if (i == today) days.Add($"<color=#E8A33D>[{letter}]</color>");
            else days.Add($"<color=#F0F0F0>{letter}</color>");
        }

        string total = WeekProgress.DayIndex == 0 ? "첫 출근" : $"이번 주 {NumberFormat.Score(WeekProgress.CarriedScore)}";
        return string.Join("   ", days) + "\n" + $"{GameSettings.DisplayName(GameSettings.Level)} · {total}";
    }

    // 셔플 백에서 다음 명언을 꺼낸다. 목록이 없으면 오류를 남기고 null.
    private QuoteSet.Quote NextQuote()
    {
        if (quotes == null || quotes.quotes == null || quotes.quotes.Length == 0)
        {
            Debug.LogError("[ClockInScreen] QuoteSet이 비어 있거나 연결되지 않았습니다. 명언을 보여 줄 수 없습니다.", this);
            return null;
        }

        int count = quotes.quotes.Length;
        if (bag.Count == 0)
        {
            // 0~count-1을 한 번씩 담아 섞는다 (Fisher-Yates).
            for (int i = 0; i < count; i++) bag.Add(i);
            for (int i = count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (bag[i], bag[j]) = (bag[j], bag[i]);
            }
            // 새로 섞은 첫 문장이 직전 문장과 같으면 한 칸 뒤와 바꾼다.
            if (count > 1 && bag[0] == lastIndex) (bag[0], bag[1]) = (bag[1], bag[0]);
        }

        lastIndex = bag[0];
        bag.RemoveAt(0);
        return quotes.quotes[lastIndex];
    }

    // “문장” 한 줄 + 다음 줄에 작은 회색 출처. 한 글자 칸에 넣어 문장 길이가 달라도 간격이 일정하다.
    private static string BuildQuote(QuoteSet.Quote quote)
    {
        if (quote == null) return "";
        return $"“{quote.text}”\n<size=33><color=#8A8A8A>— {quote.source}</color></size>";
    }

    // 오늘 처음 켜진 콘텐츠의 규칙만 "NEW"를 붙여 한 줄씩 만든다. 이미 배운 것은 다시 적지 않는다.
    // 왜: 규칙 안내는 난이도와 상관없이 같은 문구라서, 요일 데이터에서 자동으로 만든다.
    // 모든 난이도에 보인다 (요일 구조가 모든 난이도 공통이고, 난이도는 숫자만 바꾼다). 새로 나오는 것이 없는 날(월·금)은 NEW 줄이 없다.
    private string BuildRuleLines()
    {
        string repairKey = WorkerInput.GetMashLabel();
        var entries = new (ContentType type, string text)[]
        {
            (ContentType.Defective, "금 간 부품은 손대지 말고 흘려보낼 것"),
            (ContentType.Rush, "꼬리표 달린 부품은 급한 주문 (점수 2배)"),
            (ContentType.Interruption, "파리·사장이 나타나면 화면 안내대로 털어 낼 것"),
            (ContentType.BeltBreak, $"부품이 끼이면 그 자리에서 {repairKey}를 꾹 눌러 빼낼 것 (빼낸 부품은 불량일 수 있음)"),
        };

        // 오늘 처음 켜진 것(NEW)만 모은다.
        var fresh = new List<string>();
        foreach (var entry in entries)
        {
            if (week.RoleOf(entry.type) == ContentRole.Locked) continue;
            if (week.IsNewToday(entry.type)) fresh.Add("NEW " + entry.text);
        }
        // 별도 글자 칸(RuleText)이라 크기는 그 칸 자체 설정(33)을 따른다.
        string directive = BuildDirective();
        return fresh.Count == 0 ? directive : directive + "\n" + string.Join("\n", fresh);
    }

    // "─ 작업 지시: 주문 폭주 ─" + 회색 한 줄 설명. 요일 데이터에 없으면 빈 줄.
    private string BuildDirective()
    {
        WeekData.Day day = week.Today;
        if (string.IsNullOrEmpty(day.directive)) return "";
        string text = $"─ 작업 지시: {day.directive} ─";
        if (!string.IsNullOrEmpty(day.notice)) text += $"\n<color=#8A8A8A>{day.notice}</color>";
        return text;
    }

    // 확인 입력은 출근 화면에서만 근무를 시작한다. 다른 화면에서는 무시한다.
    private void OnConfirmPressed()
    {
        if (gameRoot.State != GameRoot.GameState.ClockIn) return;
        gameRoot.OnClockInButton();
    }
}
