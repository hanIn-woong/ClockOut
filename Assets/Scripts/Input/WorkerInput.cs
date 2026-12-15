using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 게임 안(근무 중) 입력: 작업 키 1·2·3, 이동 ←/→, 연타.
// 장치 입력을 읽어서 "어떤 작업 키를 눌렀는지"(WorkKey) 같은 행동으로 바꿔 알린다.
// 키보드인지 게임패드인지는 WorkControls 에셋의 바인딩이 맡고, 이벤트를 받는 쪽(Judge, Worker 등)은 장치를 모른다.
// 판정 같은 게임 규칙은 여기서 처리하지 않고, KeyPressed 이벤트를 받는 쪽(Judge)이 처리한다.
public class WorkerInput : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;

    // 액션 이름(Bolt/Gear/Spring)은 1.x에서 키가 곧 부품 종류였을 때의 이름이다.
    // 2.0에서는 각각 작업 키 1·2·3일 뿐이라, 에셋 참조가 깨지지 않도록 이름은 그대로 둔다.
    [Header("입력 액션 (WorkControls 에셋에서 연결)")]
    [SerializeField] private InputActionReference boltAction;    // 작업 키 1: A / 패드 X
    [SerializeField] private InputActionReference gearAction;    // 작업 키 2: S / 패드 Y
    [SerializeField] private InputActionReference springAction;  // 작업 키 3: D / 패드 B

    [Header("이동 액션 (←/→, 패드 십자키·왼쪽 스틱)")]
    [SerializeField] private InputActionReference moveLeftAction;
    [SerializeField] private InputActionReference moveRightAction;

    [Header("연타 액션 (Space / 패드 A, 방해 이벤트 해제용)")]
    [SerializeField] private InputActionReference mashAction;

    // 작업 키가 눌린 순간 한 번 발생한다.
    public event Action<WorkKey> KeyPressed;

    // 이동 키가 눌린 순간 한 번 발생한다. 인자는 방향: -1(왼쪽), +1(오른쪽).
    public event Action<int> MoveRequested;

    // 연타 키(Space / 패드 A)가 눌린 순간 한 번 발생한다. 방해 이벤트 해제에만 쓴다.
    public event Action MashPressed;

    // 연타 키(Space / 패드 A)를 지금 누르고 있는가. 벨트 수리 꾹 누르기에 쓴다. 새 액션은 만들지 않는다.
    public bool IsMashHeld => mashAction.action.IsPressed();

    // 부품 위에 보여 줄 작업 키 이름. 지금 쓰는 장치에 맞춰 바뀐다 (키보드 A·S·D, Xbox 패드 X·Y·B).
    // 부품은 생성될 때 WorkerInput을 연결받지 않으므로 static으로 둔다. 순서는 WorkKey와 같다.
    private static readonly string[] labels = { "A", "S", "D" };

    // 작업 키 이름이 바뀔 때(키보드 ↔ 패드) 한 번 발생한다. 부품이 구독해서 글자를 다시 그린다.
    public static event Action LabelsChanged;

    public static string GetLabel(WorkKey key) => labels[(int)key];

    // 지금 패드를 쓰는 중인가. 부품 위 입력 완료 표시 방식이 장치마다 다르다.
    public static bool IsPad => InputDeviceWatcher.CurrentScheme == InputDeviceWatcher.GamepadScheme;

    // 연타 키 이름 (키보드 SPACE, 패드 초록 A). 보여 줄 때는 GetMashLabel로 바꾼다.
    private static string mashLabel = "SPACE";

    // 연타 키 이름 (키보드 Space, 패드 Xbox 초록 A / PS 파랑 ×). 키 안내 글자(KeyGuideText)와 방해 알림이 같이 쓴다.
    // 키보드는 "Space"로 쓴다. 대문자 "SPACE"는 옆의 A S D와 섞여 읽기 어렵다. 패드는 색 태그가 든 버튼 이름 그대로 쓴다.
    public static string GetMashLabel()
    {
        if (IsPad || mashLabel.Length < 2) return mashLabel;
        return char.ToUpperInvariant(mashLabel[0]) + mashLabel.Substring(1).ToLowerInvariant();
    }

    // 방해 이벤트를 풀려면 무엇을 눌러야 하는지 화면에 보여 줄 글자.
    // 키보드는 "← →", 패드는 "(←→)"처럼 패드 버튼은 괄호로 구분한다.
    public static string GetReleaseHint(InterruptionData.ReleaseInput input)
    {
        if (input == InterruptionData.ReleaseInput.AlternateArrows) return IsPad ? "(←→)" : "← →";
        return GetMashLabel();
    }

    // 근무 중일 때만 근무 입력 액션을 켠다. 게임 상태가 바뀔 때마다 켜고 끈다.
    // 왜: 패드 A는 근무 입력(연타)이면서 메뉴 입력(확인)이기도 하다. 메뉴에서 누른 A가
    // 근무 입력으로 새어 들어가지 않도록, 근무 중이 아닐 때는 입력 자체를 꺼 둔다.
    private void OnEnable()
    {
        gameRoot.StateChanged += OnStateChanged;
        gameRoot.PausedChanged += OnPausedChanged;
        InputDeviceWatcher.SchemeChanged += RefreshLabels;

        UpdateEnabled();
        RefreshLabels();
    }

    private void OnDisable()
    {
        gameRoot.StateChanged -= OnStateChanged;
        gameRoot.PausedChanged -= OnPausedChanged;
        InputDeviceWatcher.SchemeChanged -= RefreshLabels;

        SetActionsEnabled(false);
    }

    private void OnStateChanged(GameRoot.GameState state) => UpdateEnabled();
    private void OnPausedChanged(bool paused) => UpdateEnabled();

    // 근무 중(Playing이고 일시정지가 아님)이면 켜고, 아니면 끈다.
    private void UpdateEnabled()
    {
        SetActionsEnabled(gameRoot.IsPlaying);
    }

    private void SetActionsEnabled(bool enabled)
    {
        if (enabled)
        {
            boltAction.action.Enable();
            gearAction.action.Enable();
            springAction.action.Enable();
            moveLeftAction.action.Enable();
            moveRightAction.action.Enable();
            mashAction.action.Enable();
        }
        else
        {
            boltAction.action.Disable();
            gearAction.action.Disable();
            springAction.action.Disable();
            moveLeftAction.action.Disable();
            moveRightAction.action.Disable();
            mashAction.action.Disable();
        }
    }

    private void Update()
    {
        // 액션을 끄는 것이 주 장치이고, 이 확인은 보조 안전장치다.
        if (!gameRoot.IsPlaying) return;

        if (boltAction.action.WasPressedThisFrame()) KeyPressed?.Invoke(WorkKey.Key1);
        if (gearAction.action.WasPressedThisFrame()) KeyPressed?.Invoke(WorkKey.Key2);
        if (springAction.action.WasPressedThisFrame()) KeyPressed?.Invoke(WorkKey.Key3);

        // WasPressedThisFrame은 누른 프레임에만 true라서, 누르고 있어도 한 칸만 움직인다.
        if (moveLeftAction.action.WasPressedThisFrame()) MoveRequested?.Invoke(-1);
        if (moveRightAction.action.WasPressedThisFrame()) MoveRequested?.Invoke(+1);
        if (mashAction.action.WasPressedThisFrame()) MashPressed?.Invoke();
    }

    // 지금 쓰는 장치에 맞춰 작업 키 이름 3개를 다시 만들고 알린다.
    // 근무 전(시작 화면)에는 이 오브젝트가 꺼져 있어 스스로 갱신하지 못하므로, 키 안내 글자가 직접 부를 수 있게 공개한다.
    public void RefreshLabels()
    {
        labels[(int)WorkKey.Key1] = LabelFor(boltAction.action);
        labels[(int)WorkKey.Key2] = LabelFor(gearAction.action);
        labels[(int)WorkKey.Key3] = LabelFor(springAction.action);
        mashLabel = LabelFor(mashAction.action);
        LabelsChanged?.Invoke();
    }

    // 액션에 연결된 버튼 중에서 지금 쓰는 장치의 버튼을 찾아 화면용 이름을 만든다.
    // 이름을 코드에 직접 적지 않으므로, 에셋에서 바인딩을 바꾸면 표시도 저절로 따라간다.
    public static string LabelFor(InputAction action)
    {
        bool wantGamepad = InputDeviceWatcher.CurrentScheme == InputDeviceWatcher.GamepadScheme;

        // 패드가 여러 개 꽂혀 있으면 마지막으로 쓴 패드(Gamepad.current)의 버튼 이름을 쓴다. 없으면 처음 찾은 것.
        InputControl chosen = null;
        foreach (InputControl control in action.controls)
        {
            if ((control.device is Gamepad) != wantGamepad) continue;
            if (chosen == null) chosen = control;
            if (!wantGamepad || control.device == Gamepad.current) { chosen = control; break; }
        }

        if (chosen != null)
        {
            // 패드는 기종에 맞는 이름을 쓴다 (Xbox: X·Y·B / PlayStation: □·△·○·×).
            // 키보드는 OS 자판 설정에 따라 이름이 한글로 바뀔 수 있어서, 키 이름(a·s·d)을 대문자로 쓴다.
            if (wantGamepad) return PadLabel(PadButtonName(chosen));
            return chosen.name.ToUpperInvariant();
        }

        // 그 장치가 연결되어 있지 않으면 에셋의 바인딩 정보로 이름을 만든다.
        string fallback = action.GetBindingDisplayString(InputBinding.MaskByGroup(InputDeviceWatcher.CurrentScheme));
        return wantGamepad ? PadLabel(fallback) : fallback;
    }

    // 패드 버튼 이름. 웹(WebGL)에서는 PS 패드도 "표준 매핑" 범용 패드로 들어와 버튼 이름이 Xbox식(A·B·X·Y)이다.
    // 브라우저가 주는 패드 id(description.product)에 Sony 표시가 있으면 버튼 위치로 PS 이름을 만든다.
    private static string PadButtonName(InputControl control)
    {
        string name = control.shortDisplayName ?? control.displayName;
        if (!IsPlayStationPad(control.device)) return name;

        switch (control.name)
        {
            case "buttonWest": return "Square";
            case "buttonNorth": return "Triangle";
            case "buttonEast": return "Circle";
            case "buttonSouth": return "Cross";
            case "start": return "Options";
            default: return name;
        }
    }

    // shortcut: 패드 id 문자열에 Sony 제조사 코드(054c)나 기종 이름이 있는지만 본다. 새 기종이 다른 id를 쓰면 여기에 추가한다.
    private static bool IsPlayStationPad(InputDevice device)
    {
        var d = device.description;
        string id = ((d.product ?? "") + " " + (d.manufacturer ?? "")).ToLowerInvariant();
        return id.Contains("054c") || id.Contains("dualshock") || id.Contains("dualsense") || id.Contains("playstation");
    }

    // 패드 버튼은 기종 버튼 색으로 칠해 보여 준다.
    //   Xbox: X 파랑, Y 노랑, B 빨강, A 초록 / PlayStation: □ 분홍, △ 초록, ○ 빨강, ✕ 파랑
    // 키보드 글자 "A"와 헷갈리지 않게 하려는 것이다. 괄호보다 색이 한눈에 구분된다.
    // PS 버튼은 기호로 보여 준다. 폰트(Galmuri11)에 □ △ ○는 있지만 ✕는 없어서, 모양이 비슷하고 Xbox의 X와 문자가 다른 ×(곱셈 기호)를 쓴다.
    // 색을 모르는 버튼이면 괄호로 감싸 구분한다. 폰트에 [ ]는 없고 ( )는 있다.
    private static string PadLabel(string name)
    {
        switch (name)
        {
            case "X": return $"<color=#4FA3FF>{name}</color>";
            case "Y": return $"<color=#FFD23F>{name}</color>";
            case "B": return $"<color=#FF5A4F>{name}</color>";
            case "A": return $"<color=#5ED16A>{name}</color>";
            case "Square": return "<color=#F28BC8>□</color>";   // □
            case "Triangle": return "<color=#4FD2A0>△</color>"; // △
            case "Circle": return "<color=#FF5A4F>○</color>";   // ○
            case "Cross": return "<color=#4FA3FF>×</color>";    // ×
            default: return $"({name})";
        }
    }
}
