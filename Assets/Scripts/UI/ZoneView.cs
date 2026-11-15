using UnityEngine;

// 벨트 위 4개 구역의 경계선을 그리고, 노동자가 서 있는 구역을 옅게 강조한다.
// 서 있는 구역의 가운데 벨트 위에 판정 눈금을 그린다. 부품이 이 눈금을 지날 때 마지막 키를 누르면 Perfect다 (Judge.Grade).
// 노동자가 구역 가운데에 서서 긴 선은 몸에 가려지므로, 벨트 윗면에 짧은 눈금으로 그린다.
// 위치 값은 Worker에서만 가져온다(구역 중심 x). 이 스크립트는 그리기만 한다.
public class ZoneView : MonoBehaviour
{
    [SerializeField] private Worker worker;
    [SerializeField] private SpriteRenderer highlight; // 현재 구역 강조 (사각형 스프라이트)

    [Header("표시 (임시 값)")]
    [SerializeField] private float zoneY = -0.6f;      // 부품이 놓이는 높이 (Conveyor.partY와 맞춤)
    [SerializeField] private float zoneHeight = 1.0f;  // 부품 높이보다 약간 크게
    [SerializeField] private float lineWidth = 0.04f;
    [SerializeField] private Color lineColor = new Color(1f, 1f, 1f, 0.35f);
    [SerializeField] private Color judgeLineColor = new Color(0.91f, 0.64f, 0.24f, 0.6f); // 강조색 #E8A33D, 반투명

    [SerializeField] private float judgeTickWidth = 2f / 30f;   // 2px (PPU 30)
    [SerializeField] private float judgeTickHeight = 12f / 30f; // 12px, 벨트 윗면에 걸친다

    private Transform judgeLine; // 현재 구역 가운데의 판정 눈금

    private void Start()
    {
        BuildLines();
        judgeLine = CreateLine(0f, judgeLineColor).transform;
        judgeLine.localScale = new Vector3(judgeTickWidth, judgeTickHeight, 1f);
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
        float half = worker.ZoneWidth * 0.5f;
        CreateLine(worker.GetStandX(0) + half, lineColor);
        for (int i = 0; i < Worker.PileIndex; i++)
        {
            CreateLine(worker.GetStandX(i) - half, lineColor);
        }
    }

    private SpriteRenderer CreateLine(float x, Color color)
    {
        GameObject go = new GameObject("ZoneLine");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(x, zoneY, 0f);
        go.transform.localScale = new Vector3(lineWidth, zoneHeight, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = highlight.sprite; // 강조에 쓰는 사각형 스프라이트를 그대로 쓴다
        sr.color = color;
        sr.sortingLayerID = highlight.sortingLayerID;
        sr.sortingOrder = highlight.sortingOrder;
        return sr;
    }

    // 노동자가 이동을 시작할 때 목적지 구역으로 강조를 옮긴다.
    private void Refresh(int zoneIndex)
    {
        highlight.transform.position = new Vector3(worker.GetStandX(zoneIndex), zoneY, 0f);
        highlight.transform.localScale = new Vector3(worker.ZoneWidth, zoneHeight, 1f);

        // 판정선은 벨트 구역에만 있다. 선반 작업 위치에서는 등급이 없으므로 숨긴다.
        if (judgeLine == null) return;
        judgeLine.gameObject.SetActive(zoneIndex != Worker.PileIndex);
        judgeLine.position = new Vector3(worker.GetStandX(zoneIndex), zoneY - zoneHeight * 0.5f, 0f); // 구역 아래 끝 = 벨트 윗면 근처
    }
}
