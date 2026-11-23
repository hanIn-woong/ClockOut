# Clock Out! 로드맵 (2.0)

- 기준: `docs/PRD.md` 2.0 (6장 우선순위, 9장 완료 기준). 아트는 2.5(도트)를 따른다
- 규칙: 기능 하나 = 브랜치 하나 (`feature/<이름>`). 완료 확인 후 `main`에 병합하고 브랜치 삭제.
- 진행 상태: `[x]` 완료, `[~]` 진행 중, `[ ]` 예정, `[-]` 건너뜀
- 1.x MVP 작업 기록은 맨 아래 부록에 있다.
- **현재 위치 (2026-11-07):** 25~42번 완료(32번은 건너뜀), 43번은 후처리만 완료. 추후 확장안은 `docs/future-ideas.md`. 남은 43~47번은 직접 그린 그림·외부 에셋·사람 플레이테스트가 필요하다. 날짜별 상세는 `docs/devlog/`.
- **2026-11-20:** 게임패드 입력 55번 완료. 액션 맵 전환(56)·패드 메뉴 조작(57)·연결 끊김 일시정지(58)는 `docs/spec-gamepad-ui.md`로 정리했다. 45번 플레이테스트 전에 한다.
- **2026-11-16:** 44번 완료 표시. 45번 플레이테스트 전에 54번(종이 급여명세서)을 먼저 한다.
- **2026-11-16 (2):** 54번 화면 모양을 1930년대 급여 봉투 + 지급 전표로 바꿨다. 그림과 배치는 `docs/art/payslip_notes.md` 개정판.
- **2026-11-10 (3):** 호퍼를 대기 선반 + 폐기 호퍼로 개편(PRD 2.7). 53번 추가. 깔때기 호퍼 그림은 폐기 호퍼로 재활용하고, `worker_reach.png`는 쓰지 않는다.
- **2026-11-10 (2):** 더미를 호퍼 + 목숨 구조로 개편(PRD 2.6). 51·52번 추가. 진행은 43 → 51 → 52 → 44 순서를 권장한다. → 43·51·52번 완료, 남은 순서는 44 → 45 → 46 → 47.
- **2026-11-10:** 아트 방향을 도트로 변경(PRD 2.5). 43번 앞에 도트 교체 작업 48~50번을 추가했다. 33번 종이인형 노동자, 36·37번 파리·사장 그림, 43번 후처리 값은 도트 기준으로 다시 손본다.

## 주차 계획

| 주차 | 단계 | 목표 |
|---|---|---|
| 10 (~11/8) | A 시작 | 문서 반영, 노동자 이동, 부품 키 순서 |
| 11 | A 완료, B | 작업 판정·더미·난이도·점수 → **프로토타입 플레이테스트로 재미 확인**, 노동자 종이인형·핵심 효과음 |
| 12 | C, D 시작 | 방해 이벤트 2종, 주 5일 미정 사항 결정과 요일 구조 |
| 13 | D 완료, E 시작 | 출근 화면·급여명세서, 도트 교체(48~50, 43)·사운드 교체 |
| 14 | E | 외부 플레이테스트, 밸런스, 버그, (여유 시) 난이도 선택 |
| 15 | E 완료 | 최종 빌드, 원본 프로젝트, 최종 보고서 제출 |

- 11주차 프로토타입 플레이테스트에서 재미가 확인되지 않으면 C로 넘어가지 않고 A의 값과 규칙부터 다시 맞춘다.
- 일정이 밀리면 PRD 6장 순서대로 뺀다: P3 → 난이도 선택(42) → 급여명세서(41) → 출근 화면(40).

## 작업 순서

### A. 핵심 루프 2.0 (P0, 임시 도형)

