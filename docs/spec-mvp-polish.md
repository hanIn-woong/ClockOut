# MVP 수정·보완 스펙

- 버전: 1.1 (2026-11-02)
- 변경 이력
  - 1.1: CHG-1(기계·방향 반전), CHG-2(부품 상태), CHG-3(패턴 생성) 추가. POL-3(실수 튕김)은 CHG-2로 통합. 진행 순서 재정리
  - 1.0: 최초 작성 (2026-11-01)
- 기준 문서: `docs/PRD.md` v1.1, `docs/roadmap.md`
- 목적: 11/03 중간점검 전에 MVP의 결함을 고치고, 점검 후에는 플레이 감각을 개선하는 변경을 진행한다.
- 진행 규칙: CLAUDE.md의 Git·DevLog 규칙을 따른다. 항목 하나 = 브랜치 하나.

---

## 0. 요약

| 순서 | ID | 구분 | 내용 | 시점 | 예상 | 브랜치 |
|---|---|---|---|---|---|---|
| 1 | FIX-1 | 수정 | 부품 3종의 모양·색 구분 | **11/03 전 필수** | 15분 | `fix/part-visuals` |
| 2 | FIX-2 | 수정 | RETRY 버튼 중복 연결 제거 | **11/03 전 필수** | 15분 | `fix/retry-binding` |
| 3 | CHK-1 | 확인 | 실제 창 미확인 항목 점검 | **11/03 전 필수** | 20분 | (없음, devlog 기록) |
| 4 | CHG-1 | 변경 | 부품 기계 추가, 이동 방향 반전, 노동자 왼쪽 이동 | 11/03 전 권장 | 1시간 | `feature/machine-layout` |
| 5 | POL-1 | 보완 | 판정 구역 표시 | 11/03 전 권장 | 1시간 | `feature/judge-zone` |
| 6 | POL-2 | 보완 | 시작 화면 목표 문구 | 11/03 전 권장 | 20분 | `feature/goal-text` |
| 7 | CHG-2 | 변경 | 부품 상태(완료·놓침·튕김), 판정 후에도 벨트 이동 | 11/03 후 | 1.5시간 | `feature/part-state` |
| 8 | CHG-3 | 변경 | 패턴 기반 부품 생성 | 11/03 후 | 2~3시간 | `feature/spawn-patterns` |
| 9 | POL-4 | 보완 | 외부 플레이테스트 | CHG-3 후 | 30분 | (없음, 문서 기록) |
| 10 | CLN-1 | 정리 | UI 갱신을 상태 변경 시점으로 | P1 시작 전 | 1시간 | `refactor/ui-refresh` |
| 11 | CLN-2 | 정리 | 빈 `_Project` 폴더 정리 | P1 시작 전 | 5분 | `chore/remove-empty-folders` |

- 11/03 전 작업이 밀리면 FIX-1, FIX-2, CHK-1만 끝내고, CHG-1 이후는 점검에서 "다음 계획"으로 설명한다.
- POL-3(실수 시 부품 튕김)은 CHG-2에 통합했다.
- CHG-1을 POL-1보다 먼저 한다. 판정 구역은 판정 위치를 읽어서 그리므로, 위치가 먼저 확정되어야 한다.

---

## FIX-1 부품 3종의 모양·색 구분

### 현재 상태
- `Part_Gear`, `Part_Spring`은 `Part_Bolt`의 프리팹 변형(Variant)이다.
- 변형에서 바꾼 값은 `type`, `m_Name`, 라벨 `m_text`뿐이며, Sprite Renderer의 `m_Sprite`와 `m_Color`는 바꾸지 않았다.
- 따라서 세 부품이 모두 파란 원으로 보이고 글자(A/S/D)로만 구분될 가능성이 크다. (PRD 2.1과 불일치)

