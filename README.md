# Clock Out!

컨베이어 벨트 앞을 오가는 1930년대 공장 노동자가 되어, 밀려오는 부품을 조립하고 방해꾼을 떨쳐 내며 퇴근 시각까지 버티는 **2D 아케이드 작업 게임**입니다. 영화 〈모던 타임즈〉(1936)의 컨베이어 조립 장면에서 영감을 받았고, 과로를 유쾌하게 비꼬면서 "퇴근"이라는 보상을 줍니다.

강남대학교 게임프로그래밍 기말 프로젝트 (1인 개발) · 버전 **v1.0**

## 플레이하기

**웹에서 바로 하기: https://hanin-woong.github.io/ClockOut-web/**

- 설치가 필요 없고, 최신 Chrome·Edge·Firefox에서 열립니다. 처음 불러오는 데 몇 초 걸립니다(약 29MB).
- 소리는 브라우저 규칙상 **화면을 한 번 클릭한 뒤**에 납니다.
- 웹 빌드 파일은 별도 저장소에 있습니다: https://github.com/hanIn-woong/ClockOut-web

## 조작

| 동작 | 키보드 | 게임패드 |
|---|---|---|
| 구역 이동 | ← → | 십자키 · 왼쪽 스틱 |
| 작업 키 | A · S · D | X · Y · B (PS: □ · △ · ○) |
| 방해 이벤트 해제(연타) · 벨트 수리(꾹 누르기) | Space | A (PS: ×) |
| 메뉴 확인 / 일시정지 | Space / Esc | A / Start |

웹에서 전체화면 중 Esc를 누르면 브라우저가 전체화면을 풀면서 게임도 함께 일시정지됩니다.

## 게임 규칙 요약

- **목표:** 하루 근무(실제 180초, 게임 안 시각 09:00 → 18:00)를 버티면 퇴근 성공입니다. 월요일부터 금요일까지 5일을 마치면 금요일에 급여명세서가 나옵니다.
- **조립:** 4개 구역을 좌우로 이동하면서, 자기 구역에 들어온 부품에 표시된 키 순서(A·S·D 조합)를 입력합니다. 부품의 키를 판정선에 맞춰 누를수록 Perfect · Great · Good 판정과 콤보 점수 배율이 올라갑니다.
- **HP:** 화면 왼쪽 위 모자 아이콘 5개입니다. 실수 3번마다 1칸, 부품을 선반에서 호퍼로 떨어뜨릴 때마다 1칸이 줄고, 점수가 쌓이면 회복합니다. 모두 잃으면 라인 정지(실패)입니다.
- **대기 선반과 폐기 호퍼:** 처리하지 못한 부품은 선반에 쌓이고, 맨 아래 부품부터 처리합니다. 8초가 지나거나 6번째 부품이 올라오면 맨 아래 부품이 호퍼로 떨어집니다.
- **방해 요소:** 파리, 감시 화면 속 사장(둘 다 Space 연타로 해제), 금이 간 불량 부품(손대지 않고 흘려보내기), 급한 주문(점수 2배), 벨트 고장(해당 구역에서 Space를 꾹 눌러 수리, 부품이 끼기 전에 미리 고칠 수도 있음)이 있습니다.
- **요일 구조:** 요일마다 새 콘텐츠가 하나씩 열리고(월: 기본 → 화: 방해 이벤트 → 수: 불량·급한 주문 → 목: 벨트 고장 → 금: 전부 + 마지막 30초 마감 폭주), 요일마다 "오늘의 목표"가 있어 달성하면 급여명세서에 수당이 쌓입니다.
- **난이도:** 쉬움 · 보통 · 어려움. 요일 구조는 같고 벨트 속도, 부품 간격, 이벤트 빈도, 판정 창, 수리 기한 같은 숫자만 달라집니다.
- **저장:** 퇴근에 성공할 때 기록되고, 타이틀에서 **이어하기**로 이어서 합니다. 하루 도중 상태는 저장하지 않습니다.

## Unity에서 열기

