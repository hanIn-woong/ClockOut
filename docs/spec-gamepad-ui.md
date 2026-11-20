# 게임패드 메뉴·상태 처리 스펙

- 버전: 1.0 (2026-11-20)
- 기준 문서: `docs/PRD.md` (입력 항목), `docs/roadmap.md` 56~58번, `docs/devlog/2026-11-20.md`
- 선행 작업: 55번 `feature/gamepad-input` (완료). 패드로 근무 중 조작은 이미 된다.
- 목적: 패드 하나로 게임 전체를 끝까지 할 수 있게 한다. 시작 화면 → 출근 → 근무 → 일시정지 → 결과·급여명세서까지 패드만 쓴다.
- 진행 규칙: `CLAUDE.md`의 Git·DevLog 규칙을 따른다. 항목 하나 = 브랜치 하나. 순서는 GP-1 → GP-2 → GP-3.
- 구현 담당(Claude Code)에게:
  - 코드를 쓰기 전에 항목별 "가정"과 "수정 파일"을 다시 알리고 승인을 받는다.
  - 씬(`Main.unity`) 수정은 승인을 받은 뒤 한다. 직접 YAML을 고치기보다 에디터에서 할 일을 순서대로 안내하는 것을 우선한다.
  - 코드는 학생이 설명할 수 있어야 한다. 주석은 "무엇을 왜" 중심으로 짧게, 기존 파일의 말투를 따른다.

---

## 0. 요약

| 순서 | ID | 내용 | 예상 | 브랜치 |
|---|---|---|---|---|
| 1 | GP-1 | 상태에 따라 액션 맵 켜고 끄기 (근무 중에만 Work 맵) | 30분 | `feature/action-map-switch` |
| 2 | GP-2 | 패드로 메뉴 버튼 고르기 (포커스, 선택 표시) | 1~1.5시간 | `feature/gamepad-ui` |
| 3 | GP-3 | 근무 중 패드 연결이 끊기면 자동 일시정지 | 30분 | `feature/gamepad-disconnect` |

- GP-1을 먼저 한다. GP-2에서 패드 A로 메뉴 버튼을 누를 때 같은 A가 근무 입력(연타)으로도 들어가는 문제를 GP-1이 막는다.
- 시간이 모자라면 GP-3을 뺀다. GP-1·GP-2만 있어도 패드로 끝까지 할 수 있다.

### 입력 구조 (55번에서 정한 것, 이 스펙도 지킨다)

```
장치 (키보드 / 게임패드)
   ↓  입력 에셋: WorkControls (Work 맵, Menu 맵), DefaultInputActions (UI 맵, EventSystem이 씀)
입력 리더: WorkerInput(게임 안), MenuInput(게임 밖), InputSystemUIInputModule(메뉴 버튼)
   ↓  행동 이벤트 (장치 정보 없음)
게임 로직·화면: GameRoot, Judge, Worker, 각 Screen 스크립트
```

- 게임 로직과 화면 스크립트는 `Keyboard.current`, `Gamepad.current`를 직접 읽지 않는다.
- "지금 쓰는 장치"가 필요한 곳(표시)은 `InputDeviceWatcher`만 본다.

---

## 1. 현재 상태 (2026-11-20 확인)

| 항목 | 상태 |
|---|---|
| EventSystem | `InputSystemUIInputModule`, 패키지 기본 `DefaultInputActions`의 UI 맵 사용. 이동(Navigate) 패드 십자키·왼쪽 스틱·키보드 방향키·WASD, 누르기(Submit) 패드 A·키보드 Enter, 취소(Cancel) 패드 B·Esc. Deselect On Background Click 켜짐 |
| 처음 선택 버튼 | EventSystem의 First Selected가 비어 있다. **패드로 메뉴를 시작할 방법이 없다** |
| 버튼 12개 | Navigation: Automatic. Transition: Sprite Swap. Highlighted·Pressed 그림은 있음. **Selected Sprite가 비어 있어서 패드로 골라도 표시가 안 보인다** |
| Work 맵 | `WorkerInput.OnEnable`에서 켜서 계속 켜져 있다. 근무 중이 아닐 때는 `Update`에서 `gameRoot.IsPlaying`으로 무시한다 |
| 패드 연결 끊김 | 처리 없음. 근무 중에 끊기면 벨트가 계속 돈다 |