### 변경
| 프리팹 | Sprite | Color (RGB) | 라벨 글자색 |
|---|---|---|---|
| Part_Bolt | Circle (유지) | 파랑 (유지) | 흰색 (유지) |
| Part_Gear | **Square** | **노랑 (1.0, 0.85, 0.2)** | **검정** (노랑 위 가독성) |
| Part_Spring | **Triangle** | **초록 (0.3, 0.75, 0.35)** | 흰색 |

- 변형 프리팹을 열어 Sprite Renderer 값만 바꾼다(override). `type` 값은 건드리지 않는다.
- Triangle은 무게중심이 아래로 보일 수 있으므로, 라벨 위치가 어색하면 라벨의 Local Position y만 조정한다.

### 완료 기준
- [ ] Play 중 세 부품이 모양과 색으로 서로 구분된다.
- [ ] 각 부품의 라벨이 A/S/D로 정확히 읽힌다.
- [ ] 키 판정 결과가 이전과 같다 (Gear는 S, Spring은 D로만 Perfect/Good).

### 커밋
`fix: 부품 변형 프리팹의 모양·색 지정`

---

## FIX-2 RETRY 버튼 중복 연결 제거

### 현재 상태
- 씬의 `RestartButton`(RETRY) On Click에 Inspector 연결 `GameRoot.OnRestartButton`이 남아 있다.
- `GameRoot.Awake`의 `retryButton.onClick.RemoveAllListeners()`는 코드로 추가한 연결만 지우고, Inspector 연결(persistent)은 지우지 못한다.
- 결과: RETRY 클릭 시 `OnRestartButton`과 `OnRetryButton`이 모두 실행되고 씬 로드가 두 번 요청된다. 실행 순서상 우연히 `OnRetryButton`이 나중에 실행되어 정상처럼 보인다.

### 변경
1. 씬: `RestartButton`의 On Click 목록에서 `GameRoot.OnRestartButton` 항목을 삭제한다. (씬 변경, 오브젝트 삭제가 아닌 연결 해제)
2. 코드: `GameRoot.Awake`에서 아래 두 줄(주석 포함)을 삭제한다.
   ```csharp
   // RESTART 버튼은 씬에 Inspector로 연결돼 있었으므로, 그 연결을 지우고 RETRY로 다시 연결한다.
   retryButton.onClick.RemoveAllListeners();
   ```
3. 선택: 씬 오브젝트 이름 `RestartButton` → `RetryButton` (코드 필드명과 맞춤).

### 완료 기준
- [ ] RETRY 버튼의 Inspector On Click 목록이 비어 있다. (연결은 `GameRoot.Awake` 코드에서만)
- [ ] RETRY 클릭 → 씬 재로드 후 시작 화면 없이 바로 근무 시작. Console의 `[GameRoot] State -> Playing` 로그가 한 번만 찍힌다.
- [ ] 결과 화면 TITLE, 일시정지 TITLE → 시작 화면으로 돌아간다.

### 커밋
`fix: RETRY 버튼의 Inspector 중복 연결 제거`

---

## CHK-1 실제 창 미확인 항목 점검

개발 일지(2026-11-01)에 "확인 전 병합"으로 남은 항목이다. 코드 변경 없이 **빌드 실행 파일**로 확인하고 결과를 그날 devlog의 테스트 항목에 적는다. FIX-1, FIX-2 병합 후 새로 빌드해서 진행한다.

- [ ] 판정 글자가 부품 위에 뜨고 약 0.5초 뒤 사라진다 (Perfect/Good/Mistake/Missed 각각).
- [ ] 일시정지 중에는 판정 글자도 멈춘다.
- [ ] 시작 화면에 `BEST` 값이 표시된다.
- [ ] 최고 기록 갱신 시 결과 화면에 `NEW BEST!`가 뜬다.
- [ ] 게임을 껐다 켜도 `BEST`가 유지된다.
- [ ] RETRY / TITLE / QUIT이 의도대로 동작한다 (FIX-2 완료 기준과 함께).

