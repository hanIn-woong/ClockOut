# 외부 에셋 출처 (AssetCredits)

PRD 7.2 "외부 에셋의 출처가 모두 기록되어 있다"를 위한 문서입니다. 프로젝트에 들어 있는 외부 에셋과 패키지를 적었습니다.

## 1. 폰트

| 에셋 | 위치 | 사용 여부 | 라이선스 | 출처 |
|---|---|---|---|---|
| 갈무리 Galmuri11 | `Assets/ThirdParty/Fonts/Galmuri11.ttf` (TMP 변환 `Galmuri11 TMP.asset`) | 사용 (모든 화면 글자, 한글 도트 폰트) | SIL Open Font License 1.1 | Copyright (c) 2019-2025 Lee Minseo (quiple@quiple.dev) |
| Liberation Sans | `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` | 씬에서 쓰지 않음. TMP 기본 자원으로 프로젝트에 함께 들어 있음 | SIL Open Font License 1.1 | Copyright (c) 2010 Google Corporation, (c) 2012 Red Hat, Inc. |

- 라이선스 전문: `Assets/ThirdParty/Fonts/Galmuri-LICENSE.txt`, `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`
- 2026-12-05 갱신: 폰트를 Liberation Sans에서 갈무리로 바꾼 것을 반영 (게임 안 크레딧 화면 기준).

## 2. 이미지 (샘플)

| 에셋 | 위치 | 사용 여부 | 라이선스 | 출처 |
|---|---|---|---|---|
| EmojiOne 샘플 이모지 | `Assets/TextMesh Pro/Sprites/EmojiOne.png`, `EmojiOne.json`, `EmojiOne.asset` | 씬에서 직접 사용하는 것은 확인되지 않음. TMP 기본 자원으로 함께 들어 옴 | 출처 표기 필요. 전체 라이선스 조건은 원 사이트 확인 | https://www.emojione.com/ |

- 출처 문구 원문: `Assets/TextMesh Pro/Sprites/EmojiOne Attribution.txt`
- 게임 화면에 쓰지 않으면 삭제해도 되지만, 삭제는 승인이 필요합니다. 지금은 그대로 둡니다.

## 3. 패키지 (Unity 공식)

`Packages/manifest.json`에 있는 패키지입니다. 직접 만든 것이 아니고 Unity 라이선스를 따릅니다.

| 패키지 | 버전 | 용도 |
|---|---|---|
| com.unity.inputsystem | 1.20.0 | 키보드 입력 |
| com.unity.render-pipelines.universal | 17.3.0 | 2D 렌더링 (URP) |
| com.unity.ugui | 2.0.0 | UI (Canvas, 버튼, TMP) |
| com.unity.2d.* 외 | 목록 참조 | 2D 도구 |

- TextMesh Pro: Unity에 포함된 텍스트 기능 (`Assets/TextMesh Pro/`)
- Unity 엔진과 패키지 사용 조건은 Unity 라이선스 정책을 따릅니다.

## 4. 직접 만든 것

- 효과음 (`Assets/Audio/Sfx/`): `sfx_key`, `sfx_mistake`, `sfx_move`, `sfx_complete`, `sfx_pile_drop` (WAV, 44.1kHz 모노). Python으로 사인파·톱니파·노이즈를 합성한 **임시 소리**이며 외부 저작물이 아님 (2026-11-05). 최종 소리는 Kenney Audio(CC0) 등으로 교체할 예정이고, 교체하면 `Assets/ThirdParty/`에 넣고 이 문서의 새 항목에 출처·라이선스를 기록한다

- 게임 코드 (`Assets/Scripts/`)
- 씬 구성 (`Assets/Scenes/Main.unity`)
- 프리팹 (`Assets/Prefabs/`): 부품 A/S/D의 스프라이트는 프로젝트 파일이 아니라 Unity 에디터 내장 리소스로 보임 (GUID가 프로젝트에 없음). 정확한 출처와 라이선스는 확인하지 못함. 최종 제출 전에 확인 필요
- 임시 부품 그림(파란 원, 노란 사각형, 초록 삼각형)은 PRD 2.1의 임시 그림이며, 13주차 전에 아트 방향에 맞춰 바꿀 예정

## 4-1. AI로 생성한 도트 그림 (2026-11-10)

