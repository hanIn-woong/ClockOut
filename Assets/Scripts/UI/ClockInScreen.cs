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
    [SerializeField] private TMP_Text noticeText;  // 오늘의 공지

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
        noticeText.text = week.Today.notice;
    }

    // 확인 입력은 출근 화면에서만 근무를 시작한다. 다른 화면에서는 무시한다.
    private void OnConfirmPressed()
    {
        if (gameRoot.State != GameRoot.GameState.ClockIn) return;
        gameRoot.OnClockInButton();
    }
}
