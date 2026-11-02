using System.Collections.Generic;
using UnityEngine;

// 컨베이어 벨트: 부품을 생성하고, 벨트 위 모든 부품을 같은 속도로 이동시키고,
// 화면 밖으로 나간 부품을 제거한다.
// 판정 스크립트는 Parts 목록을 읽고 부품의 상태를 바꾼다. 처리된 부품도 벨트에 남아 화면 밖까지 간다.
// 실수한 부품만 Eject로 목록에서 빠져 튕겨 나간다.
public class Conveyor : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Difficulty difficulty; // 속도·생성 간격은 단계에 따라 여기서 받는다

    [Header("부품 프리팹 (PartType 순서와 무관, 각 칸에 맞는 프리팹 연결)")]
    [SerializeField] private Part boltPrefab;
    [SerializeField] private Part gearPrefab;
    [SerializeField] private Part springPrefab;

    [Header("벨트 (튜닝 값, PRD 5장)")]
    [SerializeField] private int direction = -1;        // 이동 방향: +1 오른쪽, -1 왼쪽
    [SerializeField] private float spawnX = 6f;         // 기계 배출구 (기계 그림 뒤)
    [SerializeField] private float despawnX = -10.5f;   // 화면 왼쪽 밖
    [SerializeField] private float partY = -0.6f;       // 벨트 윗면 높이
    [SerializeField] private int maxSameInRow = 3;      // 같은 종류 최대 연속

    [Header("실수 튕김 (튜닝 값, POL-3)")]
    [SerializeField] private Vector2 ejectVelocity = new Vector2(2f, 6f); // 초기 속도 (units/초)
    [SerializeField] private float ejectGravity = -20f;                  // units/초²
    [SerializeField] private float ejectSpin = 720f;                     // 도/초
    [SerializeField] private float ejectLifetime = 0.6f;                 // 초

    private readonly List<Part> parts = new List<Part>();
    private float spawnTimer;
    private PartType lastType;
    private int sameCount;

    // 판정 스크립트가 읽기 위한 목록. 먼저 생성된(오른쪽에 있는) 부품이 앞쪽에 있다.
    public IReadOnlyList<Part> Parts => parts;

    // 판정 스크립트가 "진행 방향"을 계산할 때 쓴다.
    public int Direction => direction;

    private void Start()
    {
        // 근무 시작 직후 바로 첫 부품이 나오도록 타이머를 채워 둔다.
        spawnTimer = difficulty.SpawnInterval;
    }

    private void Update()
    {
        // 근무 중일 때만 벨트가 움직인다. 결과 화면에서는 그대로 멈춘다.
        if (!gameRoot.IsPlaying) return;

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= difficulty.SpawnInterval)
        {
            spawnTimer -= difficulty.SpawnInterval;
            Spawn();
        }

        MoveParts();
    }

    private void MoveParts()
    {
        float dx = difficulty.Speed * Time.deltaTime * direction;

        // 뒤에서부터 돌아야 반복 중에 목록에서 지워도 순서가 꼬이지 않는다.
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            Part part = parts[i];
            part.transform.position += new Vector3(dx, 0f, 0f);

            // 놓침 판정은 Judge가 처리하므로, 여기서는 퇴장 위치를 진행 방향으로 지나간 부품만 제거한다.
            if ((part.transform.position.x - despawnX) * direction > 0f)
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

    // 실수한 부품: 목록에서만 빼고, 오브젝트는 튕겨 나가는 연출(PartEject)에 맡긴다.
    // 목록에서 빠졌으므로 놓침으로 다시 판정되지 않는다.
    public void Eject(Part part)
    {
        parts.Remove(part);

        PartEject eject = part.gameObject.AddComponent<PartEject>();
        // 부품은 진행 방향의 반대쪽(기계 쪽)으로 튀어 오른다.
        Vector2 velocity = new Vector2(-direction * Mathf.Abs(ejectVelocity.x), ejectVelocity.y);
        eject.Init(velocity, ejectGravity, ejectSpin, ejectLifetime);
    }
}