| 순서 | 상태 | 브랜치 | 할 일 (PRD) | 주요 파일 (`Assets/Scripts/`) | 완료 확인 |
|---|---|---|---|---|---|
| 25 | [x] | `docs/prd-2` | PRD 2.0, 로드맵 2.0 커밋. 에셋 규격(PPU 100, pivot 아래 가운데) 메모 (5.3) | `docs/` | 문서 병합 |
| 26 | [x] | `feature/worker-move` | Move 액션(←/→) 추가, 노동자 5곳 이동 0.12초, 이동 중 상태, 구역 경계선 표시 (2.1, 2.2) | `Input/WorkerInput.cs`, `Worker/Worker.cs` (신규), `UI/JudgeZoneView.cs` → 구역 표시로 변경 | 5곳 이동, 양 끝에서 바깥 입력 무시, 누르고 있어도 한 칸만 이동 |
| 27 | [x] | `feature/part-sequence` | 부품 키 순서·진행·상태(대기/작업 중/완료/더미), 종류별 키 개수 데이터, 키 순서 표시 (2.3, 2.5) | `Belt/Part.cs`, `Belt/PartData.cs` (신규, ScriptableObject), 부품 프리팹 | 부품마다 개수에 맞는 키 순서가 위에 표시됨 |
| 28 | [x] | `feature/work-judge` | 작업 구역 판정으로 교체: 대상 선택·고정, 맞는 키/틀린 키, 실수 경직 0.3초, 구역을 벗어나도 진행 유지, 대상 테두리 (2.4) | `Judge/Judge.cs` (재작성), `Worker/Worker.cs` | 2.4 표의 모든 행이 한 번씩 재현됨 |
| 29 | [x] | `feature/pile` | 벨트 끝 더미: 미완료 부품 낙하·쌓기, 더미 위치에서 처리, 5개면 라인 정지, 처리 시 상자로 던지기(`PartEject` 재사용) (2.6) | `Belt/Pile.cs` (신규), `Belt/Conveyor.cs`, `Belt/PartEject.cs`, `Gameplay/Gauge.cs` | 더미 5개에서 Result, 처리하면 하나씩 줄어듦, 완료 부품은 더미에 안 쌓임 |
| 30 | [x] | `feature/difficulty-2` | 난이도 값 교체(속도 1.4~2.4, 간격 2.2~1.0), 단계별 부품 종류 비율, 키 순서 패턴 제거, 몰려옴 패턴, 최소 거리 1.0 (2.9, 2.10) | `Gameplay/Difficulty.cs`, `Belt/Conveyor.cs`, `Belt/SpawnPatternSet.cs`, 패턴 에셋 | 단계별 값 로그, 0단계는 나사만 나옴 |
| 31 | [x] | `feature/score-2` | 점수(키 개수 × 등급), 더미 처리 점수, 콤보 규칙, HUD 더미 칸·조작 안내, 판정 글자(실수·밀림), 결과 화면 항목 (2.7, 4.1) | `Gameplay/ScoreKeeper.cs`, `UI/Hud.cs`, `UI/JudgeFeedback.cs`, `UI/ResultScreen.cs` | 결과 화면 횟수가 실제와 일치 |
| 32 | [-] | (없음, 문서 기록) | **프로토타입 플레이테스트** (본인 + 1명 이상). 2.9 값 조정, PRD 8장 "P0 프로토타입 후" 항목 결정 | `docs/playtest/` | 밀렸다 따라잡는 순간이 생기는지 기록, PRD 값 갱신 |

### B. 손맛 에셋 (게임 플레이에 영향을 주는 것만 먼저)

| 순서 | 상태 | 브랜치 | 할 일 (PRD) | 주요 파일 | 완료 확인 |
|---|---|---|---|---|---|
| 33 | [x] | `feature/worker-doll` | 노동자 종이인형(부위별 스프라이트) + 대기·이동·작업·실수 경직 동작 (5.2) | `Worker/`, 노동자 프리팹, Animator | 동작 시간이 이동 0.12초·경직 0.3초와 맞음 |
| 34 | [x] | `feature/sfx-core` | 키 입력·실수·이동·완료·더미 낙하 효과음 (5.3) | `Core/` 또는 `Audio/` (신규) | 출처를 `AssetCredits.md`에 기록 |

