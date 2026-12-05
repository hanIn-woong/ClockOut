# 저장 DTO와 최적화 측정 스펙

- 버전: 1.0 (2026-12-05)
- 기준 자료: 13주차 「DTO 저장·로드와 게임 진행 기록」(아레나05 v1.2.0), 14주차 「프로파일링, 최적화와 기말 제출」(아레나06 v1.7.1)
- 기준 문서: `docs/PRD.md` 2.11, 2.12
- 선행 작업: `main` 최신 (2026-12-05 기준)
- 목적
  1. 게임을 껐다 켜도 **난이도 선택, 최고 기록, 주간 진행(요일)**이 남게 한다.
  2. 이때 실행 상태(static 클래스)와 저장 형식(DTO)을 나누고, 불러온 값을 검사한 뒤에만 게임에 반영한다(13주차 자료 1부).
  3. 최적화는 **먼저 측정**한다. 측정 결과로 적용 범위를 정하고, 같은 조건으로 다시 측정해 비교한다(14주차 자료). 이 스펙의 PERF 항목은 측정과 후보 정리까지만 다룬다.
- 진행 규칙: `CLAUDE.md`의 Git·DevLog 규칙을 따른다. 항목 하나 = 브랜치 하나. 순서는 SAVE-1 → SAVE-2 → PERF-0.
- 구현 담당(Claude Code)에게:
  - 코드를 쓰기 전에 항목별 "가정"과 "수정 파일"을 다시 알리고 승인을 받는다.
  - 씬 변경(SAVE-2의 시작 화면 UI)은 승인을 받은 뒤 에디터에서 한다.
  - 코드는 학생이 설명할 수 있어야 한다. 주석은 "무엇을 왜" 중심으로 짧게, 기존 파일의 말투를 따른다.
  - 이 프로젝트는 **Enter Play Mode Options가 켜져 있고 도메인 리로드를 끈 상태**다(`EditorSettings.asset`). static 값이 Play Mode를 다시 들어가도 남으므로, 저장 시스템의 static 상태는 `[RuntimeInitializeOnLoadMethod]`로 매번 초기화한다.

---

## 0. 요약

| 순서 | ID | 내용 | 예상 | 브랜치 |
|---|---|---|---|---|
| 1 | SAVE-1 | 저장 DTO와 저장 파일 도입. 난이도·최고 기록을 파일로 옮김 (PlayerPrefs 기록은 한 번 가져옴) | 1.5~2시간 | `feature/save-data` |
| 2 | SAVE-2 | 주간 진행 이어하기. 퇴근 성공 때 저장, 시작 화면에서 이어하기·새 주 | 2~3시간 | `feature/week-resume` |
| 3 | PERF-0 | 측정 준비(생성 수 카운터)와 기준 측정, 결과 기록 | 1~1.5시간 | `chore/perf-baseline` |

- SAVE-1이 저장 틀(DTO, 읽기·검사·쓰기)을 만들고, SAVE-2는 그 틀에 주간 진행 칸만 더한다.
- PERF-0은 SAVE-2 뒤에 한다. 금요일 시작 저장 파일을 만들어 측정 조건을 맞출 때 SAVE-2가 필요하다(PERF-0 2단계).

---

## 1. 저장 범위 결정 (13주차 자료 5쪽 기준)

"어디서부터 다시 시작하는가"를 먼저 정했다: **퇴근에 성공한 마지막 요일의 다음 날 아침(출근 화면)**부터 다시 시작한다. 그 지점을 복원하는 데 필요한 값만 저장한다.

