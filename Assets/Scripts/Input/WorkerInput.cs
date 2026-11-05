using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 작업 키(A·S·D) 입력을 읽어서 "어떤 키를 눌렀는지"(WorkKey)로 알린다.
// 판정 같은 게임 규칙은 여기서 처리하지 않고, KeyPressed 이벤트를 받는 쪽(Judge)이 처리한다.
public class WorkerInput : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;

    // 액션 이름(Bolt/Gear/Spring)은 1.x에서 키가 곧 부품 종류였을 때의 이름이다.
    // 2.0에서는 각각 A·S·D 키일 뿐이라, 에셋 참조가 깨지지 않도록 이름은 그대로 둔다.
    [Header("입력 액션 (WorkControls 에셋에서 연결)")]
    [SerializeField] private InputActionReference boltAction;    // A
    [SerializeField] private InputActionReference gearAction;    // S
    [SerializeField] private InputActionReference springAction;  // D

    [Header("이동 액션 (←/→)")]
    [SerializeField] private InputActionReference moveLeftAction;
    [SerializeField] private InputActionReference moveRightAction;

    [Header("연타 액션 (Space, 방해 이벤트 해제용)")]
    [SerializeField] private InputActionReference mashAction;

    // 작업 키가 눌린 순간 한 번 발생한다.
    public event Action<WorkKey> KeyPressed;

    // 이동 키가 눌린 순간 한 번 발생한다. 인자는 방향: -1(왼쪽), +1(오른쪽).
    public event Action<int> MoveRequested;

    // 연타 키(Space)가 눌린 순간 한 번 발생한다. 방해 이벤트 해제에만 쓴다.
    public event Action MashPressed;

    // 액션은 켜 둬야 입력을 받는다. 오브젝트가 꺼지면 함께 끈다.
    private void OnEnable()
    {
        boltAction.action.Enable();
        gearAction.action.Enable();
        springAction.action.Enable();
        moveLeftAction.action.Enable();
        moveRightAction.action.Enable();
        mashAction.action.Enable();
    }

    private void OnDisable()
    {
        boltAction.action.Disable();
        gearAction.action.Disable();
        springAction.action.Disable();
        moveLeftAction.action.Disable();
        moveRightAction.action.Disable();
        mashAction.action.Disable();
    }

    private void Update()
    {
        // 근무 중이 아닐 때(시작 화면, 결과 화면)는 작업 키를 무시한다.
        if (!gameRoot.IsPlaying) return;

        if (boltAction.action.WasPressedThisFrame()) KeyPressed?.Invoke(WorkKey.A);
        if (gearAction.action.WasPressedThisFrame()) KeyPressed?.Invoke(WorkKey.S);
        if (springAction.action.WasPressedThisFrame()) KeyPressed?.Invoke(WorkKey.D);

        // WasPressedThisFrame은 누른 프레임에만 true라서, 누르고 있어도 한 칸만 움직인다.
        if (moveLeftAction.action.WasPressedThisFrame()) MoveRequested?.Invoke(-1);
        if (moveRightAction.action.WasPressedThisFrame()) MoveRequested?.Invoke(+1);
        if (mashAction.action.WasPressedThisFrame()) MashPressed?.Invoke();
    }
}