문제가 발견되면 `fix/<이름>` 브랜치로 따로 고친다.

---

## CHG-1 부품 기계 추가, 이동 방향 반전, 노동자 왼쪽 이동

### 목적
부품이 오른쪽 기계에서 나와 왼쪽의 노동자 앞을 지나가게 해서, 화면이 "공장 라인"으로 읽히게 하고 〈모던 타임즈〉의 장면 구성과 맞춘다. (PRD 1.4 배치, 2.1)

### 화면
```
 [화면 밖] ←─── ● ── ■ ── ▲ ──←──[ 기계 ]
            웃                  배출구 x = +6
       노동자·판정 위치 x = -2.5
```
- 생성 위치(+6)에서 판정 위치(-2.5)까지 8.5칸. 지금(-10.5 → 0, 10.5칸)과 거의 같아서 반응 시간과 난이도 체감이 유지된다.

### 현재 상태
- `Conveyor`: 이동이 +x 방향으로 고정 (`new Vector3(dx, 0f, 0f)`), `spawnX = -10.5`, `despawnX = 10.5`, 퇴장 조건 `x > despawnX`.
- `Judge`: 놓침 조건 `SignedDistance(part) > goodRange`(오른쪽으로 지나감), 대상 선택 "x가 가장 큰 부품". 즉 방향이 코드에 고정되어 있다.
- 노동자와 판정 위치: x = 0.

### 변경
1. `Conveyor`
   - 필드 추가: `[SerializeField] private int direction = -1;` (+1 오른쪽, -1 왼쪽), 공개 속성 `public int Direction => direction;`
   - 이동: `dx * direction`
   - 퇴장 조건: 퇴장 위치를 진행 방향으로 지나갔는지로 판단 → `(x - despawnX) * direction > 0`
   - 기본값: `spawnX = 6`, `despawnX = -10.5`
2. `Judge`
   - `SignedDistance` 대신 **진행 거리**를 쓴다: `Progress(part) = (x - judgeX) * conveyor.Direction`
     - 0이면 판정 위치 정중앙, 양수면 판정 위치를 지나간 것, 음수면 아직 오는 중
   - 놓침: `Progress(part) > goodRange`
   - 대상 선택: Good 범위 안(`|Progress| ≤ goodRange`)에서 `Progress`가 가장 큰(진행 방향으로 가장 앞선) 부품
   - Perfect/Good 판정은 `|Progress|`로 계산 (기존 `|d|`와 같음)
   - 기본값: `judgeX = -2.5`
3. 씬
   - `Player` Position x: 0 → **-2.5** (y, z 유지)
   - `PlayArea` 아래에 **Machine** 추가: Square 스프라이트, Position (7.5, -0.3), Scale (3, 3), 진한 회색, **Order in Layer 6** (부품보다 앞에 그려서 부품이 기계 안에서 나오는 것처럼 보이게 함)
   - 선택: Machine 자식으로 배출구를 나타내는 더 어두운 사각형 (벨트 높이, 폭 1)
4. HUD·키 안내·판정 글자가 노동자나 기계와 겹치지 않는지 확인하고, 겹치면 UI 위치만 조정한다.

### 완료 기준
- [ ] 근무 시작 후 부품이 기계 안에서 나와 왼쪽으로 이동한다.
- [ ] 부품 중심이 노동자 정면(x = -2.5)일 때 맞는 키를 누르면 Perfect가 나온다.
- [ ] 처리하지 않은 부품이 노동자를 지나 왼쪽으로 Good 범위를 벗어나면 놓침이 나온다.
- [ ] 범위 안에 부품이 둘 있으면 먼저 들어온(더 왼쪽) 부품이 판정된다.
- [ ] 부품이 왼쪽 화면 밖으로 나가면 사라진다.
- [ ] `Conveyor.direction`을 +1로 바꾸고 `spawnX`/`despawnX`/`judgeX`를 반대로 두면 코드 수정 없이 반대 방향으로도 동작한다. (방향 독립성 확인용, 확인 후 원래 값으로)