- 호퍼 구조 그림(2026-11-10, `Tools/pixel_art/gen_hopper.py`): `Hopper/` 본체·앞면·게이지·게이트, `UI/life_cap_*` 목숨 아이콘
- 2026-11-10 컨셉 이미지(`hopper_scene_1080p.png`, 사용자 제공)에서 잘라 낸 그림: 호퍼, 검사 게이트, 벨트 앞판, 목숨 아이콘 (`Tools/pixel_art/gen_concept_assets.py`)
- 위치: `Assets/Art/Pixel/` (부품 3종 × 대기·완료·더미, 벨트 3프레임, 기계 2프레임, 파리 2프레임, 사장 화면 3장, HUD 칸 3종, 자막 카드 테두리, 공장 배경, 팔레트)
- 제작: Claude(Anthropic)가 Python 스크립트로 생성. 외부 이미지를 쓰지 않았고, 생성 스크립트는 `Tools/pixel_art/gen.py`
- 수업에서 AI 생성 그림 사용이 허용됨. 최종 보고서에 "AI로 생성한 그림"으로 표기한다
- 미리보기: `docs/art/scene_mockup_1080p.png`, `docs/art/asset_sheet_x4.png`

## 4-2. AI로 합성한 효과음 (2026-11-15)

- 위치: `Assets/Audio/Sfx/` — `sfx_key`, `sfx_complete`, `sfx_mistake`, `sfx_move`(기존 임시 소리를 같은 이름으로 교체), `sfx_gate_lift`, `sfx_alert`, `sfx_trapdoor_drop`, `sfx_timer_tick`, B등급 `sfx_life_lost`, `sfx_fly_buzz_loop`, `sfx_fly_swat`, `sfx_boss_screen_on`, `sfx_boss_shout`, `sfx_release_tap`, `sfx_clock_in`, `sfx_clock_out`, `sfx_line_stop`, C등급 `sfx_ui_click`, `sfx_typewriter_key`, `sfx_typewriter_bell`, `amb_factory_loop`, `amb_projector_loop` (WAV, 44.1kHz 16-bit 모노)
- 제작: Claude(Anthropic)가 Python(numpy·scipy)으로 사인파·노이즈를 합성. 외부 녹음이나 샘플을 쓰지 않음. 생성 스크립트 `Tools/sfx/synth.py`, `synth_b.py`, `synth_c.py`(목숨 감소·라인 정지 수정본), `synth_d.py`(사장 호통: 공장 경적), `synth_e.py`(C등급)
- 최종 보고서에 "AI로 생성한 효과음"으로 표기한다

## 6. 음악 (CC BY 4.0, 출처 표기 필수)

| 곡 | 쓰는 곳 | 길이 | 라이선스 | 크레딧 문구 |
|---|---|---|---|---|
| "Hyperfun" — Kevin MacLeod | 메인(타이틀) 화면 | 3:53 | CC BY 4.0 | "Hyperfun" Kevin MacLeod (incompetech.com) / Licensed under Creative Commons: By Attribution 4.0 License / http://creativecommons.org/licenses/by/4.0/ |
| "Silent Movie 60" — Sascha Ende | 근무 중 (반복 재생) | 1:14 | CC BY 4.0 (https://ende.app/en/song/12480-silent-movie-60) | "Silent Movie 60" by Sascha Ende (ende.app) / License: CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/) |
| "Gold Rush" — Kevin MacLeod (잠정) | 결과 화면 | 0:47 | CC BY 4.0 | "Gold Rush" Kevin MacLeod (incompetech.com) / Licensed under Creative Commons: By Attribution 4.0 License / http://creativecommons.org/licenses/by/4.0/ |

- 파일은 `Assets/ThirdParty/Audio/Music/`에 둔다. 크레딧 문구는 게임 안 크레딧 화면(타이틀 메뉴 "크레딧", 2026-12-05)과 최종 보고서에 그대로 넣는다. 세 곡 모두 크레딧 화면에 곡 이름·작곡가·출처·라이선스가 있다
- Silent Movie 60 페이지에는 AI 보조 제작 표기가 없음(2026-11-15 확인)

## 5. 확인이 필요한 것

- EmojiOne 샘플을 최종 빌드에 포함할지 여부 (현재 씬에서 직접 쓰는 것은 확인되지 않음)
- 부품 스프라이트의 출처와 사용 조건 (Unity 내장 리소스로 보이지만 미확인. 지금은 AI로 생성한 도트 그림으로 바뀌었을 가능성이 있어 4-1과 대조 필요)
- Kevin MacLeod 곡의 정확한 표기 문구는 incompetech 사이트의 안내로 재확인 필요 (위 표의 문구는 그 사이트의 표준 문구 형식을 따른 것)