### C. 방해 이벤트 (P1)

| 순서 | 상태 | 브랜치 | 할 일 (PRD) | 주요 파일 | 완료 확인 |
|---|---|---|---|---|---|
| 35 | [x] | `feature/event-system` | 이벤트 공통: 예고 1초 → 묶임 → 해제/4초 자동 해제, 발생 규칙(2단계부터, 20~30초, 겹침 없음), 노동자 묶임 상태, Mash 액션(Space), 일시정지 연동 (3.1, 3.3) | `Events/InterruptionDirector.cs`, `Events/InterruptionData.cs` (신규), `Input/WorkerInput.cs`, `Worker/Worker.cs` | 시험용 이벤트로 흐름 확인, 묶인 동안 벨트는 계속 돎, 해제 입력이 작업 판정을 일으키지 않음 |
| 36 | [x] | `feature/event-fly` | 파리: ←/→ 번갈아 8회로 해제, 파리 그림·날갯짓, 노동자 허우적 동작 (3.2) | `Events/FlyEvent.cs` (신규) | 같은 방향 연타는 횟수에 안 셈 |
| 37 | [x] | `feature/event-boss-screen` | 감시 화면 속 사장: Space 연타 10회로 해제, 벽 화면 켜짐·사장 얼굴, 노동자 굽신 동작 (3.2) | `Events/BossScreenEvent.cs` (신규) | 화면 켜짐·꺼짐 연출, 같은 이벤트 3연속 없음 |

### D. 주 5일 (P2)

| 순서 | 상태 | 브랜치 | 할 일 (PRD) | 주요 파일 | 완료 확인 |
|---|---|---|---|---|---|
| 38 | [x] | `docs/week-rules` | PRD 8장 "P2 착수 전" 항목 결정 후 PRD 갱신 (결정: 2.12) | `docs/PRD.md` | 요일 규칙이 PRD에 기록됨 |
| 39 | [x] | `feature/week` | 요일 데이터(ScriptableObject: 난이도 시작 시점, 공지), 월~금 진행 흐름, 실패 시 그날 재시작, 점수 누적, 주간 합계 최고 기록 (2.12) | `Week/` (신규), `Core/GameRoot.cs`, `Gameplay/HighScore.cs` | 월→금 진행, 실패 규칙이 PRD대로 동작 |
| 40 | [x] | `feature/clock-in` | 출근 화면(요일, 오늘의 공지) | `UI/` | 요일마다 공지가 바뀜 |
| 41 | [x] | `feature/payslip` | 급여명세서 결과 화면 | `UI/` | 표시 항목이 PRD와 일치 |
| 42 | [x] | `feature/difficulty-select` | 난이도 선택 (일정이 밀리면 가장 먼저 뺌) | `UI/StartScreen.cs`, `Week/` | 난이도별 값이 적용됨 |

### E. 마무리

