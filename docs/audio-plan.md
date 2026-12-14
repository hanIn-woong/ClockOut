# Clock Out! 사운드 계획 (44번, 2026-11-10)

- 원칙: 무성영화 분위기라 **사람 목소리는 쓰지 않는다**. 호통·실패도 악기(트롬본, 슬라이드 휘슬)나 기계음으로 표현한다.
- 라이선스 우선순위: CC0(Kenney, FreePD, Freesound CC0 필터, Sonniss) > CC BY(Incompetech 등, 출처 표기). CC BY-NC와 BBC Sound Effects는 쓰지 않는다.
- 받는 즉시 `Assets/ThirdParty/Audio/`에 넣고 `docs/AssetCredits.md`에 기록한다.
- 현재 `SfxPlayer`에는 슬롯 6개가 연결되어 있다(임시 합성음). 나머지는 이벤트 연결이 필요하다.

## 0. 결정 사항 (2026-11-15)
- **음악:** 메인 화면 "Hyperfun"(Kevin MacLeod), 근무 중 "Silent Movie 60"(Sascha Ende, 1:14라 반복 재생), 결과 화면 "Gold Rush"(Kevin MacLeod, 잠정). 크레딧은 `AssetCredits.md` 6장
- **효과음 A등급 8개:** 직접 합성(`Tools/sfx/synth.py`)으로 결정하고 `Assets/Audio/Sfx/`에 넣음. 1~4는 기존 파일과 같은 이름이라 `SfxPlayer` 슬롯이 그대로 새 소리를 씀. 5는 `pileDropClip` 슬롯을 `sfx_gate_lift`로 바꾸고, 6 `sfx_alert`는 `alertClip`에, 7 `sfx_trapdoor_drop`·8 `sfx_timer_tick`은 새 슬롯과 이벤트 연결 필요
- 근무 중 곡이 1:14로 짧아 하루(180초) 동안 2.4번 반복된다. 루프가 티 나면 단계가 오를 때 곡을 처음부터 다시 틀거나 피치를 조금씩 올려 반복감을 줄인다

## 0-1. 게임 적용 (2026-11-15)
- `MusicPlayer`: 시작·출근 = Hyperfun + 영사기, 근무 = Silent Movie 60 + 공장(단계마다 피치 +0.016, 5단계 1.08배), 결과 = Gold Rush(효과음이 먼저 들리게 3초 뒤 시작) + 영사기. **단, 라인 정지(게임오버) 결과 화면에서는 곡을 틀지 않고 영사기 소리만 남긴다**(2026-12-14, 클리어와 같은 곡이 나오는 어색함을 없애려는 것. 라인 정지 효과음 뒤가 조용해진다). 일시정지 때 함께 멈춤
- `SfxPlayer`(A등급), `EventSfxPlayer`(B등급, 파리 윙윙은 반복 소리), `UiClickSound`(모든 버튼), `ResultScreen` 타자기(글자 0.025초, 끝에 종)
- 시작 화면 아래에 음악 크레딧(CC BY 4.0) 표시
- 아래 표의 연결 칸은 모두 ✅

## 1. 효과음

우선순위: **A** = 판단·손맛에 직접 영향(먼저), **B** = 상황 전달, **C** = 분위기(여유 시)