| 분류 | 값 | 저장 여부와 이유 |
|---|---|---|
| 남겨야 할 값 | 마지막으로 고른 난이도 | 저장 |
| 〃 | 난이도별 최고 주간 점수 3개 | 저장 |
| 〃 | 이번 주 요일별 점수, 주간 실수·선반 처리·폐기 누계, 이번 주 난이도 | 저장 |
| 다시 계산할 값 | 현재 요일(`DayIndex`) | **저장하지 않음**. 요일별 점수 개수와 항상 같다 (`CompleteDay`가 둘을 함께 늘린다) |
| 〃 | 주간 합계(`CarriedScore`) | **저장하지 않음**. 요일별 점수의 합이다 |
| 〃 | 요일 데이터(시작 시점, 공지, 콘텐츠 빈도) | 저장하지 않음. `WeekData` 에셋에 이미 있다 |
| 실행 중에만 필요한 값 | 벨트 위 부품, 더미·호퍼, 목숨, 콤보, 실수 칸, 이벤트, 근무 시계, 그날 점수 | 저장하지 않음. 하루 도중에 끄면 **그날 처음부터** 다시 한다 (라인 정지와 같은 규칙, PRD 2.12) |

- 저장하지 않는 값을 두 개(`DayIndex`, `CarriedScore`) 일부러 뺐다. 파일에 같은 정보가 두 번 있으면 둘이 어긋나는 경우를 검사해야 하는데, 처음부터 한 번만 두면 그런 경우가 생기지 않는다.
- 난이도는 enum의 숫자가 아니라 **이름 문자열**("Easy", "Normal", "Hard")로 저장한다. 나중에 enum 순서가 바뀌어도 기존 파일의 뜻이 바뀌지 않는다.

---

## SAVE-1 저장 DTO와 저장 파일 (설정·기록)

### 구조

```
실행 상태                     저장 DTO                  파일
GameSettings.Level      ┐
HighScore (난이도별 3개) ├→ Capture → ClockOutSaveData → JSON → clockout_save.json
WeekProgress (SAVE-2)   ┘                                  │
          ↑                                                │
          └──────── TryApply(검사 통과분만) ← DTO ← JSON ←──┘
```

### 새 파일
- `Assets/Scripts/Save/ClockOutSaveData.cs`: 저장 DTO. 로직 없이 값만 담는다.

```csharp
[Serializable]
public class ClockOutSaveData
{
    public int version = 1;
    public SettingsSave settings = new SettingsSave();
    public RecordsSave records = new RecordsSave();
    public WeekSave week = new WeekSave();   // SAVE-2에서 채운다. SAVE-1에서는 빈 칸으로 둔다
}

[Serializable] public class SettingsSave { public string difficulty = "Normal"; }

[Serializable] public class RecordsSave
{
    public int bestEasy;
    public int bestNormal;
    public int bestHard;
}

[Serializable] public class WeekSave
{
    public string difficulty = "Normal";
    public int[] dayScores = new int[0];  // 퇴근에 성공한 요일들의 점수. 길이 = 다음에 근무할 요일
    public int mistakeTotal;
    public int clearedTotal;
    public int droppedTotal;
}
```

  - `JsonUtility`를 쓴다(추가 패키지 없음). `JsonUtility`는 Dictionary를 저장하지 못하므로 최고 기록은 필드 3개로 둔다.

- `Assets/Scripts/Save/SaveSystem.cs`: static 클래스. 변환과 파일 입출력만 맡는다.

| 메서드 | 하는 일 |
|---|---|
| `Load()` | 게임 시작 때 한 번 (`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]`). 파일 읽기 → 역직렬화 → `TryApply`. 파일이 없으면 PlayerPrefs 기록을 가져온다(아래). |
| `Save()` | `Capture()` → `JsonUtility.ToJson(dto, true)` → 파일 쓰기. |
| `Capture()` | 실행 상태에서 DTO를 만든다. 실행 상태를 바꾸지 않는다. |
| `TryApply(dto)` | 칸(section)별로 검사하고, 통과한 칸만 실행 상태에 반영한다. 결과(반영한 칸, 버린 칸과 이유)를 `Debug.Log`로 남긴다. |

