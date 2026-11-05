using UnityEngine;

// 벨트 위에 판정 구역을 그린다: 옅은 Good 구역과 진한 Perfect 구역.
// "어디서 누를지"를 설명 없이 보여 주는 것이 목적이다. 판정 값은 Judge에서만 가져온다.
[ExecuteAlways]
public class JudgeZoneView : MonoBehaviour
{
    [SerializeField] private Judge judge;
    [SerializeField] private SpriteRenderer goodZone;
    [SerializeField] private SpriteRenderer perfectZone;

    [Header("표시 (임시 값)")]
    [SerializeField] private float zoneY = -0.6f;      // 부품이 놓이는 높이 (Conveyor.partY와 맞춤)
    [SerializeField] private float zoneHeight = 1.0f;  // 부품 높이보다 약간 크게

    // 판정 값은 게임 중 바뀌지 않으므로 시작할 때 한 번만 맞춘다.
    private void Start()
    {
        Place();
    }

    // 에디터(Play 전)에서도 Judge 값이 바뀌면 구역이 따라오도록 한다. 게임 중에는 실행하지 않는다.
    private void Update()
    {
        if (!Application.isPlaying) Place();
    }

    private void Place()
    {
        if (judge == null || goodZone == null || perfectZone == null) return;
        PlaceZone(goodZone, judge.GoodRange);
        PlaceZone(perfectZone, judge.PerfectRange);
    }

    // 중심은 판정 위치, 폭은 범위의 두 배 (판정 범위는 중심 양쪽으로 같다).
    private void PlaceZone(SpriteRenderer zone, float range)
    {
        zone.transform.position = new Vector3(judge.JudgeX, zoneY, 0f);
        zone.transform.localScale = new Vector3(range * 2f, zoneHeight, 1f);
    }
}