| # | 소리 | 언제 | 연결 | 순위 | 찾을 곳 / 검색어 | 메모 |
|---|---|---|---|---|---|---|
| 1 | 키 입력 | 맞는 키 | ✅ `keyClip` | A | Kenney Interface Sounds / Impact Sounds (가벼운 금속 "틱") | 아주 짧게(0.1초 이하). 키마다 피치 ±5% 랜덤이면 반복해도 덜 질림 |
| 2 | 부품 완료 | Perfect·Good·선반 처리 | ✅ `completeClip` | A | Kenney Impact Sounds (금속 "챙"), Freesound "wrench clank" | Perfect만 한 음 높은 소리를 따로 두는 것도 고려 |
| 3 | 실수 | 틀린 키 | ✅ `mistakeClip` | A | Freesound "boing", "spring boing" (CC0) | 슬랩스틱 느낌. 경직 0.3초 안에 끝나게 |
| 4 | 구역 이동 | ←/→ | ✅ `moveClip` | A | Kenney Interface Sounds (짧은 "휙"), Freesound "whoosh short" | 이동 0.12초에 맞게 짧게 |
| 5 | 게이트가 선반으로 올림 | 밀림 | ✅ `gateLiftClip` | A | Sonniss·Freesound "pneumatic", "mechanical arm", "piston" | 2.7에서 의미가 "더미 낙하"에서 "선반에 올림"으로 바뀜 |
| 6 | 이벤트 예고 | "!" 1초 | ✅ `alertClip` | A | Freesound "bicycle bell", "desk bell" | 짧고 날카롭게 |
| 7 | 선반 덮개 열림 + 폐기 | 목숨 -1 (낙하) | ✅ `Pile.Dropped` | A | Freesound "trapdoor", "metal drop bin", Kenney Impact Sounds (무거운 금속) | 가장 중요한 실패 피드백. "철컥 + 쿵" 두 단계 |
| 8 | 타이머 경고 | 덮개 마지막 2초 | ✅ `HopperView.WarnBlinked` | A | Freesound "clock tick", "timer tick" (CC0) | 깜빡임과 같은 박자로 째깍 |
| 9 | 목숨 감소(실수 3번) | `MistakePenalty.LifeLost` | ✅ `MistakePenalty.LifeLost` | B | 7과 다른 소리: Freesound "slide whistle down" | 원인이 다르니 소리도 구분 |
| 10 | 파리 | 묶임 동안 | ✅ 예고~해제 반복 | B | Freesound "fly buzz loop" (CC0) | 루프. 해제 순간 끊기 |
| 11 | 파리 해제 | 해제 완료 | ✅ 입력 해제 시 | B | Freesound "swat", "slap" | |
| 12 | 사장 화면 켜짐 | 사장 이벤트 시작 | ✅ 사장 예고 | B | Freesound "crt tv on", "tv static short" | |
| 13 | 사장 호통 | 화면 켜진 동안 | ✅ 사장 묶임 시작 | B | Freesound "trombone wah", "muted trumpet" | 목소리 대신 악기(무성영화식) |
| 14 | 해제 연타 | ←/→, Space 해제 입력마다 | ✅ `sfx_release_tap` | B | 1과 같은 소리를 낮은 피치로 재사용 | 새 파일 없이 처리 가능 |
| 15 | 출근(근무 시작) | Ready → Playing | ✅ Playing 시작 | B | Sonniss·Freesound "factory whistle", "steam whistle" | 공장 사이렌. 1930년대 느낌을 가장 크게 주는 소리 |
| 16 | 퇴근 성공 | 시계 도달 | ✅ 결과(퇴근) | B | 15와 같은 증기 휘슬(길게) + Kenney Music Jingles 승리 음 | |
| 17 | 라인 정지 | 목숨 0 | ✅ 결과(정지) | B | Freesound "machine power down", "sad trombone" | 기계 멈추는 소리 + 트롬본 |
| 18 | 메뉴 버튼 | 시작·결과·일시정지 | ✅ `UiClickSound` | C | Kenney Interface Sounds / UI Audio | |
| 19 | 급여명세서 | 결과 화면 등장 | ✅ 결과 화면 글자 타자기 | C | Freesound "typewriter", "cash register" | 숫자가 찍힐 때 타자기 소리 |
| 20 | 공장 배경음 | 근무 중 루프 | ✅ 근무 중 | C | Sonniss "factory ambience", Freesound "conveyor belt loop" | 음악 밑에 아주 작게 |
| 21 | 영사기 | 타이틀·결과 | ✅ 타이틀·출근·결과 | C | Freesound "film projector loop" | 무성영화 분위기 |

## 2. 배경 음악

| 슬롯 | 분위기 | 후보 출처 | 메모 |
|---|---|---|---|
| 타이틀 / 출근 화면 | 느긋한 래그타임 피아노 | Incompetech, FreePD, Sascha Ende "Silent Movie" | 영사기 소리(21)와 겹치면 무성영화 느낌 |
| 근무 중 | 경쾌하고 빠른 래그타임 (루프) | Incompetech, FreePD, Wikimedia Commons 1910년대 피아노 롤 녹음 | 단계가 오를수록 `AudioSource.pitch`를 1.0 → 1.08 정도 올리면 정신없어지는 느낌이 남(래그타임은 약간 빨라져도 어색하지 않음) |
| 결과 / 급여명세서 | 퇴근: 밝은 짧은 곡, 정지: 느린 곡 | Kenney Music Jingles, Incompetech | 짧은 곡 하나로 둘 다 써도 됨 |

- 곡 길이가 근무 하루(180초)보다 짧으면 루프 지점이 티 나지 않는 곡을 고른다.
- 퍼블릭 도메인 곡이라도 **녹음** 라이선스를 따로 확인한다(파일 설명 페이지의 라이선스 표기).

### 점수 회복 소리 (docs/spec-jam-extend.md REV-2)
- 목숨 +1(`ScoreExtend.Extended`)은 새 소리 없이 밝은 부품 완료음(`completeClip`)을 재사용한다 (`SfxPlayer`). 전용 소리가 필요하면 "short jingle up", "1up" 계열을 찾는다.

### 추가 콘텐츠 소리 (docs/spec-sub-content.md)
- 부품 끼임(구 벨트 고장)의 새 소리(삐걱 예고, 쾅 끼임, 깡 수리 반복, 빼냄)는 아직 없다. 수리 반복음은 `SfxPlayer`가 0.3초마다 완료음을 재사용한다. 지금은 방해 경고음·게이트 소리·완료음을 재사용한다(`SfxPlayer`). 소리 파일이 생기면 `BeltBreak` 이벤트(`WarningStarted`, `Broke`, `Repaired`)에 연결한다. 선별·지연은 처리·밀림 소리를 같이 쓴다.

## 3. 음량 기준 (시작값)
- 효과음 A: 0.6, B: 0.5, C: 0.3 / 배경 음악 0.35 / 공장 배경음 0.15
- 효과음이 음악보다 항상 잘 들려야 한다(판단 피드백이 먼저).

## 4. 진행 순서
1. A등급 8개(1~8) 고르기 → 5개는 슬롯 교체만, 7·8은 이벤트 연결
2. 근무 중 배경 음악 1곡
3. B등급(9~17) → 이벤트 연결
4. 여유 있으면 C등급