| 순서 | 상태 | 브랜치 | 할 일 (PRD) | 주요 파일 | 완료 확인 |
|---|---|---|---|---|---|
| 48 | [-] | (없음, 시험) | **도트 시험**: 노동자 대기 2 + 작업 2 프레임을 회색으로 그려 실제 화면에 넣어 보고 도트 확정 여부 결정 (PRD 5.5) | 시험용 씬 또는 임시 오브젝트 (병합하지 않음) | 계속 그릴 수 있는지 판단, PRD 8장 갱신 |
| 49 | [x] | `feature/pixel-setup` | Pixel Perfect Camera(PPU 30, 480×270), 스프라이트 임포트 설정, 한글 도트 폰트 TMP 에셋, 공지·결과 문구 한글화 (PRD 1.5, 5.2, 4.1). **완료(2026-11-10): 카메라·폰트·문구 한글화** | 씬(카메라), `Assets/ThirdParty/`, TMP 폰트 에셋 | 월드 좌표 변화 없음, 도트가 뭉개지지 않음, 한글이 네모로 안 나옴. 씬·설정 변경은 승인 후 |
| 50 | [x] | `feature/worker-pixel` | 노동자를 종이인형에서 프레임 애니메이션으로 교체 (대기·이동·작업·실수·묶임 2종·퇴근·정지), 묶임 프레임을 해제 입력마다 넘김 (PRD 5.3, 3.2). **완료(2026-11-10): 대기·이동·작업·실수·파리·사장 묶임 6종 적용. 퇴근·정지 그림은 임포트만 해 두고 결과 화면 연결은 43번에서** | `Worker/`, 노동자 프리팹, Animator | 동작 시간이 이동 0.12초·경직 0.3초와 맞음, 노동자 상태 코드는 그대로 |
| 43 | [x] | `feature/art-pass` | **진행(2026-11-10): 배경·벨트·기계·부품 3종(대기·완료·더미·테두리)·파리·사장 화면·게이지 칸 적용. 2026-11-10 추가: 결과 화면에 노동자 퇴근·정지 그림 연결. 자막 카드 테두리와 판정 글자 크기·필름 그레인 재확인은 46번 다듬기로 넘김** 도트로: 부품 3종(대기·완료·더미용 기울어진 그림), 벨트 프레임, 기계, 배경, 파리·사장 화면, 강조색·회색 5단계 확정, 필름 그레인 재확인, 결과 화면 자막 카드 (PRD 5.1, 5.4, 5.5) | 프리팹, 씬, `Assets/ThirdParty/` | 전체 채도 0 후처리를 쓰지 않음, 강조색이 살아 있음, 픽셀 크기가 섞이지 않음 |
| 51 | [x] | `feature/hopper-art` | 호퍼 구조 그림: 벨트 앞판 타일, 검사 게이트(대기·밀기), 호퍼(본체, 뚜껑 닫힘·열림), 타이머 게이지 바늘 5장, 목숨 플랫캡 아이콘(채움·빈칸) (PRD 2.6, 5.5) | `Assets/Art/Pixel/` | 회색 5단계, 픽셀 크기 일치 |
| 52 | [x] | `feature/hopper` | 더미 → 호퍼 + 목숨 개편: 벨트를 화면 끝까지, 게이트에서 미완료만 호퍼로, 뚜껑 타이머 8초·용량 5·목숨 5·실수 3번 = 목숨 -1, 패널티 칸과 20초 회복 제거, HUD 목숨 표시, 결과·급여명세서 항목 이름 변경 (PRD 2.6) | `Belt/`(더미 → 호퍼), `Gameplay/`(게이지 → 목숨), `UI/Hud.cs`, 프리팹, 씬 | PRD 9.1의 호퍼 항목 통과, 요일 재시작 시 목숨·호퍼 초기화 |
| 53 | [x] | `feature/rack` | 호퍼 → 대기 선반 + 폐기 호퍼 (PRD 2.7): 게이트가 미완료 부품을 선반 맨 위로 옮김(포물선), 작업 대상·떨어지는 부품을 맨 아래로, 선반 바닥 덮개 타이머, 떨어진 부품은 폐기 호퍼 유리창 안에 남김, 노동자 선반 작업 위치 x -6.75, 선반·호퍼 x -7.3, 그리는 순서 4.3. 그림과 배치값은 `docs/art/rack_notes.md` | `Belt/Pile.cs`, `Belt/HopperView.cs`, `Worker/Worker.cs`(위치), 프리팹, 씬 | PRD 9.1의 선반 항목 통과, 완성품이 선반 뒤로 지나감 |
| 44 | [x] | `feature/music` | 배경 음악·효과음 A·B·C 연결, 음악 크레딧 표시 (2026-11-15 DevLog) | `Assets/Audio/`, `Assets/ThirdParty/Audio/`, `Scripts/Audio/` | 라이선스 확인·기록 |
| 54 | [x] | `feature/payslip-paper` | 금요일 결과를 종이 급여명세서로 (PRD 2.13): 1930년대 급여 봉투 + 지급 전표 모양(봉투·전표·장식선 그림 3장), 기본급·성과급·공제·실수령액, 도장 "지급"/"감봉", 주간 폐기 수 집계, "호퍼 처리" → "선반 처리" 문구 정리. 배치·계산·연출은 `docs/art/payslip_notes.md` | `Week/WeekProgress.cs`, `UI/ResultScreen.cs`, 새 `UI/Payslip.cs`, `Editor/PixelArtImporter.cs`, 씬 | PRD 2.13 표와 계산 일치, 월~목·라인 정지 화면은 그대로 |
| 55 | [x] | `feature/gamepad-input` | 게임패드(Xbox) 입력: Control Scheme 2개(Keyboard·Gamepad), 패드 바인딩(작업 X·Y·B, 이동 십자키·왼쪽 스틱, 연타 A), 게임 밖 입력 Menu 맵과 `MenuInput`(확인·일시정지), `WorkKey` 장치 중립 이름(Key1~3), 부품 키 글자 장치별 표시(`InputDeviceWatcher`) (2026-11-20 DevLog) | `Assets/Input/`, `Scripts/Input/`, `Belt/WorkKey.cs`, `Belt/Part.cs`, `Core/GameRoot.cs`, `UI/ClockInScreen.cs`, 씬 | 키보드 조작 그대로, 패드로 근무 전 과정 가능, 글자가 A S D ↔ X Y B로 바뀜 |
| 56 | [x] | `feature/action-map-switch` | 근무 중에만 Work 입력 맵 켜기 (`docs/spec-gamepad-ui.md` GP-1) | `Scripts/Input/WorkerInput.cs` | 스펙 GP-1 완료 기준 |
| 57 | [x] | `feature/gamepad-ui` | 패드로 메뉴 버튼 고르기: `MenuFocus`, 선택 표시 그림 (`docs/spec-gamepad-ui.md` GP-2) | 새 `UI/MenuFocus.cs`, 씬 | 스펙 GP-2 완료 기준 |
| 58 | [x] | `feature/gamepad-disconnect` | 근무 중 패드 연결이 끊기면 자동 일시정지 (`docs/spec-gamepad-ui.md` GP-3) | `Scripts/Input/InputDeviceWatcher.cs`, `Core/GameRoot.cs` | 스펙 GP-3 완료 기준 |
| 59 | [x] | `feature/difficulty-curve` | 난이도 곡선 연속화: 속도·1박·쉼을 경과 시간 기준 연속 진행도로, 1박 1.75→1.35초, 쉼 1→0.6박 (`docs/spec-difficulty-tuning.md` DIF-1) | `Gameplay/Difficulty.cs`, 씬(Difficulty 값) | 스펙 DIF-1 테스트 |
| 60 | [x] | `feature/easy-interruptions` | EASY 방해 이벤트(간격 ×1.8, 해제 ×0.7), 난이도별 배율, 요일 공지 문구 수정 (DIF-2) | `Gameplay/GameSettings.cs`, `Events/InterruptionDirector.cs`, `Data/WeekData.asset` | 스펙 DIF-2 테스트 |
| 61 | [x] | `feature/judge-window` | 판정 창을 키 개수·난이도에 따라 보정 (DIF-3) | `Judge/Judge.cs`, `Gameplay/GameSettings.cs` | 스펙 DIF-3 테스트 |
| 45 | [ ] | (없음, 문서 기록) | 외부 플레이테스트 2명 이상 (1.x의 POL-4를 대체) | `docs/playtest/` | 기록과 "수정할 것" 목록 |
| 46 | [ ] | `fix/...` | 밸런스, 버그 수정 (45의 목록) | - | 진행을 막는 오류 없음 |
| 47 | [ ] | `feature/build-final` | 최종 빌드 실행 확인, `AssetCredits.md` 점검, 최종 보고서 | `Build/`, `docs/` | PRD 9.3 체크리스트 전부 통과 |