### 파일
- 위치: `Application.persistentDataPath/clockout_save.json`. Windows 빌드에서는 `%USERPROFILE%\AppData\LocalLow\Han\Clock Out!\clockout_save.json` (회사명·제품명은 ProjectSettings 값).
- **안전하게 쓰기**: `clockout_save.json.tmp`에 먼저 쓴 뒤 원래 파일과 바꾼다(`File.Replace`, 원래 파일이 없으면 `File.Move`). 쓰는 도중 게임이 꺼져도 이전 저장 파일이 깨지지 않는다.
- 쓰기 실패(권한, 디스크 등)는 `try/catch`로 잡아 `Debug.LogWarning`만 남기고 게임은 계속한다. 저장 실패 때문에 게임이 멈추면 안 된다.

### 읽기와 검사 (13주차 자료 7쪽: 읽기·역직렬화 → 데이터 검증 → 적용)

**1단계: 읽기·역직렬화** (실패하면 파일 전체를 쓰지 않음)

| 경우 | 처리 |
|---|---|
| 파일 없음 | 처음 실행으로 본다. PlayerPrefs 가져오기 후 기본값 |
| 잘못된 JSON (`JsonUtility.FromJson`이 예외) | 파일을 `clockout_save.corrupt.json`으로 복사해 두고 기본값으로 시작. 원인 확인용으로 남긴다 |
| `version`이 1이 아님 | 지원하지 않는 버전. 위와 같이 처리 |

**2단계: 칸별 검사** (한 칸이 틀려도 다른 칸은 살린다. 주간 진행이 깨졌다고 최고 기록까지 잃지 않게 하려는 것)

| 칸 | 통과 조건 | 실패 시 |
|---|---|---|
| settings | `difficulty`가 `Enum.TryParse<DifficultyLevel>`로 읽히고 정의된 값 | NORMAL |
| records | 세 값 모두 0 이상 | 세 값 모두 0 (하나만 고치지 않는다) |
| week (SAVE-2) | 아래 SAVE-2 표 | 새 주(월요일) |

**3단계: 적용**: 검사를 모두 끝낸 뒤에 실행 상태를 바꾼다. 검사 도중에는 `GameSettings`, `HighScore`, `WeekProgress`를 건드리지 않는다.

### PlayerPrefs 기록 가져오기
- 저장 파일이 없을 때만 한 번 한다. `BestWeekScore_Easy/Normal/Hard` 키가 있으면 값을 records에 넣고 바로 `Save()`한다.
- 이후에는 PlayerPrefs를 읽지도 쓰지도 않는다. 키는 지우지 않는다(남아 있어도 쓰이지 않음).

### 수정 파일
- `Gameplay/HighScore.cs`: PlayerPrefs 대신 메모리 값 3개를 둔다. `Best`는 지금 난이도의 값을 돌려준다. `Submit`이 갱신하면 `SaveSystem.Save()`. `SaveSystem`이 쓰는 `GetBest(level)`, `SetAll(e, n, h)`를 추가한다.
- `Gameplay/GameSettings.cs`: 불러온 값을 넣는 `SetLevel(DifficultyLevel)` 추가.
- `UI/StartScreen.cs`: `OnDifficultyButton`에서 `NextLevel()` 뒤에 `SaveSystem.Save()`.
- 주석 갱신: `HighScore.cs` 첫 줄 "PlayerPrefs에 저장" → 저장 파일.

### 테스트
- [ ] 처음 실행(파일 없음): NORMAL, 기록 0으로 시작하고 파일이 만들어지지 않는다(저장할 일이 생길 때 만든다).
- [ ] 기존 PlayerPrefs 기록이 있는 PC: 첫 실행 때 기록이 그대로 보이고 파일이 생긴다.
- [ ] 난이도를 HARD로 바꾸고 종료 → 재실행: HARD로 시작한다.
- [ ] 금요일 퇴근으로 기록 갱신 → 재실행: 난이도별 기록이 유지된다.
- [ ] 파일을 메모장으로 깨뜨림(괄호 삭제): 기본값으로 시작, `.corrupt.json`이 남고, Console에 이유가 나온다.
- [ ] `"difficulty": "VeryHard"`: 난이도만 NORMAL, 기록은 유지.
- [ ] `"bestHard": -5`: 기록 세 개 모두 0, 난이도는 유지.
- [ ] `"version": 2`: 기본값으로 시작.
- [ ] Play Mode를 두 번 연속 들어가도(도메인 리로드 없음) 파일 값으로 다시 읽힌다.

