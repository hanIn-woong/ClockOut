using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 게임 밖(메뉴) 입력: 출근 확인과 일시정지.
// WorkerInput(게임 안 입력)과 액션 맵을 나눠 두어, 근무 중 키와 메뉴 키를 따로 관리한다.
// 어떤 장치(키보드 Space·Esc / 패드 A·Start)로 눌렀는지는 알리지 않고, "확인", "일시정지"라는 행동만 알린다.
public class MenuInput : MonoBehaviour
{
    [Header("입력 액션 (WorkControls 에셋의 Menu 맵에서 연결)")]
    [SerializeField] private InputActionReference confirmAction; // Space / 패드 A
    [SerializeField] private InputActionReference pauseAction;   // Esc / 패드 Start

    // 일시정지 키 이름 (키보드 Esc, 패드 Start). 키 안내 글자(KeyGuideText)의 {pause}가 쓴다.
    // 이름은 입력 바인딩에서 읽어 오므로 에셋에서 바인딩을 바꾸면 표시도 따라간다.
    public string PauseLabel
    {
        get
        {
            string label = WorkerInput.LabelFor(pauseAction.action);
            return label == "ESCAPE" ? "Esc" : label; // 키보드 키 이름은 대문자로 오므로 읽기 쉬운 표기로
        }
    }

    // 확인 입력이 눌린 순간 한 번 발생한다. 출근 화면에서 근무를 시작할 때 쓴다.
    public event Action ConfirmPressed;

    // 일시정지 입력이 눌린 순간 한 번 발생한다.
    public event Action PausePressed;

    private void OnEnable()
    {
        confirmAction.action.Enable();
        pauseAction.action.Enable();
    }

    private void OnDisable()
    {
        confirmAction.action.Disable();
        pauseAction.action.Disable();
    }

    private void Update()
    {
        if (confirmAction.action.WasPressedThisFrame()) ConfirmPressed?.Invoke();
        if (pauseAction.action.WasPressedThisFrame()) PausePressed?.Invoke();
    }
}
