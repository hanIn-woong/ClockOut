# 외부 에셋 출처 (AssetCredits)

PRD 7.2 "외부 에셋의 출처가 모두 기록되어 있다"를 위한 문서입니다. 프로젝트에 들어 있는 외부 에셋과 패키지, 직접(AI로) 만든 것을 적었습니다. 최종 점검: 2026-12-15 (v1.0 기준).

## 1. 폰트

| 에셋 | 위치 | 사용 여부 | 라이선스 | 출처 |
|---|---|---|---|---|
| 갈무리 Galmuri11 | `Assets/ThirdParty/Fonts/Galmuri11.ttf` (TMP 변환 `Galmuri11 TMP.asset`) | 사용 (모든 화면 글자, 한글 도트 폰트) | SIL Open Font License 1.1 | Copyright (c) 2019-2025 Lee Minseo (quiple@quiple.dev) |
| Liberation Sans | `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` | 씬에서 쓰지 않음. TMP 기본 자원으로 프로젝트에 함께 들어 있음 | SIL Open Font License 1.1 | Copyright (c) 2010 Google Corporation, (c) 2012 Red Hat, Inc. |

- 라이선스 전문: `Assets/ThirdParty/Fonts/Galmuri-LICENSE.txt`, `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`
- 게임 안 크레딧 화면(타이틀 메뉴 "크레딧")에 갈무리를 표기했다.

## 2. 이미지 (TMP 기본 샘플)

| 에셋 | 위치 | 사용 여부 | 라이선스 | 출처 |
|---|---|---|---|---|
| EmojiOne 샘플 이모지 | `Assets/TextMesh Pro/Sprites/EmojiOne.png`, `EmojiOne.json`, `Assets/TextMesh Pro/Resources/Sprite Assets/EmojiOne.asset` | 게임 화면에 표시하지 않음. `TMP Settings.asset`의 기본 스프라이트 에셋으로 연결돼 있고 `Resources` 폴더에 있어 빌드에는 함께 들어간다 | 출처 표기 필요 (원 사이트 조건) | https://www.emojione.com/ |

- 출처 문구 원문: `Assets/TextMesh Pro/Sprites/EmojiOne Attribution.txt`
- TMP를 가져올 때 함께 들어온 샘플이다. 게임 글자에는 이모지 태그를 쓰지 않는다.

## 3. 패키지 (Unity 공식)

`Packages/manifest.json`에 있는 패키지입니다. 직접 만든 것이 아니고 Unity 라이선스를 따릅니다.

| 패키지 | 버전 | 용도 |
|---|---|---|
| com.unity.inputsystem | 1.20.0 | 키보드·게임패드 입력 (Work / Menu 입력 맵) |
| com.unity.render-pipelines.universal | 17.3.0 | 2D 렌더링 (URP, 픽셀 퍼펙트 카메라) |
| com.unity.ugui | 2.0.0 | UI (Canvas, 버튼, TMP) |
| com.unity.2d.* | 목록 참조 | 2D 도구 (스프라이트 등) |

- TextMesh Pro: Unity에 포함된 텍스트 기능 (`Assets/TextMesh Pro/`)
- 그 밖의 패키지(`com.unity.ai.assistant`, `com.unity.ai.inference`, `com.unity.timeline`, `com.unity.visualscripting`, IDE 연동 등)는 에디터 기본 구성이나 작업 도구로 들어 있고, 게임 코드에서는 쓰지 않는다.
- Unity 엔진과 패키지 사용 조건은 Unity 라이선스 정책을 따릅니다.

## 4. 직접 만든 것

- 게임 코드 (`Assets/Scripts/`), 씬 구성 (`Assets/Scenes/Main.unity`), 데이터 (`Assets/Data/`)
- 프리팹 (`Assets/Prefabs/`): 부품 3종(`Part_Bolt`, `Part_Gear`, `Part_Spring`)은 4-1의 AI 생성 도트 그림(`Assets/Art/Pixel/Parts/`)을 쓴다. 초기의 임시 그림(Unity 내장 기본 도형)은 모두 교체했다.
- 코드와 씬은 Claude Code(Unity MCP 연결)가 구현했고, 기획·승인·확인은 직접 했다 (`CLAUDE.md`, `README.md`의 AI 활용 참고).

## 4-1. AI로 생성한 도트 그림 (2026-11-10~)

