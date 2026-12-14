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

    // 창을 열 때 쓴다: 열림을 세고, 뒤 화면의 패드 자동 선택(MenuFocus)을 잠시 끄고, 끈 목록을 돌려준다.
    // 창을 켜기 전에 불러야 한다 (창 자신의 MenuFocus가 있으면 같이 꺼지지 않게).
    public static MenuFocus[] OpenMuting()
    {
        Open();
        MenuFocus[] muted = Object.FindObjectsByType<MenuFocus>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (MenuFocus focus in muted) focus.enabled = false;
        return muted;
    }

    // 창을 닫을 때 쓴다: 닫힘을 세고, OpenMuting이 끈 MenuFocus를 다시 켠다.
    public static void CloseRestoring(MenuFocus[] muted)
    {
        Close();
        if (muted == null) return;
        foreach (MenuFocus focus in muted) if (focus != null) focus.enabled = true;
    }

    // 도메인 리로드가 꺼져 있어 static 값이 남으므로 Play Mode 시작마다 비운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        openCount = 0;
        closedFrame = -1;
    }
}
