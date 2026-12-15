# Clock Out! 웹 빌드

컨베이어 벨트 앞의 1930년대 공장 노동자가 되어 부품을 조립하고 퇴근 시각까지 버티는 2D 아케이드 작업 게임, **Clock Out!** 의 WebGL 빌드입니다. 이 저장소에는 빌드 결과물만 있고, 소스는 아래 저장소에 있습니다.

- **플레이: https://hanin-woong.github.io/ClockOut-web/**
- **소스(Unity 프로젝트): https://github.com/hanIn-woong/ClockOut** (`main`, 아래 빌드 정보 참고)

## 조작

| 동작 | 키보드 | 게임패드 |
|---|---|---|
| 구역 이동 | ← → | 십자키 · 왼쪽 스틱 |
| 작업 키 | A · S · D | X · Y · B (PS: □ · △ · ○) |
| 방해 이벤트 해제(연타) · 벨트 수리(꾹 누르기) | Space | A (PS: ×) |
| 메뉴 확인 / 일시정지 | Space / Esc | A / Start |

## 웹에서 알아 둘 것

- **소리**는 브라우저 규칙상 화면을 한 번 클릭한 뒤에 납니다.
- **종료 버튼이 없습니다.** 웹 게임은 탭이나 창을 닫으면 끝납니다. 일시정지 화면의 `타이틀`로 처음 화면에 돌아갈 수 있습니다.
- **전체화면에서 Esc**를 누르면 브라우저가 전체화면을 풀고, 게임은 그때 자동으로 일시정지합니다.
- **저장**은 이 사이트 주소의 브라우저 저장소에 됩니다. 퇴근에 성공할 때 기록되고, 타이틀의 이어하기로 이어집니다. 다른 주소, 다른 브라우저, 다른 PC에서는 보이지 않고, 브라우저의 사이트 데이터를 지우면 기록도 지워집니다.
- **그래픽 가속**이 꺼진 브라우저에서는 전체화면에서 프레임이 떨어질 수 있습니다. `chrome://gpu`에서 `Hardware accelerated`인지 확인하세요(설정 → 시스템 → "가능한 경우 그래픽 가속 사용").
- 도트가 뭉개지지 않도록 화면을 **정수배로만** 확대합니다. 전체화면에서 개발자 도구(`F12`)를 열어 화면 영역이 줄면 게임 화면이 작게 보이고 가장자리에 빈 공간이 생길 수 있습니다.
- WebGL 2.0을 지원하는 최신 Chrome, Edge, Firefox에서 동작합니다. 처음 불러올 때 약 29MB를 내려받습니다.

## 파일 구성

```
index.html                       페이지 (캔버스 960×540)
Build/
  WebGL.loader.js                로더
  WebGL.framework.js.unityweb    엔진 (약 0.09MB)
  WebGL.wasm.unityweb            게임 코드 (약 12.3MB)
  WebGL.data.unityweb            그림·소리·데이터 (약 16.5MB)
TemplateData/                    기본 페이지 꾸밈 (로고, 로딩 막대, 전체화면 버튼)
```

## 직접 실행하기

폴더를 더블클릭해서 열면 동작하지 않습니다(브라우저가 `file://`로는 데이터를 불러오지 못합니다). 이 폴더에서 간단한 서버를 켜세요.

```
py -3 -m http.server 8080      # Windows
python3 -m http.server 8080    # macOS, Linux
```

브라우저에서 `http://localhost:8080`을 엽니다.

## 호스팅 (GitHub Pages)

저장소 루트의 `index.html`이 그대로 제공됩니다. 압축은 **Gzip + 압축 해제 폴백**이라, 서버가 `Content-Encoding: gzip` 헤더를 보내지 않아도 열립니다. 개발자 도구 콘솔에 나오는 "Content-Encoding: gzip 헤더를 추가하면 시작이 빨라진다"는 안내는 정상이고, 동작에는 문제가 없습니다.

## 빌드 정보

| | |
|---|---|
| 엔진 | Unity 6000.3.25f1 (Unity 6.3 LTS), WebGL(IL2CPP) |
| 압축 | Gzip, Decompression Fallback 켬 |
| 개발 빌드 | 아님 |
| 빌드한 소스 | 소스 저장소 `main` (태그 `v1.0` 이후에 웹 PS 패드 키 안내 수정이 더해져, `v1.0`과 게임 코드가 다름) |

## 업데이트하는 방법

소스 저장소에서 Unity로 다시 빌드한 뒤, 빌드 폴더의 `index.html`, `Build/`, `TemplateData/`로 이 저장소의 같은 이름 항목을 교체해 커밋하고 푸시합니다. 이 README는 그대로 둡니다.

## 크레딧

폰트 갈무리 Galmuri11(SIL OFL 1.1), 음악 "Hyperfun"·"Gold Rush" Kevin MacLeod(incompetech.com)와 "Silent Movie 60" Sascha Ende(ende.app)는 모두 CC BY 4.0(http://creativecommons.org/licenses/by/4.0/)입니다. 자세한 목록과 라이선스는 [소스 저장소의 `docs/AssetCredits.md`](https://github.com/hanIn-woong/ClockOut/blob/main/docs/AssetCredits.md)에 있습니다.
