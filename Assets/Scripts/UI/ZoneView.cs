using UnityEngine;

// 벨트 위 4개 구역의 경계선을 그리고, 노동자가 서 있는 구역을 옅게 강조한다.
// 위치 값은 Worker에서만 가져온다(구역 중심 x). 이 스크립트는 그리기만 한다.
public class ZoneView : MonoBehaviour
{
    [SerializeField] private Worker worker;
    [SerializeField] private SpriteRenderer highlight; // 현재 구역 강조 (사각형 스프라이트)

    [Header("표시 (임시 값)")]
    [SerializeField] private float zoneWidth = 2.6f;   // 구역 폭 (PRD 2.1)
    [SerializeField] private float pileWidth = 2.6f;   // 더미 위치 강조 폭 (-8.0 ~ -5.4: 화면 왼쪽 끝부터 구역4 경계까지)
    [SerializeField] private float zoneY = -0.6f;      // 부품이 놓이는 높이 (Conveyor.partY와 맞춤)
    [SerializeField] private float zoneHeight = 1.0f;  // 부품 높이보다 약간 크게
    [SerializeField] private float lineWidth = 0.04f;
    [SerializeField] private Color lineColor = new Color(1f, 1f, 1f, 0.35f);

    private void Start()
    {
        BuildLines();
        Refresh(worker.ZoneIndex);
    }

    private void OnEnable()
    {
        worker.MoveStarted += Refresh;
    }

    private void OnDisable()
    {
        worker.MoveStarted -= Refresh;
    }

    // 경계선은 구역 수만큼 한 번 만든다: 구역1 오른쪽 끝 + 각 구역의 왼쪽 끝.
    private void BuildLines()
    {
        float half = zoneWidth * 0.5f;
        CreateLine(worker.GetStandX(0) + half);
        for (int i = 0; i < Worker.PileIndex; i++)
        {
            CreateLine(worker.GetStandX(i) - half);
        }
    }

    private void CreateLine(float x)
    {
        GameObject go = new GameObject("ZoneLine");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(x, zoneY, 0f);
        go.transform.localScale = new Vector3(lineWidth, zoneHeight, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = highlight.sprite; // 강조에 쓰는 사각형 스프라이트를 그대로 쓴다
        sr.color = lineColor;
        sr.sortingLayerID = highlight.sortingLayerID;
        sr.sortingOrder = highlight.sortingOrder;
    }

    // 노동자가 이동을 시작할 때 목적지 구역으로 강조를 옮긴다.
    private void Refresh(int zoneIndex)
    {
        float width = zoneIndex == Worker.PileIndex ? pileWidth : zoneWidth;
        highlight.transform.position = new Vector3(worker.GetStandX(zoneIndex), zoneY, 0f);
        highlight.transform.localScale = new Vector3(width, zoneHeight, 1f);
    }
}
