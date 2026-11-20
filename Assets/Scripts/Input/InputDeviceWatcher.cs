using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어가 마지막으로 쓴 입력 장치가 키보드인지 게임패드인지 알려 준다.
// 화면에 버튼 이름(키보드 A·S·D / 패드 X·Y·B)을 장치에 맞게 보여 줄 때만 쓴다.
// 게임 규칙(판정, 이동)은 이 값을 보지 않는다. 장치가 바뀌어도 게임 규칙은 그대로다.
public static class InputDeviceWatcher
{
    // WorkControls 에셋의 Control Scheme 이름과 같아야 한다.
    public const string KeyboardScheme = "Keyboard";
    public const string GamepadScheme = "Gamepad";

    // 이 세기(0~1) 이상으로 눌러야 장치를 바꾼 것으로 본다. 버튼·키는 눌리면 1, 스틱·트리거는 어느 정도 밀어야 넘는다.
    private const float MinActuation = 0.5f;

    public static string CurrentScheme { get; private set; } = KeyboardScheme;

    // 마지막으로 쓴 장치 종류가 바뀔 때 한 번 발생한다.
    public static event Action SchemeChanged;

    // 지금 쓰던 패드가 빠졌을 때 한 번 발생한다. 어떤 장치인지는 알리지 않는다.
    // 근무 중이면 GameRoot가 받아서 일시정지한다.
    public static event Action ActiveDeviceLost;

    // 아래 두 메서드는 게임이 시작될 때 Unity가 자동으로 호출한다 (씬에 둘 필요 없음).

    // 1) 가장 먼저: 에디터에서 Play를 여러 번 눌러도 지난 값이 남지 않도록 처음 상태로 되돌린다.
    //    이 프로젝트는 도메인 리로드를 꺼 두어서(Enter Play Mode 설정) static 값이 Play 사이에 남기 때문이다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        CurrentScheme = KeyboardScheme;
        SchemeChanged = null;
        ActiveDeviceLost = null;
    }

    // 2) 씬을 불러온 뒤: Input System에 구독한다.
    //    더 일찍 구독하면 Input System이 씬을 불러오기 직전(BeforeSceneLoad)에 자기 콜백 목록을 비우면서 구독이 지워진다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Subscribe()
    {
        InputSystem.onActionChange -= OnActionChange;
        InputSystem.onActionChange += OnActionChange;

        InputSystem.onDeviceChange -= OnDeviceChange;
        InputSystem.onDeviceChange += OnDeviceChange;
    }

    // 창이 포커스를 되찾았을 때 호출한다. 포커스를 잃으면 Input System이 패드를 꺼 두는데(기본 설정),
    // 에디터에서 다른 창에 갔다 오면 꺼진 채로 남아 패드가 먹통이 되는 일이 있어 다시 켠다.
    public static void EnableAllGamepads()
    {
        foreach (Gamepad pad in Gamepad.all)
        {
            if (!pad.enabled) InputSystem.EnableDevice(pad);
        }
    }

    // 패드가 빠지면(USB 뽑힘, 무선 끊김) 알린다. 다시 꽂았을 때(Added)는 아무것도 하지 않는다.
    // 플레이어가 Start나 "계속"으로 직접 다시 시작한다.
    private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (change != InputDeviceChange.Removed) return;
        if (!(device is Gamepad) || CurrentScheme != GamepadScheme) return;

        ActiveDeviceLost?.Invoke();

        // 패드를 쓸 수 없으니 키보드로 되돌려 부품 글자(A S D)와 메뉴 선택 표시를 정리한다.
        CurrentScheme = KeyboardScheme;
        SchemeChanged?.Invoke();
    }

    // 어떤 액션이든 실제로 눌리면(Performed) 그 입력을 만든 장치를 확인한다.
    // 마우스는 무시한다. 마우스를 살짝 움직였다고 패드 표시가 키보드로 바뀌면 안 되기 때문이다.
    private static void OnActionChange(object obj, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed) return;

        InputControl control = (obj as InputAction)?.activeControl;
        if (control == null) return;

        // 눌린 세기가 약하면 무시한다. 낡은 패드는 스틱이 가만히 있어도 중립 값이 흔들려서 UI 내비게이션 같은
        // 액션이 계속 실행되는데(세기 0), 그때마다 "패드를 썼다"고 보면 키보드로 바꿔도 바로 패드로 되돌아간다.
        if (control.EvaluateMagnitude() < MinActuation) return;

        InputDevice device = control.device;
        string scheme;
        if (device is Gamepad) scheme = GamepadScheme;
        else if (device is Keyboard) scheme = KeyboardScheme;
        else return;

        if (scheme == CurrentScheme) return;
        CurrentScheme = scheme;
        SchemeChanged?.Invoke();
    }
}
