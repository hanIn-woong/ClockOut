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

    public static string CurrentScheme { get; private set; } = KeyboardScheme;

    // 마지막으로 쓴 장치 종류가 바뀔 때 한 번 발생한다.
    public static event Action SchemeChanged;

    // 아래 두 메서드는 게임이 시작될 때 Unity가 자동으로 호출한다 (씬에 둘 필요 없음).

    // 1) 가장 먼저: 에디터에서 Play를 여러 번 눌러도 지난 값이 남지 않도록 처음 상태로 되돌린다.
    //    이 프로젝트는 도메인 리로드를 꺼 두어서(Enter Play Mode 설정) static 값이 Play 사이에 남기 때문이다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        CurrentScheme = KeyboardScheme;
        SchemeChanged = null;
    }

    // 2) 씬을 불러온 뒤: Input System에 구독한다.
    //    더 일찍 구독하면 Input System이 씬을 불러오기 직전(BeforeSceneLoad)에 자기 콜백 목록을 비우면서 구독이 지워진다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Subscribe()
    {
        InputSystem.onActionChange -= OnActionChange;
        InputSystem.onActionChange += OnActionChange;
    }

    // 어떤 액션이든 실제로 눌리면(Performed) 그 입력을 만든 장치를 확인한다.
    // 마우스는 무시한다. 마우스를 살짝 움직였다고 패드 표시가 키보드로 바뀌면 안 되기 때문이다.
    private static void OnActionChange(object obj, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed) return;

        InputDevice device = (obj as InputAction)?.activeControl?.device;
        string scheme;
        if (device is Gamepad) scheme = GamepadScheme;
        else if (device is Keyboard) scheme = KeyboardScheme;
        else return;

        if (scheme == CurrentScheme) return;
        CurrentScheme = scheme;
        SchemeChanged?.Invoke();
    }
}
