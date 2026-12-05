using UnityEngine;

// 열려 있는 창(확인 창, 설정, 크레딧, 난이도 선택)을 세는 static 도구.
// 창 위에서 Esc / 패드 B를 누르면 창만 닫히고 일시정지는 풀리지 않게 하려는 것이다.
// 창과 GameRoot가 같은 프레임에 같은 키를 읽기 때문에, 이번 프레임에 닫힌 창도 "막는 중"으로 본다.
public static class UiModal
{
    private static int openCount;
    private static int closedFrame = -1;

    public static bool IsBlocking => openCount > 0 || closedFrame == Time.frameCount;

    public static void Open() => openCount++;

    public static void Close()
    {
        if (openCount > 0) openCount--;
        closedFrame = Time.frameCount;
    }

    // 도메인 리로드가 꺼져 있어 static 값이 남으므로 Play Mode 시작마다 비운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        openCount = 0;
        closedFrame = -1;
    }
}