---

## SAVE-2 주간 진행 이어하기

### 규칙 (PRD 2.12 "진행 저장: 하지 않는다"를 바꾼다)

| 항목 | 규칙 |
|---|---|
| 저장 시점 | **퇴근 성공 결과가 확정되는 순간** (`ResultScreen`에서 `week.CompleteDay(...)` 직후). 라인 정지에는 저장하지 않는다(그날 점수를 버리므로 바뀐 것이 없음) |
| 금요일 퇴근 | 최고 기록 제출 뒤 저장한다. 주가 끝났으므로 저장되는 주간 진행은 **빈 칸**(다음 실행은 월요일부터) |
| 하루 도중 종료 | 마지막 퇴근 성공 지점(그날 아침)부터 다시 한다 |
| 주간 진행의 난이도 | 주는 시작한 난이도에 묶인다. 다른 난이도로 START하면 새 주로 시작한다 |
| 시작 화면 | 지금 난이도의 진행이 있으면 START = 이어하기. "새 주" 버튼으로 버릴 수 있다 |

- 상태가 바뀌는 시점(퇴근 성공 → `WeekProgress` 갱신)과 파일에 남는 시점을 구분해 둔다(13주차 자료 11쪽). 이 게임에서는 둘이 같은 프레임에 일어나지만 코드는 따로 호출한다: `CompleteDay` 다음 줄에서 `SaveSystem.Save()`.

### 검사 (week 칸)

| 조건 | 이유 |
|---|---|
| `difficulty`가 정의된 난이도 이름 | 다른 난이도 기록과 섞이지 않게 |
| `dayScores`가 null이 아니고 길이 0~4 | 5 이상이면 이미 끝난 주다. 금요일 퇴근 때 빈 칸으로 저장하므로 정상 파일에는 나오지 않는다 |
| `dayScores`의 각 값 0 이상 | |
| `mistakeTotal`, `clearedTotal`, `droppedTotal` 0 이상 | |

- 하나라도 틀리면 week 칸 전체를 버리고 새 주로 둔다.
- 요일 수 5는 `SaveSystem`에 상수(`DaysPerWeek = 5`)로 두고, `WeekRunner.Awake`에서 `data.days.Length`와 다르면 `Debug.LogError`로 알린다(요일 데이터를 바꿨는데 상수를 안 고친 경우를 잡기 위해).

### 흐름

```
[게임 실행] Load → WeekProgress 복원
[시작 화면] 들어올 때마다 파일에서 주간 진행을 다시 읽는다 (아래 이유)
     │ 지금 난이도 == 주간 진행 난이도 && 진행 있음 → "수요일 출근 · 이번 주 12,340" 표시, START = 이어하기
     │ 진행 없음 또는 난이도 다름 → START = 새 주 (메모리만 초기화, 파일은 첫 퇴근 때 덮어씀)
     └ 새 주 버튼 → 두 번 눌러 확인 → 초기화하고 즉시 Save()
[출근 → 근무 → 퇴근 성공] CompleteDay → Save()
[라인 정지 → RETRY] 저장 없음, 같은 요일
[금요일 퇴근] CompleteDay → HighScore.Submit → Save() (빈 주간 진행)
```

- 시작 화면에서 파일을 다시 읽는 이유: 다른 난이도로 새 주를 시작했다가(메모리만 초기화) TITLE로 돌아와 원래 난이도로 바꾸면, 파일에는 원래 주가 남아 있는데 메모리에는 없다. 시작 화면에서는 항상 파일을 기준으로 삼으면 이 어긋남이 생기지 않는다. 시작 화면에 들어올 때 메모리와 파일이 달라지는 경우는 이것뿐이다(퇴근 성공은 그 자리에서 저장하므로).

