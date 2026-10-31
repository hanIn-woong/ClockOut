using System.Collections.Generic;
using UnityEngine;

// 컨베이어 벨트: 부품을 생성하고, 벨트 위 모든 부품을 같은 속도로 이동시키고,
// 화면 밖으로 나간 부품을 제거한다.
// 판정 스크립트(5단계)는 Parts 목록을 읽고, 처리한 부품은 Remove로 제거한다.
public class Conveyor : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;

    [Header("부품 프리팹 (PartType 순서와 무관, 각 칸에 맞는 프리팹 연결)")]
    [SerializeField] private Part boltPrefab;
    [SerializeField] private Part gearPrefab;
    [SerializeField] private Part springPrefab;

    [Header("벨트 (튜닝 값, PRD 5장)")]
    [SerializeField] private float speed = 3f;          // units/초. 9주차에 난이도에 따라 바뀜
    [SerializeField] private float spawnInterval = 1.5f; // 초
    [SerializeField] private float spawnX = -10.5f;     // 화면 왼쪽 밖
    [SerializeField] private float despawnX = 10.5f;    // 화면 오른쪽 밖
    [SerializeField] private float partY = -0.6f;       // 벨트 윗면 높이
    [SerializeField] private int maxSameInRow = 3;      // 같은 종류 최대 연속

    private readonly List<Part> parts = new List<Part>();
    private float spawnTimer;
    private PartType lastType;
    private int sameCount;

    // 판정 스크립트가 읽기 위한 목록. 먼저 생성된(오른쪽에 있는) 부품이 앞쪽에 있다.
    public IReadOnlyList<Part> Parts => parts;

    private void Start()
    {
        // 근무 시작 직후 바로 첫 부품이 나오도록 타이머를 채워 둔다.
        spawnTimer = spawnInterval;
    }

    private void Update()
    {
        // 근무 중일 때만 벨트가 움직인다. 결과 화면에서는 그대로 멈춘다.
        if (!gameRoot.IsPlaying) return;

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer -= spawnInterval;
            Spawn();
        }

        MoveParts();
    }

    private void MoveParts()
    {
        float dx = speed * Time.deltaTime;

        // 뒤에서부터 돌아야 반복 중에 목록에서 지워도 순서가 꼬이지 않는다.
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            Part part = parts[i];
            part.transform.position += new Vector3(dx, 0f, 0f);

            // [임시] 5단계에서 "놓침" 판정이 이 앞에 들어간다. 지금은 화면 밖으로 나가면 제거만 한다.
            if (part.transform.position.x > despawnX)
            {
                Remove(part);
            }
        }
    }

    private void Spawn()
    {
        PartType type = PickType();
        Part prefab = GetPrefab(type);

        Vector3 pos = new Vector3(spawnX, partY, 0f);
        Part part = Instantiate(prefab, pos, Quaternion.identity, transform);
        parts.Add(part);
    }

    // 3종 중 무작위. 같은 종류가 maxSameInRow번 연속이면 다른 종류에서 고른다.
    private PartType PickType()
    {
        PartType type = (PartType)Random.Range(0, 3);

        if (sameCount >= maxSameInRow && type == lastType)
        {
            // 나머지 두 종류 중 하나로 바꾼다 (1 또는 2만큼 건너뜀).
            type = (PartType)(((int)type + Random.Range(1, 3)) % 3);
        }

        sameCount = (type == lastType) ? sameCount + 1 : 1;
        lastType = type;
        return type;
    }

    private Part GetPrefab(PartType type)
    {
        switch (type)
        {
            case PartType.Bolt: return boltPrefab;
            case PartType.Gear: return gearPrefab;
            default: return springPrefab;
        }
    }

    // 부품을 목록에서 빼고 오브젝트를 제거한다. 판정 스크립트도 이 메서드를 쓴다.
    public void Remove(Part part)
    {
        parts.Remove(part);
        Destroy(part.gameObject);
    }
}