화면별 버튼

| 화면 (스크립트) | 보이는 조건 | 버튼 | 처음 선택할 버튼 |
|---|---|---|---|
| 시작 (`StartScreen`) | Ready | START, 난이도, QUIT | START |
| 출근 (`ClockInScreen`) | ClockIn | CLOCK IN | CLOCK IN |
| 일시정지 (`PauseScreen`) | 근무 중 일시정지 | 계속, 타이틀 | 계속 |
| 결과 카드 (`ResultScreen`의 `resultCard`) | 월~목 퇴근, 라인 정지 | 다시 하기/다음 날, 타이틀, QUIT | 다시 하기/다음 날 |
| 급여명세서 (`Payslip`) | 금요일 퇴근 | 새 주, 타이틀, QUIT (도장을 찍은 뒤 누를 수 있음) | 새 주 |

---

## GP-1 상태에 따라 액션 맵 켜고 끄기

### 왜
- 지금은 메뉴 화면에서도 Work 맵이 켜져 있다. 막는 장치는 `WorkerInput.Update`의 `IsPlaying` 확인뿐이다.
- 패드 A는 Work 맵의 연타(Mash)이면서 Menu 맵의 확인, UI 맵의 누르기이기도 하다. 일시정지 화면에서 A로 "계속"을 누르면, 같은 프레임에 일시정지가 풀리고 `WorkerInput.Update`가 연타를 한 번 셀 수 있다. 방해 이벤트 중이면 해제 횟수가 하나 늘어난다. Update 실행 순서에 따라 생기기도 하고 안 생기기도 하는 버그다.
- 실무에서는 게임 상태가 바뀔 때 액션 맵을 바꿔 끼운다. "근무 중일 때만 근무 입력이 살아 있다"를 코드 구조로 보장하면, 설명하기 쉽고 같은 종류의 버그가 생기지 않는다.

### 변경
- `WorkerInput`
  - `OnEnable`에서 액션을 바로 켜지 않는다. 대신 `gameRoot.StateChanged`와 `gameRoot.PausedChanged`를 구독한다.
  - 새 메서드 `UpdateEnabled()`: `gameRoot.IsPlaying`이면 Work 맵 액션 6개를 켜고, 아니면 끈다. 두 이벤트를 받을 때, 그리고 `OnEnable` 끝에서 한 번 부른다.
  - `OnDisable`에서는 구독을 풀고 액션을 모두 끈다.
  - `Update`의 `if (!gameRoot.IsPlaying) return;`은 안전장치로 남긴다. 주석으로 "맵을 끄는 것이 주 장치, 이것은 보조"라고 적는다.
  - 라벨 갱신(`RefreshLabels`)은 액션이 꺼져 있어도 동작해야 한다. `action.controls`는 맵이 꺼져 있으면 비어 있을 수 있다. 이때는 `LabelFor`의 마지막 줄(`GetBindingDisplayString`)이 쓰이는지 확인한다. 표시가 "Button West" 같은 긴 이름으로 나오면, 액션을 켤 때(`UpdateEnabled`에서 켠 직후)에도 `RefreshLabels()`를 한 번 부른다.
- `MenuInput`: 바꾸지 않는다. Menu 맵은 항상 켜 둔다. 확인·일시정지는 받는 쪽(GameRoot, ClockInScreen)이 상태를 보고 무시한다.

### 가정
- Input System은 프레임 시작에 입력 이벤트를 먼저 처리하고, 그다음 MonoBehaviour의 `Update`를 부른다. 그래서 일시정지 중(맵이 꺼진 상태)에 눌린 A는, 같은 프레임에 맵을 다시 켜도 `WasPressedThisFrame`에 잡히지 않는다. 버튼 액션의 `initialStateCheck`는 false다.
- 액션 맵 전체가 아니라 액션 6개를 켜고 끄는 지금 방식을 유지한다. `InputActionReference`로 연결했기 때문이다.

### 수정 파일
- `Assets/Scripts/Input/WorkerInput.cs`

