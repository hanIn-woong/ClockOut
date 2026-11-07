using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// 출근 화면 (PRD 2.12): 요일과 오늘의 공지를 보여 주고, CLOCK IN(또는 Space)으로 근무를 시작한다.
public class ClockInScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private WeekRunner week;
    [SerializeField] private TMP_Text dayText;     // 요일
    [SerializeField] private TMP_Text noticeText;  // 오늘의 공지

    private void OnEnable()
    {
        gameRoot.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        gameRoot.StateChanged -= OnStateChanged;
    }

    // 출근 상태로 들어올 때만 내용을 채운다.
    private void OnStateChanged(GameRoot.GameState state)
    {
        if (state != GameRoot.GameState.ClockIn) return;

        dayText.text = week.Today.dayName;
        noticeText.text = week.Today.notice;
    }

    private void Update()
    {
        if (gameRoot.State != GameRoot.GameState.ClockIn) return;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            gameRoot.OnClockInButton();
        }
    }
}
