using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 작업 키(A·S·D) 입력을 읽어서 "어떤 부품 키를 눌렀는지"로 바꿔 알린다.
// 판정 같은 게임 규칙은 여기서 처리하지 않고, KeyPressed 이벤트를 받는 쪽(5단계 판정 스크립트)이 처리한다.
public class WorkerInput : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;

    [Header("입력 액션 (WorkControls 에셋에서 연결)")]
    [SerializeField] private InputActionReference boltAction;    // A
    [SerializeField] private InputActionReference gearAction;    // S
    [SerializeField] private InputActionReference springAction;  // D

    [Header("이동 액션 (←/→)")]
    [SerializeField] private InputActionReference moveLeftAction;
    [SerializeField] private InputActionReference moveRightAction;

    // 작업 키가 눌린 순간 한 번 발생한다.
    public event Action<PartType> KeyPressed;

    // 이동 키가 눌린 순간 한 번 발생한다. 인자는 방향: -1(왼쪽), +1(오른쪽).
    public event Action<int> MoveRequested;

    // 액션은 켜 둬야 입력을 받는다. 오브젝트가 꺼지면 함께 끈다.
    private void OnEnable()
    {
        boltAction.action.Enable();
        gearAction.action.Enable();
        springAction.action.Enable();
        moveLeftAction.action.Enable();
        moveRightAction.action.Enable();
    }

    private void OnDisable()
    {
        boltAction.action.Disable();
        gearAction.action.Disable();
        springAction.action.Disable();
        moveLeftAction.action.Disable();
        moveRightAction.action.Disable();
    }

    private void Update()
    {
        // 근무 중이 아닐 때(시작 화면, 결과 화면)는 작업 키를 무시한다.
        if (!gameRoot.IsPlaying) return;

        if (boltAction.action.WasPressedThisFrame()) Raise(PartType.Bolt);
        if (gearAction.action.WasPressedThisFrame()) Raise(PartType.Gear);
        if (springAction.action.WasPressedThisFrame()) Raise(PartType.Spring);

        // WasPressedThisFrame은 누른 프레임에만 true라서, 누르고 있어도 한 칸만 움직인다.
        if (moveLeftAction.action.WasPressedThisFrame()) MoveRequested?.Invoke(-1);
        if (moveRightAction.action.WasPressedThisFrame()) MoveRequested?.Invoke(+1);
    }

    private void Raise(PartType type)
    {
        // [임시 확인용] 판정이 붙기 전까지 입력이 들어오는지 Console로 확인한다.
        Debug.Log($"[WorkerInput] {type}");
        KeyPressed?.Invoke(type);
    }
}