### 완료 기준
- [ ] 키보드·패드 모두 근무 조작이 이전과 같다.
- [ ] 출근 화면에서 Space / 패드 A로 출근한 순간, 연타가 한 번 들어가지 않는다. 확인용으로 `InterruptionDirector.OnMashPressed`에 임시 `Debug.Log`를 넣었다가 확인 뒤 지운다.
- [ ] 방해 이벤트 중 일시정지 → "계속"을 마우스로 누르거나 Start로 풀었을 때, 해제 횟수가 늘지 않는다.
- [ ] 시작·결과 화면에서 A·S·D / X·Y·B를 눌러도 Console에 판정 로그가 없다.
- [ ] Play를 두 번 연달아 해도(도메인 리로드 꺼짐) 같은 결과다.

### 커밋
`refactor: 근무 중에만 Work 입력 맵을 켜도록 변경`

---

## GP-2 패드로 메뉴 버튼 고르기

### 결정
| 번호 | 결정 | 이유 |
|---|---|---|
| D1 | 버튼 포커스(선택 상태)는 **패드를 쓰는 중일 때만** 둔다. 키보드·마우스는 지금처럼 마우스로 누른다 | 키보드 흐름을 바꾸지 않아 기존 테스트가 그대로 유효하다. 마우스 사용자 화면에 선택 표시가 남지 않는다 |
| D2 | 화면 스크립트 5개를 고치지 않고, 새 컴포넌트 `MenuFocus` 하나를 각 화면 패널에 붙인다 | 화면이 켜지고 꺼지는 것은 이미 `panel.SetActive`로 처리되므로, `OnEnable`만으로 "화면이 열렸다"를 알 수 있다. 같은 코드를 다섯 번 쓰지 않는다 |
| D3 | 선택 표시는 각 버튼의 **Selected Sprite에 Highlighted Sprite와 같은 그림**을 넣는다 | 새 그림 없이 마우스 올림과 같은 모양으로 보인다. 도트 규칙(색·크기 변경 없이 그림 교체)과 맞는다 |
| D4 | 버튼 사이 이동은 Navigation: Automatic을 그대로 쓴다. 이상한 곳으로 가는 버튼만 Explicit으로 바꾼다 | 버튼이 2~3개씩 세로 또는 가로로 놓여 있어 대부분 자동으로 충분하다 |
| D5 | 패드 B(UI 취소)는 이번에 쓰지 않는다 | 일시정지는 Start로 토글할 수 있다. B는 근무 중 작업 키 3이라, 메뉴에서 뜻을 하나 더 주면 헷갈린다 |

### `MenuFocus` 동작 (`Assets/Scripts/UI/MenuFocus.cs`, 새 파일)
- 필드: `[SerializeField] private Selectable defaultButton;` (그 화면에서 처음 선택할 버튼)
- 패드 사용 중인지는 `InputDeviceWatcher.CurrentScheme == InputDeviceWatcher.GamepadScheme`으로 판단한다.
- `Update`에서 매 프레임 확인한다. 패드 사용 중이고, 현재 선택(`EventSystem.current.currentSelectedGameObject`)이 아래 중 하나이면 `defaultButton`을 선택한다.
  - 없음 (화면이 막 열림, 마우스로 빈 곳을 클릭해 선택이 풀림)
  - 꺼져 있음 (다른 화면의 버튼이 남아 있음)
  - 이 화면의 버튼이 아님
- 단, `defaultButton.IsInteractable()`이 false이면 선택하지 않고 기다린다. 급여명세서는 도장을 찍은 뒤에 선택된다.
- `InputDeviceWatcher.SchemeChanged`를 구독한다. 키보드로 바뀌었을 때 현재 선택이 이 화면의 버튼이면 선택을 비운다(`SetSelectedGameObject(null)`). D1 때문이다.
- 이벤트 구독은 `OnEnable`/`OnDisable`에서 하고 푼다.
- "이 화면의 버튼인지"는 `selected.transform.IsChildOf(transform)`로 확인한다.
- `EventSystem.current`가 null이면 아무것도 하지 않는다.

### 붙일 곳 (씬 작업, 승인 필요)
| 오브젝트 | `MenuFocus.defaultButton` |
|---|---|
| `StartScreen`의 `panel` | START |
| `ClockInScreen`의 `panel` | CLOCK IN |
| `PauseScreen`의 `panel` | 계속 |
| `ResultScreen`의 `resultCard` | 다시 하기/다음 날 (`retryButton`) |
| `Payslip`이 켜고 끄는 루트 오브젝트 | 새 주 (`newWeekButton`) |