### 커밋
- `feat: 벨트 이동 방향을 값으로 분리하고 판정을 방향 독립적으로 변경`
- `feat: 부품 기계 추가, 노동자와 판정 위치를 왼쪽으로 이동`

---

## POL-1 판정 구역 표시

### 목적
지금은 판정 위치를 노동자 몸통으로만 짐작해야 한다. 벨트 위에 판정 범위를 직접 보여 줘서 "어디서 누를지"를 설명 없이 알게 한다. **CHG-1 이후에 진행한다.**

### 화면
```
  ═════════[░░░▓▓▓░░░]═════════   ← 벨트
           |   |   |
       Good  Perfect  Good
```
- Good 구역: 폭 = `goodRange × 2` (기본 1.6), 옅은 색 (흰색, 알파 0.15)
- Perfect 구역: 폭 = `perfectRange × 2` (기본 0.6), 진한 색 (노랑, 알파 0.35)
- 중심 x = `judgeX`(-2.5), 높이 = 부품보다 약간 크게 (기본 1.0), 중심 y = 부품 높이(`Conveyor.partY`)

### 구현
1. `Judge`에 읽기 전용 속성을 추가한다. 값의 원본은 `Judge` 하나로 유지한다.
   ```csharp
   public float JudgeX => judgeX;
   public float PerfectRange => perfectRange;
   public float GoodRange => goodRange;
   ```
2. 새 스크립트 `Assets/Scripts/UI/JudgeZoneView.cs`
   - 필드: `Judge judge`, `SpriteRenderer goodZone`, `SpriteRenderer perfectZone`, `float zoneY`, `float zoneHeight`
   - `Start()`에서 `judge`의 값으로 두 구역의 위치와 크기(localScale x)를 한 번 맞춘다. 매 프레임 갱신하지 않는다.
3. 씬: `PlayArea` 아래에 `JudgeZone`(빈 오브젝트, `JudgeZoneView` 부착)과 자식 `GoodZone`, `PerfectZone`(각 Square 스프라이트)을 만든다.
4. 그리는 순서(Order in Layer)를 PRD 3.3에 맞춘다.

| 대상 | 변경 전 | 변경 후 |
|---|---|---|
| Player | 0 | 0 |
| Belt (+ 윗면) | 1 | 1 |
| GoodZone / PerfectZone | - | **2 / 3** |
| 부품 스프라이트 (Part_Bolt, 변형은 상속) | 2 | **4** |
| 부품 라벨 | 3 | **5** |
| Machine (CHG-1) | 6 | 6 |
| 판정 글자 (`JudgeFeedback.sortingOrder`) | 10 | 10 |

### 완료 기준
- [ ] 근무 중 벨트 위 노동자 정면에 두 겹의 구역이 보이고, 부품이 구역 위로 지나간다.
- [ ] 부품 중심이 진한 구역 안에서 맞는 키를 누르면 Perfect, 옅은 구역 안이면 Good이 나온다.
- [ ] `Judge`의 `perfectRange` / `goodRange` / `judgeX`를 Inspector에서 바꾸고 Play하면 구역 위치와 폭이 따라 바뀐다.
- [ ] 시작 화면에서는 보이지 않는다 (PlayArea와 함께 숨김).

### 커밋
`feat: 벨트 위 판정 구역 표시 추가`

---

## POL-2 시작 화면 목표 문구

### 목적
안내문 평가 기준 "목표와 조작 방법이 분명해야 한다"를 충족한다. 키 안내는 HUD 하단에 있지만, 게임의 목표를 알려 주는 문구가 없다.

