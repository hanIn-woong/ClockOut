# Clock Out! MVP 로드맵

- 기준: `docs/PRD.md` 4장 P0, 7.1 MVP 완료 기준
- 규칙: 기능 하나 = 브랜치 하나 (`feature/<이름>`). 완료 확인 후 `main`에 병합하고 브랜치 삭제.
- 진행 상태: `[x]` 완료, `[~]` 진행 중, `[ ]` 예정

## 작업 순서

| 순서 | 상태 | 브랜치 | 할 일 | 주요 파일 (`Assets/Scripts/`) | 완료 확인 |
|---|---|---|---|---|---|
| 0 | [x] | (main) | 상태 골격 (Ready/Playing/Result) | `Core/GameRoot.cs` | 시작·결과·재시작 전환 |
| 0 | [x] | (main) | 작업 키 입력 A/S/D | `Input/WorkerInput.cs`, `Belt/PartType.cs` | Console에 키별 로그 |
| 1 | [x] | `feature/belt-spawner` | 벨트 위 부품 생성·이동·화면 밖 제거 (2.1, 2.7) | `Belt/Conveyor.cs`, `Belt/Part.cs` | 근무 중 부품이 왼쪽→오른쪽으로 흐름, 같은 종류 3연속 제한 |
| 2 | [x] | `feature/judgment` | 판정 Perfect/Good, 실수(튕김), 놓침, 헛손질 무시 (2.2) | `Judge/` (신규) | 2장 표의 모든 행이 한 번씩 재현됨 |
| 3 | [x] | `feature/gauge` | 경고 게이지 5칸, Perfect 10연속 회복, 가득 차면 라인 정지 (2.3) | `Gameplay/` (신규) | 실수·놓침 5회에서 Result로 전환 |
| 4 | [x] | `feature/score-combo` | 점수, 콤보, 배율 (2.4) | `Gameplay/` | 배율 계산 예: 콤보 10 → 1.1배 |
| 5 | [x] | `feature/clock` | 근무 시계 180초 = 09:00→18:00, 퇴근 성공 (2.5) | `Gameplay/` | 시계 도달 시 퇴근 성공 Result |
| 6 | [x] | `feature/difficulty` (최대 속도 6 → 8 조정) | 30초마다 6단계, 속도·생성 간격 선형 변화 (2.6) | `Belt/Conveyor.cs` | 단계별 값 로그 확인 |
| 7 | [x] | `feature/hud` | 점수·콤보·게이지·시계·하단 키 안내 표시 (3.1) | `UI/` (신규) | 값이 바뀔 때 화면 갱신 |
| 8 | [x] | `feature/judge-feedback` (로직 검증 완료, 실제 창 확인 전 병합) | 부품 위 Perfect/Good/실수/놓침 글자 잠깐 표시 | `UI/` | 판정마다 글자 표시 후 사라짐 |
| 8-1 | [x] | `feature/stage-notice` | 단계 표시(STAGE N)와 단계 전환 알림(SPEED UP, 1초). PRD 4장 연출 범위에 추가 | `UI/Hud.cs`, `Gameplay/Difficulty.cs` | 단계가 바뀔 때 중앙에 알림 표시 후 사라짐 |
| 9 | [x] | `feature/pause` | ESC 일시정지, RESUME/TITLE, 정지 중 시간 멈춤 (3.1) | `Core/` | 일시정지 중 벨트·시계 정지 |
| 9-1 | [x] | `feature/quit` | 시작 화면 QUIT 구현(PRD 3.1에 있던 누락), 결과 화면 QUIT 추가(PRD 3.1 반영) | `Core/GameRoot.cs` | 에디터에서 QUIT 시 Play 종료. 빌드 종료는 13번에서 확인 |
| 10 | [x] | `feature/result` (최고 기록 표시는 11번에서 추가) | 결과 화면: 성공/라인 정지, 점수, 최고 기록, 판정 횟수, RETRY/TITLE | `UI/` | 4종 횟수가 실제 판정과 일치 |
| 11 | [x] | `feature/highscore` (동작 검증 완료, 실제 창 확인 전 병합) | 하루 최고 점수 PlayerPrefs 저장 (2.8) | `Core/` | 껐다 켜도 기록 유지 |
| 12 | [x] | `feature/fail-cleanup` (13번과 함께 진행) | 임시 K키 게임오버 제거 (`GameRoot.Update`) | `Core/GameRoot.cs` | K키로 종료되지 않음 |
| 13 | [x] | `feature/build-check` (빌드 실행 확인 완료, 사용자 확인) | 빌드 실행 파일에서 ESC·QUIT 확인, 3분 이해 테스트 (7.1) | - | PRD 7.1 체크리스트 전부 통과 |
| 14 | [x] | `fix/part-visuals` | FIX-1 부품 3종의 모양·색 구분 (스펙 `docs/spec-mvp-polish.md`) | 프리팹 | 세 부품이 모양·색으로 구분됨 |
| 15 | [x] | `fix/retry-binding` | FIX-2 RETRY 버튼 중복 연결 제거 | `Core/GameRoot.cs` | `State -> Playing` 로그 한 번 |
| 16 | [x] | `docs/chk-1` | CHK-1 실제 창 미확인 항목 점검 | - | devlog 기록 |
| 17 | [x] | `feature/machine-layout` (실제 창 확인 전 병합, 사용자 확인) | CHG-1 부품 기계 추가, 이동 방향 반전, 노동자·판정 위치 x = -2.5 | `Belt/Conveyor.cs`, `Judge/Judge.cs` | 부품이 오른쪽 기계에서 나와 왼쪽으로 이동 |
| 18 | [x] | `feature/judge-zone` | POL-1 판정 구역 표시 (CHG-1 이후 에디터에서도 Judge 값을 따라감) | `UI/JudgeZoneView.cs` | 구역이 판정 범위와 일치 |
| 19 | [x] | `feature/goal-text` | POL-2 시작 화면 목표 문구 | 씬 | 문구가 겹치지 않고 읽힘 |
| 20 | [x] | `feature/part-state` (실제 창 확인 전 병합) | CHG-2 부품 상태(완료·놓침·튕김), 판정 후에도 벨트 이동. 튕김은 `feature/part-eject`(POL-3) 통합 | `Belt/Part.cs`, `Judge/Judge.cs` | 처리한 부품이 회색으로 계속 이동 |
| 21 | [x] | `feature/spawn-patterns` (사용자 플레이로 간격 경고 없음 확인) | CHG-3 패턴 기반 부품 생성 | `Belt/SpawnPatternSet.cs`, `Belt/Conveyor.cs` | 단계별 패턴 해금, 부품 간격 2.4칸 이상 |
| 22 | [ ] | (없음, 문서 기록) | POL-4 외부 플레이테스트 (2명 이상, `docs/playtest/`) | - | 기록과 "수정할 것" 목록 |
| 23 | [x] | `refactor/ui-refresh` | CLN-1 UI 갱신을 상태 변경 시점으로 | `UI/` | Update에서 불필요한 갱신 제거 |
| 24 | [x] | `chore/remove-empty-folders` | CLN-2 빈 `_Project` 폴더 정리 | - | 빈 폴더 삭제 |

## 폴더 규칙

```
Assets/Scripts/
  Core/      게임 상태, 일시정지, 최고 기록
  Input/     작업 키 입력
  Belt/      벨트, 부품, 부품 종류
  Judge/     판정 (순서 2에서 만듦)
  Gameplay/  게이지, 점수, 콤보, 시계, 난이도
  UI/        HUD, 판정 글자, 결과 화면
```

- 폴더는 해당 기능을 처음 만들 때 생성한다. 빈 폴더는 만들지 않는다.
- 스크립트를 옮길 때는 `.meta`도 같이 옮긴다 (GUID가 유지되어 씬 참조가 깨지지 않는다).

## 메모

- PRD 2.2의 판정 범위 0.3 / 0.8, 게이지 5칸 등은 Inspector 필드로 둔다 (PRD 5장).
- PRD 3.1에 QUIT 버튼이 있다. 현재 씬에 QUIT 버튼이 있는지 확인하지 않았다 (순서 13 전에 확인).
- 시작·퇴근 시각 표기는 PRD 6장에서 미정이다. 임시로 09:00 → 18:00.