- 결과 화면은 `panel`이 아니라 `resultCard`와 급여명세서 루트에 각각 붙인다. 둘 중 하나만 켜지므로, 화면마다 처음 선택할 버튼이 다르다.
- 급여명세서 루트는 `Payslip.Show()`/`Hide()`가 켜고 끄는 오브젝트로 확인해서 정한다. `Show`가 `SetActive`를 쓰지 않으면, `MenuFocus`가 계속 켜져 있어도 동작에 문제가 없는지 확인한다(버튼이 interactable일 때만 선택하므로).
- 버튼 12개 모두 Selected Sprite = Highlighted Sprite.

### 같은 버튼이 두 번 눌리는지 확인할 곳
- **출근 화면**: 패드 A는 Menu 맵의 확인(→ `ClockInScreen.OnConfirmPressed`)이면서, CLOCK IN이 선택되어 있으면 UI 누르기이기도 하다. 그래서 `GameRoot.OnClockInButton`이 같은 프레임에 두 번 불린다. 두 번째 호출은 상태가 이미 Playing이라 무시되므로, 코드는 고치지 않고 테스트로 확인만 한다.
- **시작 화면 난이도 버튼**: A 한 번에 난이도가 한 칸만 바뀌어야 한다.
- **일시정지 → 계속**: GP-1이 끝났으면 연타가 들어가지 않는다.

### 가정
- `InputSystemUIInputModule`의 UI 액션은 패드 십자키·왼쪽 스틱·A를 이미 지원하므로 에셋은 바꾸지 않는다.
- UI 액션도 `InputSystem.onActionChange`로 알려진다. 그래서 메뉴에서 패드 십자키를 처음 누르는 순간 `InputDeviceWatcher`가 Gamepad로 바뀌고, 그 프레임 뒤에 `MenuFocus`가 기본 버튼을 선택한다. 첫 입력은 "선택 표시를 켜는" 데 쓰이고, 버튼이 바로 이동하지 않는다. 이는 일반적인 동작으로 본다.
- 일시정지 중(`timeScale = 0`)에도 UI 이동은 동작한다. 입력 모듈은 실제 시간을 쓴다.

### 수정 파일
- `Assets/Scripts/UI/MenuFocus.cs` (새 파일)
- `Assets/Scenes/Main.unity` (컴포넌트 5개, 버튼 12개 Selected Sprite)

### 완료 기준
- [ ] 패드만으로: 시작 화면에서 난이도 변경 → START → 출근(A) → 근무 → Start로 일시정지 → 계속 → 퇴근 → 다음 날 → … → 금요일 급여명세서 → 새 주 / 타이틀.
- [ ] 각 화면이 열리면 표의 "처음 선택할 버튼"이 선택 표시와 함께 선택되어 있다 (패드 사용 중일 때).
- [ ] 급여명세서에서는 도장을 찍기 전에는 아무것도 선택되지 않고, 찍은 뒤 "새 주"가 선택된다.
- [ ] 마우스로 빈 곳을 클릭해 선택이 풀린 뒤 패드를 누르면 기본 버튼이 다시 선택된다.
- [ ] 키보드·마우스만 쓸 때는 선택 표시가 보이지 않고, 이전과 똑같이 동작한다 (Space 출근, Esc 일시정지).
- [ ] 패드 → 키보드로 바꾸면 선택 표시가 사라진다.
- [ ] A 한 번에 버튼이 한 번만 동작한다 (출근, 난이도, 계속).

### 커밋
- `feat: 패드 메뉴 포커스 MenuFocus 추가`
- `feat: 메뉴 화면에 MenuFocus 연결과 선택 표시 그림 지정` (씬)

---

## GP-3 근무 중 패드 연결이 끊기면 자동 일시정지

### 왜
- 근무 중 패드가 빠지거나 배터리가 다 되면 플레이어는 조작할 수 없는데 벨트는 계속 돈다.
- 콘솔 게임은 "조작 중인 컨트롤러가 끊기면 일시정지"를 출시 요구사항으로 둔다. 이미 있는 "창 포커스를 잃으면 일시정지"(`GameRoot.OnApplicationFocus`)와 같은 성격이다.