## 폴더 규칙

```
Assets/Scripts/
  Core/      게임 상태, 일시정지(포커스 상실 포함), 최고 기록
  Input/     작업·이동·연타 입력
  Worker/    노동자 위치·상태(대기/이동 중/경직/묶임), 인형 동작 (26에서 만듦)
  Audio/     효과음 재생                                     (34에서 만듦)
  Belt/      벨트, 부품, 부품 데이터, 더미
  Judge/     작업 판정
  Gameplay/  게이지, 점수, 콤보, 시계, 난이도
  Events/    방해 이벤트 진행·데이터·종류별 연출               (35에서 만듦)
  Week/      요일 데이터, 주간 진행                            (39에서 만듦)
  UI/        HUD, 판정 글자, 결과 화면, 출근 화면, 급여명세서
```

- 폴더는 해당 기능을 처음 만들 때 생성한다. 빈 폴더는 만들지 않는다.
- 스크립트를 옮길 때는 `.meta`도 같이 옮긴다 (GUID가 유지되어 씬 참조가 깨지지 않는다).
- 2.0에서 쓰지 않게 되는 코드(예: 1.x 거리 판정, 키 순서 패턴, Perfect 10연속 회복)는 해당 작업에서 고치거나 지운다. 파일·에셋 삭제는 `CLAUDE.md` 규칙대로 먼저 승인받는다.