- 위치: `Assets/Art/Pixel/` (부품 3종과 불량 표식, 벨트, 기계, 호퍼·선반·게이트, 파리, 사장 화면, 벨트 고장, HUD, 자막 카드 테두리, 공장 배경, 노동자, 급여명세서 등)
- 제작: Claude(Anthropic)가 Python 스크립트로 생성. 외부 이미지를 쓰지 않았고, 생성 스크립트는 `Tools/pixel_art/`
- 2026-11-10 컨셉 이미지(`hopper_scene_1080p.png`, 사용자 제공)에서 잘라 낸 그림: 호퍼, 검사 게이트, 벨트 앞판, 목숨 아이콘 (`Tools/pixel_art/gen_concept_assets.py`)
- 수업에서 AI 생성 그림 사용이 허용됨. 최종 보고서에 "AI로 생성한 그림"으로 표기했다
- 미리보기: `docs/art/scene_mockup_1080p.png`, `docs/art/asset_sheet_x4.png`

## 4-2. AI로 합성한 효과음 (2026-11-15~)

- 위치: `Assets/Audio/Sfx/` — `sfx_key`, `sfx_complete`, `sfx_mistake`, `sfx_move`, `sfx_gate_lift`, `sfx_alert`, `sfx_trapdoor_drop`, `sfx_timer_tick`, B등급 `sfx_life_lost`, `sfx_fly_buzz_loop`, `sfx_fly_swat`, `sfx_boss_screen_on`, `sfx_boss_shout`, `sfx_release_tap`, `sfx_clock_in`, `sfx_clock_out`, `sfx_line_stop`, C등급 `sfx_ui_click`, `sfx_typewriter_key`, `sfx_typewriter_bell`, `amb_factory_loop`, `amb_projector_loop` (WAV, 44.1kHz 16-bit 모노)
- 제작: Claude(Anthropic)가 Python(numpy·scipy)으로 사인파·노이즈를 합성. 외부 녹음이나 샘플을 쓰지 않음. 생성 스크립트 `Tools/sfx/synth.py`, `synth_b.py`, `synth_c.py`(목숨 감소·라인 정지 수정본), `synth_d.py`(사장 호통: 공장 경적), `synth_e.py`(C등급)
- 2026-11-05의 첫 임시 소리도 같은 방식으로 만든 것이며, 같은 이름으로 교체됐다. 외부 효과음(예: Kenney)은 쓰지 않았다
- 최종 보고서에 "AI로 생성한 효과음"으로 표기했다

## 5. 음악 (CC BY 4.0, 출처 표기 필수)

| 곡 | 쓰는 곳 | 길이 | 라이선스 | 크레딧 문구 |
|---|---|---|---|---|
| "Hyperfun" — Kevin MacLeod | 타이틀·출근 화면 | 3:53 | CC BY 4.0 | "Hyperfun" Kevin MacLeod (incompetech.com) / Licensed under Creative Commons: By Attribution 4.0 License / http://creativecommons.org/licenses/by/4.0/ |
| "Silent Movie 60" — Sascha Ende | 근무 중 (반복 재생) | 1:14 | CC BY 4.0 (https://ende.app/en/song/12480-silent-movie-60) | "Silent Movie 60" by Sascha Ende (ende.app) / License: CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/) |
| "Gold Rush" — Kevin MacLeod | 결과 화면 | 0:47 | CC BY 4.0 | "Gold Rush" Kevin MacLeod (incompetech.com) / Licensed under Creative Commons: By Attribution 4.0 License / http://creativecommons.org/licenses/by/4.0/ |

- 파일: `Assets/ThirdParty/Audio/Music/`. 세 곡 모두 최종 빌드에서 쓴다 (`Main.unity`의 `MusicPlayer`에 `titleClip`·`workClip`·`resultClip`으로 연결).
- 게임 안 크레딧 화면에 세 곡의 곡 이름·작곡가·출처·라이선스를 표기했고, `README.md`와 최종 보고서에도 같은 내용을 넣었다.
- Kevin MacLeod 곡의 문구는 incompetech가 안내하는 표기 형식(곡 이름, Kevin MacLeod (incompetech.com), CC BY 4.0 라이선스와 주소)을 따른다.
- Silent Movie 60 페이지에는 AI 보조 제작 표기가 없음 (2026-11-15 확인)

## 6. 점검 결과 (2026-12-15)

- 부품 스프라이트: 세 프리팹 모두 `Assets/Art/Pixel/Parts/`의 AI 생성 그림을 쓰는 것을 확인했다. 출처 미확인 항목은 없다.
- EmojiOne: 화면에 쓰지 않지만 TMP 기본 설정 때문에 빌드에 포함된다. 출처는 이 문서와 원문 파일로 표기한다.
- 음악 3곡: 씬 연결과 크레딧 화면 표기를 확인했다.
