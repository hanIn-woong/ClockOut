# 외부 에셋 출처 (AssetCredits)

PRD 7.2 "외부 에셋의 출처가 모두 기록되어 있다"를 위한 문서입니다. 프로젝트에 들어 있는 외부 에셋과 패키지를 적었습니다.

## 1. 폰트

| 에셋 | 위치 | 사용 여부 | 라이선스 | 출처 |
|---|---|---|---|---|
| Liberation Sans | `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` | 사용 (씬의 TMP 텍스트 기본 폰트) | SIL Open Font License 1.1 | Copyright (c) 2010 Google Corporation, (c) 2012 Red Hat, Inc. |

- 라이선스 전문: `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`
- TMP 변환 에셋 `LiberationSans SDF`(`Assets/TextMesh Pro/Resources/Fonts & Materials/`)도 같은 폰트에서 만든 파생물입니다.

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

## 5. 확인이 필요한 것

- EmojiOne 샘플을 최종 빌드에 포함할지 여부 (현재 씬에서 직접 쓰는 것은 확인되지 않음)
- 부품 스프라이트의 출처와 사용 조건 (Unity 내장 리소스로 보이지만 미확인)
