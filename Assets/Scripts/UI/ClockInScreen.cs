using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 출근 화면 (PRD 2.12): 요일과 오늘의 공지를 보여 주고, CLOCK IN 버튼(또는 확인 입력: Space / 패드 A)으로 근무를 시작한다.
// 화면 켜고 끄기와 버튼 연결도 여기서 한다.
public class ClockInScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private MenuInput menuInput;  // 확인 입력 (Space / 패드 A)
    [SerializeField] private WeekRunner week;
    [SerializeField] private GameObject panel;     // 출근 화면 전체 (출근 상태에서만 보인다)
    [SerializeField] private Button clockInButton;
    [SerializeField] private TMP_Text dayText;     // 요일
    [SerializeField] private TMP_Text noticeText;  // 오늘의 공지 (아래에 규칙 안내 줄이 이어서 붙는다)
    [SerializeField] private int ruleFontSize = 30; // 규칙 안내 줄 글자 크기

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
        noticeText.text = week.Today.notice + BuildRuleLines();
    }

    // 오늘 켜진 콘텐츠의 규칙을 한 줄씩 만든다. 오늘 처음 켜진 것은 "NEW"를 붙여 맨 위에 둔다.
    // 왜: 공지 문구는 난이도와 상관없이 같아서, 규칙 안내는 요일 데이터에서 자동으로 만든다.
    // 안내는 튜토리얼 주간인 쉬움에서만 보인다. 그중에서도 오늘 새로 나오는 것이 있는 날에만 보인다 (금요일은 새로운 것이 없어 줄이 길기만 하므로 뺀다).
    private string BuildRuleLines()
    {
        if (GameSettings.Level != DifficultyLevel.Easy) return "";

        string repairKey = WorkerInput.GetMashLabel();
        var entries = new (ContentType type, string text)[]
        {
            (ContentType.Defective, "금 간 부품은 손대지 말고 흘려보낼 것"),
            (ContentType.Rush, "꼬리표 달린 부품은 급한 주문 (점수 2배, 놓치면 실수)"),
            (ContentType.Interruption, "파리·사장이 나타나면 화면 안내대로 털어 낼 것"),
            (ContentType.BeltBreak, $"벨트가 튀어나오면 그 자리에서 {repairKey}를 꾹 눌러 고칠 것"),
        };

        // NEW(오늘 처음 켜진 것)를 위로, 나머지를 아래로 모은다.
        var fresh = new List<string>();
        var old = new List<string>();
        foreach (var entry in entries)
        {
            if (week.LevelOf(entry.type) == ContentLevel.Off) continue;
            if (week.IsNewToday(entry.type)) fresh.Add("NEW " + entry.text);
            else old.Add(entry.text);
        }
        if (fresh.Count == 0) return ""; // 오늘 새로 나오는 것이 없으면 안내 줄을 모두 뺀다
        fresh.AddRange(old);

        // 규칙 줄은 공지보다 작은 글자로 줄여 한 화면에 들어오게 한다.
        return "\n\n<size=" + ruleFontSize + ">" + string.Join("\n", fresh) + "</size>";
    }

    // 확인 입력은 출근 화면에서만 근무를 시작한다. 다른 화면에서는 무시한다.
    private void OnConfirmPressed()
    {
        if (gameRoot.State != GameRoot.GameState.ClockIn) return;
        gameRoot.OnClockInButton();
    }
}