## 메모

- 이벤트 시간과 이동·경직 시간은 일시정지 중에 멈춰야 한다. **결정(26): 시간은 `Time.deltaTime`으로 센다.** 일시정지가 `Time.timeScale = 0`이라 따로 처리하지 않아도 멈춘다. 이후 모든 시간 기반 코드(경직, 이벤트, 패널티 회복, 연출)가 같은 방식을 쓴다.
- `Judge.Judged`는 `(JudgeResult, 키 개수)`를 알린다 (31에서 점수 계산용으로 확장). `JudgeResult`는 `Perfect`, `Good`, `Mistake`, `Pushed`, `Cleared`.
- 노동자 x가 곧 작업 위치이므로, 작업 대상 계산은 "노동자가 서 있는 구역의 x 범위 안의 부품"이다 (`Worker.IsInZone`).
- 연출 컨트롤러(`FlyEvent`, `BossScreenEvent`)와 그림 오브젝트는 서로 다른 오브젝트로 둔다. 컨트롤러가 꺼지면 이벤트 구독도 끊기기 때문이다.
- Unity 에디터에서 `git merge`·브랜치 전환 뒤 컴파일이 멈추면 "The open scene(s) have been modified externally" 창이 떴는지 확인한다. 병합 전에 다른 씬을 열어 두고, 병합 뒤 `AssetDatabase.Refresh` 한 다음 `Main`을 다시 열면 창 없이 끝난다.
- 시작·퇴근 시각 표기는 PRD 8장에서 미정이다. 임시로 09:00 → 18:00.
- 아트 규격은 PRD 2.5에서 바뀌었다: PPU 100 → 30, 종이인형 → 프레임 애니메이션, 스프라이트 회전 금지. 25번의 PPU 100 메모는 더 이상 쓰지 않는다.
- E단계 번호는 추가한 순서대로 붙였다. 진행은 표의 위에서 아래 순서(48 → 49 → 50 → 43 → 44 …)로 한다.
- 방해 이벤트는 2단계(45초)부터 나온다. PRD 3.3의 "70초" 표기는 2.4에서 45초로 바로잡았다.

---

## 부록: 1.x MVP 작업 기록 (2026-11-01 완료)

