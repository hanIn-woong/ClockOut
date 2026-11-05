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
    [SerializeField] private Worker worker;         // 노동자가 선 구역의 부품에만 키 순서를 보여 주기 위해 사용

    [Header("부품 프리팹 (PartType 순서와 무관, 각 칸에 맞는 프리팹 연결)")]
    [SerializeField] private Part boltPrefab;
    [SerializeField] private Part gearPrefab;
    [SerializeField] private Part springPrefab;

    [Header("벨트 (튜닝 값, PRD 5장)")]
    [SerializeField] private int direction = -1;        // 이동 방향: +1 오른쪽, -1 왼쪽
    [SerializeField] private float spawnX = 6f;         // 기계 배출구 (기계 그림 뒤)
    [SerializeField] private float despawnX = -10.5f;   // 화면 왼쪽 밖
    [SerializeField] private float partY = -0.6f;       // 벨트 윗면 높이
    [SerializeField] private int maxSameInRow = 3;      // 같은 종류 최대 연속 (무작위 패턴에만 적용)

    [Header("부품 생성 패턴 (PRD 2.7)")]
    [SerializeField] private SpawnPatternSet patterns;
    [SerializeField] private float minPartDistance = 2.4f; // 두 부품 사이 최소 거리 (칸)

    [Header("실수 튕김 (튜닝 값, POL-3)")]
    [SerializeField] private Vector2 ejectVelocity = new Vector2(2f, 6f); // 초기 속도 (units/초)
    [SerializeField] private float ejectGravity = -20f;                  // units/초²
    [SerializeField] private float ejectSpin = 720f;                     // 도/초
    [SerializeField] private float ejectLifetime = 0.6f;                 // 초

    private readonly List<Part> parts = new List<Part>();
    private PartType lastType;
    private int sameCount;

    // 생성 대기열: 앞으로 낼 부품의 종류와, 그 부품 뒤 다음 부품까지의 간격(박)
    private struct QueuedPart
    {
        public PartType type;
        public float gapBeats;
    }

    private readonly Queue<QueuedPart> queue = new Queue<QueuedPart>();
    private float spawnCountdown; // 다음 부품이 나올 때까지 남은 시간 (초)
    private Part lastSpawned;     // 간격 확인용 (직전에 생성한 부품)

    // 판정 스크립트가 읽기 위한 목록. 먼저 생성된(오른쪽에 있는) 부품이 앞쪽에 있다.
    public IReadOnlyList<Part> Parts => parts;

    // 판정 스크립트가 "진행 방향"을 계산할 때 쓴다.
    public int Direction => direction;

    private void Update()
    {
        // 근무 중일 때만 벨트가 움직인다. 결과 화면에서는 그대로 멈춘다.
        if (!gameRoot.IsPlaying) return;

        // 남은 시간이 0 이하가 되면 부품을 낸다. 시작할 때 0이라 첫 부품은 바로 나온다.
        spawnCountdown -= Time.deltaTime;
        if (spawnCountdown <= 0f)
        {
            float gapBeats = Spawn();

            // 다음 부품까지의 시간 = 박자 간격. 단, 두 부품이 minPartDistance보다 가까워지지 않게 한다.
            float seconds = Mathf.Max(gapBeats * difficulty.BeatLength, minPartDistance / difficulty.Speed);
            spawnCountdown += seconds;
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

            // 노동자가 선 구역의 부품만 키 순서를 보여 준다. 작업 중인 부품은 구역을 벗어나도 계속 보인다.
            part.SetKeysVisible(worker.IsInZone(part.transform.position.x) || part.State == PartState.InProgress);

            // 놓침 판정은 Judge가 처리하므로, 여기서는 퇴장 위치를 진행 방향으로 지나간 부품만 제거한다.
            if ((part.transform.position.x - despawnX) * direction > 0f)
            {
                Remove(part);
            }
        }
    }

    // 대기열의 다음 부품을 하나 만들고, 그 부품 뒤 간격(박)을 돌려준다.
    private float Spawn()
    {
        if (queue.Count == 0) FillQueue();

        QueuedPart next = queue.Dequeue();
        Part prefab = GetPrefab(next.type);

        Vector3 pos = new Vector3(spawnX, partY + prefab.YOffset, 0f);
        Part part = Instantiate(prefab, pos, Quaternion.identity, transform);

        CheckDistance();
        parts.Add(part);
        lastSpawned = part;
        return next.gapBeats;
    }

    // [임시 확인용] 직전에 만든 부품이 아직 벨트에 있다면, 새 부품과의 거리가 최소 거리 이상인지 확인한다.
    private void CheckDistance()
    {
        if (lastSpawned == null || !parts.Contains(lastSpawned)) return;

        float distance = Mathf.Abs(lastSpawned.transform.position.x - spawnX);
        if (distance < minPartDistance - 0.01f)
        {
            Debug.LogWarning($"[Pattern] 부품 간격 {distance:F2}칸 < 최소 {minPartDistance}칸");
        }
    }

    // 새 패턴 하나(부품 4개)를 만들어 대기열에 넣는다.
    // 해금된(unlockStep ≤ 현재 단계) 박자 패턴과 키 순서 패턴을 각각 무작위로 고른다.
    private void FillQueue()
    {
        int step = difficulty.Step;

        SpawnPatternSet.BeatPattern beat = PickBeatPattern(step);
        KeyPattern keyPattern = PickKeyPattern(step);
        Debug.Log($"[Pattern] {beat.name} / {keyPattern}");

        PartType[] types = MakeTypes(keyPattern, beat.gaps.Length);
        for (int i = 0; i < types.Length; i++)
        {
            float gap = beat.gaps[i];

            // 마지막 부품 뒤에는 패턴 사이 쉼을 더한다.
            if (i == types.Length - 1) gap += difficulty.RestBeats;

            queue.Enqueue(new QueuedPart { type = types[i], gapBeats = gap });
        }
    }

    private SpawnPatternSet.BeatPattern PickBeatPattern(int step)
    {
        var unlocked = new List<SpawnPatternSet.BeatPattern>();
        foreach (var pattern in patterns.beatPatterns)
        {
            if (pattern.unlockStep <= step) unlocked.Add(pattern);
        }
        return unlocked[Random.Range(0, unlocked.Count)];
    }

    private KeyPattern PickKeyPattern(int step)
    {
        var unlocked = new List<KeyPattern>();
        foreach (var entry in patterns.keyPatterns)
        {
            if (entry.unlockStep <= step) unlocked.Add(entry.type);
        }
        return unlocked[Random.Range(0, unlocked.Count)];
    }

    // 키 순서 패턴에 따라 부품 종류 count개를 정한다.
    private PartType[] MakeTypes(KeyPattern keyPattern, int count)
    {
        var types = new PartType[count];

        switch (keyPattern)
        {
            case KeyPattern.Repeat:
            {
                PartType type = (PartType)Random.Range(0, 3);
                for (int i = 0; i < count; i++) types[i] = type;
                break;
            }
            case KeyPattern.Cycle:
            {
                int start = Random.Range(0, 3);
                for (int i = 0; i < count; i++) types[i] = (PartType)((start + i) % 3);
                break;
            }
            case KeyPattern.Alternate:
            {
                int a = Random.Range(0, 3);
                int b = (a + Random.Range(1, 3)) % 3; // a와 다른 종류
                for (int i = 0; i < count; i++) types[i] = (PartType)(i % 2 == 0 ? a : b);
                break;
            }
            default: // Random
            {
                for (int i = 0; i < count; i++) types[i] = PickRandomType();
                break;
            }
        }

        // 무작위 패턴의 연속 규칙이 패턴 경계를 넘어 이어지도록, 마지막 종류와 연속 수를 기억해 둔다.
        if (keyPattern != KeyPattern.Random)
        {
            foreach (PartType type in types) TrackSameInRow(type);
        }

        return types;
    }

    // 3종 중 무작위. 같은 종류가 maxSameInRow번 연속이면 다른 종류에서 고른다. (무작위 패턴에만 적용)
    private PartType PickRandomType()
    {
        PartType type = (PartType)Random.Range(0, 3);

        if (sameCount >= maxSameInRow && type == lastType)
        {
            // 나머지 두 종류 중 하나로 바꾼다 (1 또는 2만큼 건너뜀).
            type = (PartType)(((int)type + Random.Range(1, 3)) % 3);
        }

        TrackSameInRow(type);
        return type;
    }

    private void TrackSameInRow(PartType type)
    {
        sameCount = (type == lastType) ? sameCount + 1 : 1;
        lastType = type;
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

    // 부품을 벨트 목록에서만 빼고 오브젝트는 남긴다. 더미(Pile)가 넘겨받을 때 쓴다.
    public void Release(Part part)
    {
        parts.Remove(part);
    }

    // 처리를 끝낸 더미 부품을 던져 버리는 연출: 목록에서 빼고, 오브젝트는 튕겨 나가는 연출(PartEject)에 맡긴다.
    // throwDirection은 던지는 방향(-1 왼쪽, +1 오른쪽). 상자 그림이 생기면 상자 쪽으로 맞춘다.
    public void Eject(Part part, int throwDirection)
    {
        parts.Remove(part);

        PartEject eject = part.gameObject.AddComponent<PartEject>();
        Vector2 velocity = new Vector2(throwDirection * Mathf.Abs(ejectVelocity.x), ejectVelocity.y);
        eject.Init(velocity, ejectGravity, ejectSpin, ejectLifetime);
    }
}