### 변경
- 씬: `StartPanel`의 제목(TitleText) 아래에 `GoalText`(Text - TextMeshPro)를 추가한다.
- 문구 (기본 폰트에 한글이 없으므로 영문, 한글 폰트 도입 시 교체):
  ```
  Press the matching key when a part reaches the worker.
  A  Bolt    S  Gear    D  Spring
  Survive the shift until 18:00!
  ```
- 권장 배치: 제목 아래, START 버튼 위. Font Size 36~40, 가운데 정렬, Width 1400.
- 퇴근 시각 표기(18:00)는 PRD 6장 미정 사항이므로 시각이 바뀌면 함께 바꾼다.

### 완료 기준
- [ ] 시작 화면에서 제목, 목표 문구, BEST, START, QUIT이 서로 겹치지 않는다.
- [ ] 1920×1080과 더 작은 창(예: 1280×720)에서 모두 읽힌다.

### 커밋
`feat: 시작 화면에 목표 문구 추가`

---

## CHG-2 부품 상태: 판정 후에도 벨트 이동 (POL-3 통합)

### 목적
처리한 부품이 사라지지 않고 조립된 모습으로 벨트를 타고 떠나게 해서, 공장 라인의 사실감과 "내가 처리한 부품이 줄지어 떠나는" 보상감을 준다. 실수한 부품은 튕겨 나가게 해서 슬랩스틱 느낌을 살린다. (PRD 2.1.1, 2.2)

### 상태 정의 (PRD 2.1.1)
| 상태 | 전환 시점 | 화면 | 벨트 |
|---|---|---|---|
| `Waiting` 대기 | 생성 | 원래 모양 + 키 글자 | 이동, 판정 대상 |
| `Done` 완료 | Perfect·Good | 회색으로 바뀌고 키 글자 숨김 | 이동, 판정 제외 |
| `Missed` 놓침 | 진행 방향으로 Good 범위를 지나감 | 원래 색 × 0.5로 어둡게 | 이동, 판정 제외 |
| `Ejected` 튕김 | 실수 | 튀어 오르며 회전, 투명해지며 사라짐 | **즉시 벨트 목록에서 빠짐** |

### 구현
1. `Part.cs`
   - `public enum PartState { Waiting, Done, Missed, Ejected }` 추가 (Part.cs 또는 PartType.cs)
   - 필드: `[SerializeField] SpriteRenderer body`, `[SerializeField] TMP_Text label` (Part_Bolt 프리팹에서 연결, 변형은 상속), `[SerializeField] Color doneColor = (0.6, 0.6, 0.6)`
   - 속성: `public PartState State { get; private set; }` (기본 Waiting)
   - 메서드: `MarkDone()` → 색 변경·라벨 숨김, `MarkMissed()` → 원래 색 × 0.5, 두 메서드 모두 `Waiting`일 때만 동작
2. `Conveyor.cs`
   - 퇴장 위치를 지난 부품은 상태와 관계없이 `Remove` (지금과 같음)
   - 메서드 추가 `public void Eject(Part part)`: 목록에서만 빼고, `PartEject`를 붙여 튕김을 시작한다. 오브젝트 제거는 `PartEject`가 수명이 끝날 때 한다.
   - 튕김 튜닝 값은 `Conveyor`의 Inspector 필드로 둔다.

| 값 | 기본값 |
|---|---|
| 초기 속도 (x, y) | (2, 6) units/초. x는 `direction`의 반대쪽(기계 쪽)으로 튀도록 `-direction × 2` 권장 |
| 중력 | -20 units/초² |
| 회전 속도 | 720 도/초 |
| 수명 | 0.6초 |

3. 새 스크립트 `Assets/Scripts/Belt/PartEject.cs`
   - `Init(Vector2 velocity, float gravity, float spin, float lifetime)`
   - `Update()`에서 위치·회전 갱신, 수명 비율에 따라 Sprite와 라벨의 알파를 줄이고, 수명이 끝나면 `Destroy`.
   - `Time.deltaTime`을 써서 일시정지(`timeScale = 0`) 중에는 멈춘다.
   - 벨트가 아니라 부품 스스로 움직이는 유일한 경우이므로 주석으로 이유를 남긴다.