### 수정 파일
- `Week/WeekProgress.cs`
  - `public static DifficultyLevel Level { get; private set; }` 추가 (이번 주 난이도).
  - `Reset()`에서 `Level = GameSettings.Level`.
  - `Restore(DifficultyLevel level, int[] dayScores, int mistakes, int cleared, int dropped)` 추가. `DayIndex = dayScores.Length`, `CarriedScore = 합계`로 **다시 계산**한다.
  - `HasProgress` (`DayIndex`가 1~4) 추가.
- `Save/SaveSystem.cs`: week 칸의 `Capture`(주가 끝났으면 빈 칸)·검사·적용, `ReloadWeek()`(시작 화면용, week 칸만 다시 읽음).
- `Core/GameRoot.cs`
  - `Awake`: `if (!retryPending) WeekProgress.Reset();` → `if (!retryPending) SaveSystem.ReloadWeek();`
  - `OnStartButton`: 주간 진행이 없거나 난이도가 다르면 `WeekProgress.Reset()` 후 출근 화면으로.
- `UI/ResultScreen.cs`: 퇴근 성공 분기에서 `CompleteDay` 직후(금요일은 `HighScore.Submit` 직후) `SaveSystem.Save()`.
- `UI/StartScreen.cs`: 진행 표시 글자, 새 주 버튼(두 번 누르기 확인: 첫 번째에 "정말 새 주? 다시 누르기", 3초 지나거나 선택이 다른 버튼으로 가면 되돌림). 난이도를 바꿀 때마다 표시를 갱신한다.
  - 지금 난이도에 진행이 있음: "이어서: 수요일 출근 · 이번 주 12,340", 새 주 버튼 보임
  - 다른 난이도에 진행이 있음: "새 주 시작 (보통 진행은 첫 퇴근 때 지워짐)", 새 주 버튼 숨김
  - 진행 없음: 표시 숨김
- **씬 (승인 후)**: `Main.unity` 시작 화면 패널에 진행 표시 TMP 글자, 새 주 버튼 추가. 도트 폰트·정수배 크기 규칙을 따른다. 패드 이동(Navigation)에 새 버튼을 넣는다. CLAUDE.md 규칙대로 편집 모드 대표 값은 "진행 없음" 상태로 저장한다.
- `docs/PRD.md`: 2.11(PlayerPrefs → 저장 파일), 2.12 표의 "진행 저장" 행을 위 규칙으로 바꾸고 변경 이력에 2.6 항목 추가.

### 테스트
- [ ] 월·화 퇴근 → 종료 → 재실행: 시작 화면에 "수요일 출근"과 월+화 합계, START → 수요일 출근 화면.
- [ ] 수요일 근무 도중 종료 → 재실행: 다시 수요일 아침.
- [ ] 수요일 라인 정지 → 종료 → 재실행: 수요일 아침, 합계는 월+화 그대로.
- [ ] 금요일 퇴근 → 급여명세서에 5일 점수 → 종료 → 재실행: 진행 표시 없음, 월요일부터.
- [ ] 보통 화요일 진행 중 → 난이도 HARD → START → TITLE → 난이도 보통: 보통 진행이 다시 보인다.
- [ ] 위에서 HARD로 월요일 퇴근: 보통 진행이 사라지고 HARD 화요일 진행이 저장된다.
- [ ] 새 주 버튼: 한 번 누르면 확인 문구, 두 번째에 진행 초기화, 재실행해도 월요일.
- [ ] 파일 조작: `dayScores` 길이 6 / 음수 점수 / `mistakeTotal: -1` / `difficulty: "Hard2"` → 주간 진행만 버리고 기록·난이도는 유지.
- [ ] 패드로 시작 화면의 새 주 버튼까지 이동하고 누를 수 있다.
- [ ] **빌드**에서 저장 파일이 위 경로에 생기고 재실행 시 이어진다 (에디터 밖 확인, 14주차 자료 23쪽).

---

## PERF-0 측정 준비와 기준 측정

코드 최적화는 하지 않는다. 측정 도구를 넣고, 기준 값을 기록하고, 후보별로 할지 말지 정한다.

