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
