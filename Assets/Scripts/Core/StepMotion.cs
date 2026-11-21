using UnityEngine;

// 계단식(도트식) 움직임 공용 도우미. 움직임을 간격마다 한 번씩만 갱신하고, 위치를 1픽셀 격자에 맞춘다.
// 호퍼 쪽 부품(Pile)과 파리(FlyEvent)가 쓴다. 새 연출에 계단식을 넣을 때도 이것을 쓴다.
// 기본 간격은 여기 한 곳(Seconds)에서 바꾼다. 연출마다 다른 간격이 필요하면 interval을 직접 넘긴다 (호퍼 쪽 부품은 0.08).
// 0 이하면 계단식을 끄고 부드럽게 움직인다 (끄고 켜는 판단은 부르는 쪽이 한다).
public static class StepMotion
{
    // 기본 갱신 간격 (초). 0.07 = 약 14번/초
    public static float Seconds = 0.07f;

    private const float PixelsPerUnit = 30f;

    public static bool Enabled => Seconds > 0f;

    // 지난 시간(elapsed)을 간격 단위로 끊어서 0~1 진행률로 돌려준다. 끝나기 전에는 1이 되지 않는다. interval이 0 이하면 기본 간격.
    public static float Quantize(float elapsed, float duration, float interval = 0f)
    {
        if (interval <= 0f) interval = Seconds;
        float stepped = Mathf.Floor(elapsed / interval) * interval;
        return Mathf.Min(1f, stepped / duration);
    }

    // 타이머를 dt만큼 늘리고, 간격이 지났으면 0으로 돌리고 true를 돌려준다 (이때만 위치를 옮긴다). 꺼져 있으면 항상 true.
    public static bool Tick(ref float timer, float dt, float interval = 0f)
    {
        if (interval <= 0f) interval = Seconds;
        if (interval <= 0f) return true;

        timer += dt;
        if (timer < interval) return false;

        timer = 0f;
        return true;
    }

    // 1픽셀(1/30 unit) 격자에 맞춘 위치.
    public static Vector3 Snap(Vector3 p)
    {        return new Vector3(Mathf.Round(p.x * PixelsPerUnit) / PixelsPerUnit, Mathf.Round(p.y * PixelsPerUnit) / PixelsPerUnit, p.z);
    }
}
