using UnityEngine;

// 최적화 전후를 같은 기준으로 비교하기 위한 생성 수 카운터 (docs/spec-save-perf.md PERF-0).
// 풀링을 하면 처리한 부품 수는 그대로고 만든 수만 줄어야 한다. 값은 Play Mode를 시작할 때마다 0으로 돌아간다.
public static class PerfCounters
{
    public static int PartsCreated;    // 부품 Instantiate 횟수
    public static int PartsProcessed;  // 벨트·선반에서 최종 처리된 부품 수 (Conveyor.Remove/Eject, Pile.Reject/DropBottom)
    public static int PopupsCreated;   // 판정 글자 오브젝트 생성 횟수

    // 도메인 리로드를 꺼 둔 프로젝트라 static 값이 남는다. 그래서 매번 직접 0으로 만든다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        PartsCreated = 0;
        PartsProcessed = 0;
        PopupsCreated = 0;
    }

    // 에디터와 Development Build에서만 한 줄 출력한다. 정식 빌드에는 아무것도 나오지 않는다.
    public static void LogSummary()
    {
        if (!Debug.isDebugBuild) return;
        Debug.Log($"[Perf] PartsCreated {PartsCreated} / PartsProcessed {PartsProcessed} / PopupsCreated {PopupsCreated}");
    }
}