### 1. 측정용 카운터 (코드)
- `Assets/Scripts/Core/PerfCounters.cs`: static 카운터. Play Mode 시작마다 0으로 (`RuntimeInitializeOnLoadMethod`).
  - `PartsCreated` (부품 `Instantiate`), `PartsProcessed` (벨트에서 완료·더미 처리·폐기된 부품 합)
  - `PopupsCreated` (판정 글자 GameObject 생성)
- `Conveyor.Spawn`, `JudgeFeedback.Spawn` 등에서 1씩 올린다.
- 결과 화면이 열릴 때 `Debug.isDebugBuild`(에디터와 Development Build)인 경우에만 `Debug.Log`로 한 줄 출력한다. 정식 빌드 화면에는 아무것도 보이지 않는다.
- 이 값은 14주차 자료 9쪽의 "처치 96, 새로 만든 적 96 vs 24"와 같은 비교에 쓴다. 풀링을 하면 처리한 부품 수는 같고 생성 수만 줄어야 한다.

### 2. 측정 조건 고정
- 대상: **Development Build + Autoconnect Profiler** (Windows). 에디터에서 찾은 것은 빌드에서 다시 확인한다.
- 장면: **HARD 금요일** (방해 이벤트·불량·급한 주문·끼임이 모두 나오고 부품이 가장 많음). SAVE-2의 저장 파일에 `dayScores` 4개를 넣어 바로 금요일로 시작한다. 이 파일을 `docs/perf/friday-hard-save.json`으로 보관해 전후 측정에 같이 쓴다.
- 같은 PC, 같은 해상도(1920×1080 창 모드 또는 전체화면, 둘 중 하나로 고정), VSync 설정 기록.
- 한 번에 **근무 시작부터 120초**를 기록하고, 같은 조건으로 3번 한다.

### 3. 볼 값 (14주차 자료 4~6쪽)

| 도구 | 값 | 기록 방법 |
|---|---|---|
| Profiler · CPU | 프레임 시간 (보통 구간 / 가장 긴 프레임 5개) | 긴 프레임을 골라 Timeline에서 무엇이 길었는지 이름 기록 |
| Profiler · CPU Hierarchy | 긴 프레임의 GC Alloc, `GC.Collect` 유무, `Instantiate`/`Destroy` Time ms·Calls | 상위 5개 항목 |
| Profiler · Memory | GC 할당량 추이 | 대략 값 |
| 결과 화면 로그 | `PartsCreated` / `PartsProcessed` / `PopupsCreated` | 3회 평균 |
| Frame Debugger | Batches 수, 부품·키 글자·테두리가 몇 묶음으로 나뉘는지 | 근무 중 한 프레임 캡처 |
| GPU | GPU 시간 (지원되면) | 데이터가 없으면 "없음"으로 적고 0으로 쓰지 않는다 |

- 결과는 `docs/perf/baseline-2026-12-XX.md`에 표로 남기고, Profiler 화면 캡처를 `docs/perf/`에 둔다. 최종 보고서 "구현과 문제 해결"에 그대로 쓴다.

### 4. 후보와 결정 기준 (측정 후 학생이 확정)

| 후보 | 위치 | 하기로 하는 근거 | 하지 않을 때 보고서 문장 |
|---|---|---|---|
| A. 부품 풀링 | `Conveyor.Spawn/Remove`, `Pile`(호퍼 배출 `Destroy`), `PartEject` | 긴 프레임에 `Instantiate`/`Destroy`/`GC.Collect`가 보임. 안 보여도 생성 수 비교를 보여 주는 대표 사례라 하는 쪽을 권장 | 생성 비용이 프레임 시간에 드러나지 않음 |
| B. 판정 글자 풀링 | `JudgeFeedback.Spawn` (판정마다 TMP + `TextShadow` 생성) | 판정이 몰리는 프레임에 TMP 생성·메시 갱신이 김 | 〃 |
| C. 문자열 할당 줄이기 | `Part.RefreshLabel` (키 입력마다 Regex·문자열 보간), `Hud.Update` (시계 글자 매 프레임 갱신), `Conveyor.FillQueue`의 `Debug.Log`, `PickBeatPattern`의 `new List` | 매 프레임 또는 키 입력 프레임에 GC Alloc이 꾸준히 보임 | 할당이 작고 GC가 측정 구간에 일어나지 않음 |
| D. 스프라이트 아틀라스 | 부품·표식·테두리·벨트 그림 | Frame Debugger에서 같은 종류의 그림이 텍스처가 달라 묶음이 나뉨 | Batches가 이미 적음 |
| 해당 없음 | 컬링, GPU 인스턴싱, 정적 배칭 | 고정 카메라 2D라 화면 밖·벽 뒤에 그릴 대상이 없고, 같은 메시를 대량으로 그리는 장면이 아님 | 보고서에 "검토했으나 해당 없음"과 이유를 적는다 |