4. `Judge.cs`
   - 놓침 검사와 대상 선택 모두 `part.State == PartState.Waiting`인 부품만 본다.
   - 놓침: `conveyor.Remove` 대신 `part.MarkMissed()` 후 `Notify(Missed)`
   - 키 입력: **키 비교를 먼저 하고** 결과에 따라 처리한다 (지금은 비교 전에 `Remove`를 먼저 호출함)
     - 맞는 키 → `part.MarkDone()` 후 `Notify(Perfect 또는 Good)`
     - 틀린 키 → `conveyor.Eject(part)` 후 `Notify(Mistake)`
5. Perfect 반짝임 이펙트는 13주차에 넣는다. 그 전에는 판정 글자(Perfect)로 대신한다. (PRD 2.1.1)

### 완료 기준
- [ ] 맞는 키로 처리한 부품이 회색으로 바뀌고 키 글자가 사라진 채 왼쪽으로 계속 이동해 화면 밖으로 나간다.
- [ ] 처리하지 않은 부품은 놓침 판정 후 어두워진 채 계속 이동한다.
- [ ] 틀린 키를 누르면 부품이 튀어 오르며 회전하다 사라진다.
- [ ] 완료·놓침 부품이 판정 범위에 남아 있어도 다음 부품의 판정에 끼어들지 않는다.
- [ ] 튕겨 나간 부품은 놓침으로 다시 판정되지 않는다 (결과 화면의 Missed 횟수가 늘지 않음).
- [ ] 일시정지 중 튕기던 부품이 멈추고, 해제하면 이어서 움직인다.
- [ ] 결과 화면의 판정 횟수 4종이 실제 판정과 일치한다.

### 커밋
- `feat: 부품 상태 추가, 판정 후에도 벨트를 타고 이동`
- `feat: 실수 시 부품 튕김 연출 추가`

---

## CHG-3 패턴 기반 부품 생성

### 목적
지금은 난이도가 속도와 간격만 바꿔서 같은 박자를 빠르게 치는 것뿐이라 단조롭다. 부품을 패턴 묶음으로 내보내고 패턴 사이에 쉼을 둬서 리듬과 긴장·이완을 만든다. (PRD 2.6, 2.7)

### 규칙 요약 (상세는 PRD 2.7)
- 패턴 = 부품 4개. 박자 패턴(간격)과 키 순서 패턴(종류)을 각각 골라 조합한다.
- 박자 패턴의 각 숫자는 **그 부품에서 다음 부품까지의 간격(박)**이다. 마지막 숫자 뒤에 패턴 사이 쉼을 더한다.
- 1박 길이 = `Difficulty`의 기본 박자 (1.5초 → 0.7초), 쉼 = 2박 → 0.5박 (단계에 따라 선형)
- 단계에 따라 패턴이 해금된다: 0 기본·무작위 / 1 더블 / 2 엇박 / 3 연타 / 4 키 순서 패턴(반복·순서·번갈아)
- **최소 거리 2.4칸**: 실제 간격(초) = `max(박 × 1박 길이, 2.4 ÷ 현재 속도)`

### 구현
1. 데이터: 새 ScriptableObject `SpawnPatternSet` (`Assets/Scripts/Belt/SpawnPatternSet.cs`)
   - `BeatPattern { string name; float[] gaps; int unlockStep; }` 목록
   - `KeyPatternEntry { KeyPattern type; int unlockStep; }` 목록, `enum KeyPattern { Random, Repeat, Cycle, Alternate }`
   - 에셋: `Assets/Data/SpawnPatterns.asset` (새 폴더), PRD 2.7 표의 값으로 채운다.