### 변경
- `InputDeviceWatcher`
  - 새 이벤트 `public static event Action ActiveDeviceLost;` "지금 쓰던 장치를 잃었다"는 뜻이다. 장치 종류는 알리지 않는다.
  - `InputSystem.onDeviceChange`를 구독한다. **구독은 기존 `Subscribe()`(AfterSceneLoad) 안에서 한다.** 55번에서 겪은 문제(도메인 리로드가 꺼져 있으면 이른 구독이 지워짐)를 피하기 위해서다. `-=` 후 `+=`로 두 번 구독되지 않게 한다.
  - `InputDeviceChange.Removed`이고, 그 장치가 `Gamepad`이고, `CurrentScheme`이 Gamepad이면 `ActiveDeviceLost`를 알린다. 그다음 `CurrentScheme`을 Keyboard로 바꾸고 `SchemeChanged`를 알린다. 이렇게 해야 부품 글자가 A S D로 돌아가고, 메뉴 포커스도 정리된다.
  - `ResetState()`(SubsystemRegistration)에서 `ActiveDeviceLost = null`도 한다.
- `GameRoot`
  - `OnEnable`/`OnDisable`에서 `InputDeviceWatcher.ActiveDeviceLost`를 구독하고 푼다(static 이벤트라 꼭 풀어야 한다. 씬을 다시 불러오면 GameRoot가 새로 생기기 때문이다).
  - 받으면 `State == Playing && !IsPaused`일 때만 `TogglePause()`. `OnApplicationFocus`와 같은 조건이다.
- `PauseScreen` (선택, 시간이 남을 때): 끊김으로 멈췄을 때 "컨트롤러 연결이 끊겼습니다" 한 줄을 보여 준다. 이걸 하려면 GameRoot가 일시정지 이유를 알려야 해서 범위가 커진다. 이번에는 빼고 `docs/future-ideas.md`에 적는 것을 기본으로 한다.

### 가정
- Xbox 패드를 USB에서 뽑거나 무선 연결이 끊기면 `Removed`가 온다. 다시 연결하면 `Added` 또는 `Reconnected`가 오는데, 이때는 아무것도 하지 않는다. 플레이어가 Start나 "계속"으로 직접 다시 시작한다.
- 패드를 하나만 쓴다. 두 개가 연결된 상태에서 하나가 빠지는 경우도 일시정지로 처리해도 된다(단순하게 간다).

### 수정 파일
- `Assets/Scripts/Input/InputDeviceWatcher.cs`
- `Assets/Scripts/Core/GameRoot.cs`

### 완료 기준
- [ ] 패드로 근무 중 USB를 뽑으면 바로 일시정지 화면이 뜨고 벨트가 멈춘다.
- [ ] 다시 꽂고 Start 또는 "계속"으로 이어서 할 수 있다.
- [ ] 키보드로 근무 중(패드는 연결만 된 상태) 패드를 뽑으면 일시정지되지 않는다.
- [ ] 시작·결과 화면에서 뽑으면 아무 일도 없다.
- [ ] 일시정지 중에 뽑아도 일시정지가 풀리지 않는다.
- [ ] Play를 두 번 연달아 해도 같은 결과다.

### 커밋
`feat: 근무 중 패드 연결이 끊기면 자동 일시정지`

---

## 끝난 뒤 문서

- `docs/PRD.md` 입력 항목에 "메뉴: 패드 십자키·왼쪽 스틱으로 이동, A로 누르기. 패드 연결이 끊기면 일시정지"를 더한다.
- `docs/playtest-cases.md`에 패드 케이스(위 완료 기준)를 옮겨 적는다.
- `docs/roadmap.md` 56~58번을 `[x]`로 바꾼다.
- 그날 `docs/devlog/`에 기록한다.

## 범위 밖 (이번에 하지 않음)
- 키 다시 정하기(리바인딩) 화면
- 패드 진동
- 버튼 아이콘 그림 (지금은 글자 X·Y·B)
- PlayStation 패드 전용 표시 확인 (코드상으로는 기종 이름이 자동으로 나오지만, 시험할 장치가 없다)