| 순서 | 상태 | 브랜치 | 할 일 |
|---|---|---|---|
| 0 | [x] | (main) | 상태 골격 (Ready/Playing/Result), 작업 키 입력 A/S/D |
| 1 | [x] | `feature/belt-spawner` | 벨트 위 부품 생성·이동·화면 밖 제거 |
| 2 | [x] | `feature/judgment` | 판정 Perfect/Good, 실수(튕김), 놓침, 헛손질 무시 |
| 3 | [x] | `feature/gauge` | 경고 게이지 5칸, Perfect 10연속 회복, 라인 정지 |
| 4 | [x] | `feature/score-combo` | 점수, 콤보, 배율 |
| 5 | [x] | `feature/clock` | 근무 시계, 퇴근 성공 |
| 6 | [x] | `feature/difficulty` | 단계별 속도·생성 간격 |
| 7 | [x] | `feature/hud` | HUD |
| 8 | [x] | `feature/judge-feedback`, `feature/stage-notice` | 판정 글자, 단계 표시·전환 알림 |
| 9 | [x] | `feature/pause`, `feature/quit` | ESC 일시정지, QUIT |
| 10 | [x] | `feature/result`, `feature/highscore` | 결과 화면, 최고 기록 저장 |
| 12~13 | [x] | `feature/fail-cleanup`, `feature/build-check` | 임시 K키 제거, 빌드 실행 확인 |
| 14~16 | [x] | `fix/part-visuals`, `fix/retry-binding`, `docs/chk-1` | 부품 구분, RETRY 중복 연결, 실제 창 점검 |
| 17~21 | [x] | `feature/machine-layout`, `feature/judge-zone`, `feature/goal-text`, `feature/part-state`, `feature/spawn-patterns` | CHG-1~3, POL-1~3 (`docs/spec-mvp-polish.md`) |
| 22 | — | (없음) | POL-4 외부 플레이테스트 → 2.0의 45번으로 이동 |
| 23~24 | [x] | `refactor/ui-refresh`, `chore/remove-empty-folders` | CLN-1, CLN-2 |
| 62 | [x] | `feature/day-content` | SUB-0 요일·난이도별 콘텐츠 빈도, 출근 화면 규칙 안내 (`docs/spec-sub-content.md`) |
| 63 | [x] | `feature/defective-part` | SUB-1 불량 부품 |
| 64 | [x] | `feature/rush-order` | SUB-2 급한 주문 부품 |
| 65 | [x] | `feature/belt-break` | SUB-3 벨트 고장 |
| 66 | [x] | `fix/defect-mark-fit`, `fix/defect-mark-thicker`, `feature/gate-front-pillar` | 금 표식을 부품 종류별 그림으로, 검문대 왼쪽 기둥만 부품 앞에 그림 |
| 67 | [x] | `feature/hopper-discard` | 불량을 호퍼로 보내고, 호퍼 안 부품은 6초 뒤 아래로 빠져나가 사라짐 (PRD 3.1) | `Belt/Pile.cs`, `Belt/Part.cs`, `Judge/Judge.cs` |
| 68 | [x] | `fix/rush-no-penalty` | REV-1 급한 주문을 놓쳐도 실수로 세지 않음 (`docs/spec-jam-extend.md`) |
| 69 | [x] | `feature/score-extend` | REV-2 그날 점수 기준마다 목숨 +1 |
| 70 | [x] | `feature/part-jam` | REV-3 벨트 고장 → 부품 끼임 |
| 71 | [x] | `feature/clockin-quote` | QUO-1 출근 화면 요일 공지 → 랜덤 명언 (`docs/spec-clockin-quote.md`) |
| 72 | [x] | `fix/reject-hopper-polish`, `fix/step-eject-popup` | 불량 판정 글자 "불량", 호퍼 앞면이 금 표식 앞에 오도록, 호퍼 부품·튕김 계단식 간격 0.07초 통일 |
| 73 | [x] | `feature/target-label-focus` | RDB-1 작업 대상이 아닌 부품의 키 글자를 흐리게 (`docs/spec-readability-extend.md`) |
| 74 | [x] | `feature/extend-escalation` | EXT-2 회복할 때마다 다음 기준 25%씩 멀어짐, HARD 배율 1.6 |