**A를 하게 되면 꼭 되돌려야 할 값** (14주차 자료 7·8쪽 "초기화가 빠지면 이전 상태가 남는다"). 지금 코드 기준 목록이다.
- 키 순서: 지금은 `Part.Awake`의 `MakeSequence`에서 한 번만 만든다 → 꺼낼 때마다 다시 굴리는 초기화 메서드로 옮긴다.
- `progress`, `State`, `isTargeted`, `keysVisible`, `IsStuck`, 끼임 상태(`baseSprite`)
- 몸체 그림: `MarkPile`·`MarkDiscarded`·`SetJammed`가 `pileSprite`로 바꿈 → 원래 그림으로
- `sortingOrder`: `MarkDiscarded`·`MarkRejected`가 4로 바꿈 → 프리팹 값으로
- 표식: `SetVariant`가 `Destroy`·`new GameObject`로 교체 → 자식 하나를 두고 켜고 끄는 방식으로
- 테두리 꺼짐, 키 글자 숨김(`label` 비활성)
- `PartEject`: `AddComponent`로 붙임 → 반납 때 떼거나, 프리팹에 꺼 둔 채로 넣고 켜는 방식으로
- 위치·이동 중 연출(`StepMotion` 등 부품에 남는 타이머)
- 반납 경로를 한곳으로 모은다: 벨트 퇴장, 호퍼 배출, `PartEject` 끝 모두 같은 `Return` 메서드.
- 확인: 같은 부품이 다시 나왔을 때 이전 키 진행·표식·기울어진 그림이 남아 있지 않은지, 완료가 한 번만 집계되는지(자료 8쪽 "두 번째 발도 피해는 한 번만").

### 수정 파일 (PERF-0)
- 새 파일: `Core/PerfCounters.cs`
- 카운터 1줄 추가: `Belt/Conveyor.cs`, `UI/JudgeFeedback.cs`, 처리 집계 위치(`Judge.cs` 또는 `ResultScreen.cs`의 기존 집계 재사용)
- 문서: `docs/perf/` 폴더, 기준 측정 기록

### 다음 단계
- 측정 결과를 보고 A~D 중 할 것을 정한 뒤 `spec-perf.md`(PERF-1~)를 따로 쓴다. 적용 후에는 2절의 같은 조건(같은 저장 파일, 같은 PC·해상도, 120초 × 3회)으로 다시 측정해 비교표를 만든다.

---

## 보고서용 메모 (14주차 자료 21쪽 항목에 맞춤)
- 저장: "실행 상태(static)와 저장 DTO를 분리", "다시 계산할 수 있는 값(현재 요일, 주간 합계)은 저장하지 않음", "칸별 검사 후 통과한 값만 반영", "임시 파일에 쓴 뒤 교체", "하루 도중 상태는 저장하지 않고 라인 정지 규칙과 맞춤"
- 최적화: 기준 측정 → 후보 선택 이유 → 같은 조건 재측정 → 줄어든 것과 줄지 않은 것을 구분 (예: 생성 수는 줄었지만 프레임 시간은 원래부터 여유)
- 저장 파일 위치와 초기화 방법(파일 삭제)을 "실행 방법"에 적는다.