2. `Difficulty.cs`
   - `SpawnInterval`을 `BeatLength`로 이름 변경 (의미: 1박 길이). 값 범위는 그대로 (1.5 → 0.7)
   - `RestBeats` 추가: 2 → 0.5 (단계에 따라 선형), Inspector 필드 `maxRestBeats`, `minRestBeats`
   - `Step`은 그대로 두고 패턴 해금에 사용
3. `Conveyor.cs`
   - 생성 대기열: `(PartType type, float gapBeats)` 목록. 비면 새 패턴을 만든다.
     - 해금된(`unlockStep ≤ Step`) 박자 패턴·키 순서 패턴 중 각각 무작위 선택
     - 키 순서에 따라 4개 종류 생성
       - `Random`: 지금의 무작위 + 같은 종류 최대 3연속 규칙 (패턴 경계를 넘어도 연속 수를 이어서 셈)
       - `Repeat`: 한 종류를 4번
       - `Cycle`: 무작위 시작 후 A→S→D 순서로 순환
       - `Alternate`: 서로 다른 두 종류를 번갈아
     - 마지막 부품의 간격에 `RestBeats`를 더한다
   - 타이머: 다음 생성까지 남은 시간(초)을 세고, 생성할 때 다음 간격을 `max(gapBeats × BeatLength, minPartDistance ÷ Speed)`로 정한다.
   - `maxSameInRow`는 `Random` 패턴에만 적용
   - Inspector 필드: `SpawnPatternSet patterns`, `float minPartDistance = 2.4f`
   - [임시 확인용] 새 패턴을 고를 때 `Debug.Log($"[Pattern] {beat.name} / {keyPattern}")`
4. 근무 시작 직후 첫 부품은 지금처럼 바로 나온다.

### 완료 기준
- [ ] 0단계에서는 기본 박자 패턴과 무작위 키만 나온다.
- [ ] 단계가 오를 때마다 해금 표대로 새 패턴이 섞여 나온다 (Console의 `[Pattern]` 로그로 확인).
- [ ] 패턴이 끝나면 쉼이 있고, 단계가 오를수록 쉼이 짧아진다.
- [ ] 어떤 단계에서도 연속한 두 부품 사이 거리가 2.4칸보다 가깝지 않다. (확인용: 생성 시 직전 부품과의 거리를 계산해 2.4 미만이면 경고 로그)
- [ ] `SpawnPatterns.asset`에서 패턴 값을 바꾸면 코드 수정 없이 반영된다.
- [ ] 3분 근무 동안 "같은 박자만 반복된다"는 느낌이 없다 (POL-4에서 확인).

### 커밋
- `feat: 부품 생성 패턴 데이터(SpawnPatternSet) 추가`
- `feat: 패턴 기반 부품 생성과 최소 간격 적용`

---

## POL-4 외부 플레이테스트

### 목적
PRD 7.1 "처음 하는 사람이 설명 없이 3분 안에 규칙을 이해한다"를 본인이 아닌 사람으로 확인한다. CHG-3 이후에 진행해서 패턴의 체감도 함께 확인한다. 11/03 전에 할 수 있으면 한 번 먼저 해 두고, CHG-3 후에 다시 한다.

### 방법
- 대상: 2명 이상, 이 게임을 처음 보는 사람
- 빌드 실행 파일을 켜 주고 **아무 설명도 하지 않는다.** 질문하면 "해 보시면 돼요"라고만 답한다.
- 관찰하고 기록할 것
  1. START를 누르기까지 망설였는지
  2. 첫 키를 누르기까지 걸린 시간, 처음 누른 키가 맞았는지
  3. 결과 (퇴근 성공 / 라인 정지, 점수)
  4. 막히거나 헷갈려 한 지점
- 끝난 뒤 질문
  1. 이 게임의 목표가 뭐라고 생각했나요?
  2. 어떤 키를 언제 눌러야 하는지 언제 알게 됐나요?
  3. 가장 헷갈렸던 점은?
  4. 지루하거나 너무 몰아친다고 느낀 구간이 있었나요?
  5. 한 판 더 하고 싶은가요? 이유는?