- **Unity 6000.3.25f1** (Unity 6.3 LTS), 2D, Universal Render Pipeline, 새 Input System
- Unity Hub에서 이 폴더를 프로젝트로 추가해 열고, `Assets/Scenes/Main.unity`를 열어 Play 합니다.
- 에디터에서 만든 저장 데이터는 `%USERPROFILE%\AppData\LocalLow\Han\Clock Out!\clockout_save.json`에 있습니다. 처음부터 다시 하려면 이 파일을 지우면 됩니다.

### 웹 빌드 만들기
1. Build Profiles에서 **Web(WebGL)** 로 전환합니다. 개발 빌드는 끕니다.
2. Player Settings에서 압축은 **Gzip**, **Decompression Fallback**을 켭니다(서버가 압축 헤더를 보내지 않아도 열립니다). 기본 캔버스는 960×540입니다(480×270의 정수 2배).
3. 빌드한 폴더의 `index.html`, `Build/`, `TemplateData/`를 웹 저장소에 올립니다. 폴더를 직접 열면 안 되고 서버가 필요합니다(`python -m http.server`로 확인 가능).
4. 웹 빌드에서는 종료 버튼이 숨겨지고, 저장은 파일 대신 브라우저 저장소(`PlayerPrefs`)에 됩니다.

## 폴더 구조

```
Assets/
  Scenes/Main.unity        게임 씬 (한 장)
  Scripts/                 C# 코드, 기능별 폴더
    Core/ Gameplay/ Belt/ Judge/ Worker/ Input/ Events/ Week/ Save/ UI/ Audio/
  Art/Pixel/               도트 그림 (Python 스크립트로 생성)
  Audio/Sfx/               효과음 (Python 스크립트로 합성)
  ThirdParty/              갈무리 폰트, 배경 음악 (출처는 아래)
  Data/  Prefabs/          요일·난이도·명언 데이터, 부품 프리팹
Tools/pixel_art/  Tools/sfx/   그림·효과음 생성 스크립트
docs/                      기획서(PRD), 기능별 스펙, 작업 일지, 테스트 기록
CLAUDE.md                  AI와 작업할 때 정한 규칙
```

## 문서

- 기획과 규칙: [`docs/PRD.md`](docs/PRD.md)
- 기능별 스펙: `docs/spec-*.md` (난이도 곡선, 저장, 요일 콘텐츠, 벨트 고장 등)
- 작업 일지: [`docs/devlog/`](docs/devlog/) (작업한 날마다 한 파일)
- 외부 자료 목록과 라이선스: [`docs/AssetCredits.md`](docs/AssetCredits.md)

## 사용한 외부 자료와 크레딧

- **폰트:** 갈무리 Galmuri11 (Lee Minseo, SIL Open Font License 1.1)
- **음악** (모두 Creative Commons: Attribution 4.0, http://creativecommons.org/licenses/by/4.0/)
  - "Hyperfun" Kevin MacLeod (incompetech.com): 타이틀
  - "Silent Movie 60" Sascha Ende (https://ende.app/en/song/12480-silent-movie-60): 근무 중
  - "Gold Rush" Kevin MacLeod (incompetech.com): 결과 화면
- **Unity 패키지:** Input System, Universal RP, uGUI, TextMesh Pro, 2D 패키지 (Unity 라이선스)
- **그림과 효과음:** 외부 이미지나 녹음 없이 AI가 스크립트로 생성했습니다(`Tools/`).
- **오마주:** 영화 〈모던 타임즈〉의 컨베이어 조립, 파리, 감시 화면 장면에서 아이디어를 가져왔습니다. 영상, 음악, 인물 디자인은 사용하지 않았습니다.

## AI 활용

C# 코드, 씬 설정, 스크립트로 만든 그림·효과음, 문서 초안은 **Claude Code**(Unity MCP 연결)와 Claude가 작성했습니다. 기획, 방향 결정, 구현 전 가정·수정 파일 승인, 동작 확인, 수치 조정은 직접 했고 규칙은 `CLAUDE.md`에 정했습니다.