### 기록
`docs/playtest/YYYY-MM-DD.md`에 참가자별로 위 항목을 적고, 끝에 "수정할 것" 목록을 정리한다. 최종 보고서의 "검증" 근거로 쓴다.

### 완료 기준
- [ ] 2명 이상의 기록이 있다.
- [ ] 발견한 문제가 "수정할 것" 목록으로 정리되어 있다.

---

## CLN-1 UI 갱신을 상태 변경 시점으로 (P1 시작 전)

### 현재 상태
CLAUDE.md 원칙("UI는 값이 바뀔 때만 갱신")과 달리 다음이 매 프레임 실행된다. 현재 성능 문제는 없다.
- `ResultScreen.Update`: 결과 화면 동안 텍스트를 매 프레임 다시 씀
- `StartScreen.Update`: 시작 화면 동안 BEST 텍스트를 매 프레임 다시 씀
- `Hud.Update`: `hudPanel.SetActive`를 매 프레임 호출

### 변경
1. `GameRoot`에 상태 변경 이벤트 추가: `public event Action<GameState> StateChanged;` → `SetState`의 마지막에서 호출
2. `ResultScreen`, `StartScreen`, `Hud`는 `StateChanged`를 구독해 상태가 바뀔 때 한 번만 갱신한다.
3. 매 프레임 갱신은 **근무 시계 텍스트**와 **단계 알림 타이머**만 남긴다 (값이 매 프레임 바뀌므로 허용).
4. `ResultScreen`의 `recorded` 플래그는 결과 상태 진입 시 한 번 처리되므로 필요 없어진다.

### 완료 기준
- [ ] 위 세 스크립트의 `Update`에 텍스트 대입이나 `SetActive` 호출이 없다 (시계·알림 제외).
- [ ] 시작 → 근무 → 결과 → RETRY/TITLE 흐름의 화면 표시가 이전과 같다.
- [ ] 최고 기록 저장이 결과 화면 진입 시 한 번만 일어난다.

### 커밋
`refactor: UI를 상태 변경 이벤트로 갱신`

---

## CLN-2 빈 `_Project` 폴더 정리 (P1 시작 전, 삭제 승인 필요)

- `Assets/_Project/` 아래 Art, Audio, Prefabs, Scenes, Scripts, Settings는 비어 있고, 실제 구조(`Assets/Scripts`, `Assets/Prefabs` 등)와 겹친다.
- 로드맵 폴더 규칙("빈 폴더는 만들지 않는다")에 따라 `.meta`와 함께 삭제한다. 이미지·사운드를 넣을 때 필요한 폴더(`Assets/Art`, `Assets/Audio`)를 그때 만든다.
- 커밋: `chore: 사용하지 않는 빈 폴더 삭제`

---

## 문서 반영

| 문서 | 반영 내용 | 상태 |
|---|---|---|
| `docs/PRD.md` | v1.1: 배치(1.4), 노동자 오마주(1.2), 이동 방향·부품 상태(2.1, 2.1.1), 판정(2.2), 기본 박자·쉼(2.6), 패턴 생성(2.7), 화면 구성(3.1), 그리는 순서(3.3), 연출 범위(4장), 튜닝 값(5장), 미정 사항(6장), 완료 기준(7.1) | **반영 완료** |
| `docs/roadmap.md` | 14번 이후 행으로 이 문서의 순서 1~11 추가 | 작업 시작 시 |
| `docs/AssetCredits.md` | 부품 스프라이트 출처: Unity 2D 패키지 기본 도형으로 보임 (아트 교체 시 정리). 노동자 오마주 출처(〈모던 타임즈〉) | 아트 교체 시 |
| `docs/devlog/` | 작업한 날짜 파일에 항목별 기록 | 작업마다 |
