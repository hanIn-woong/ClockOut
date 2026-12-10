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
    [SerializeField] private WeekRunner week;       // 오늘 불량 빈도(끔·낮음·정상)
    [SerializeField] private BeltBreak beltBreak;   // 부품 끼임 중이면 입구(BlockX)에서 부품이 막힌다

    [Header("부품 프리팹 (PartType 순서와 무관, 각 칸에 맞는 프리팹 연결)")]
    [SerializeField] private Part boltPrefab;
    [SerializeField] private Part gearPrefab;
    [SerializeField] private Part springPrefab;

    [Header("벨트 (튜닝 값, PRD 5장)")]
    [SerializeField] private int direction = -1;        // 이동 방향: +1 오른쪽, -1 왼쪽
    [SerializeField] private float spawnX = 6f;         // 기계 배출구 (기계 그림 뒤)
    [SerializeField] private float despawnX = -10.5f;   // 화면 왼쪽 밖
    [SerializeField] private float partY = -0.6f;       // 벨트 윗면 높이

    [Header("부품 생성 패턴 (PRD 2.10)")]
    [SerializeField] private SpawnPatternSet patterns;
    [SerializeField] private float minPartDistance = 1.0f; // 두 부품 사이 최소 거리 (칸, PRD 2.10)

    [Header("불량 부품 (docs/spec-sub-content.md SUB-1)")]
    [SerializeField, Range(0f, 1f)] private float defectChance = 0.12f; // 부품 하나당 확률 (NORMAL 기준, 난이도·요일 배율이 곱해진다)
    [SerializeField] private int defectStartStep = 1;                    // 이 단계부터 나온다 (0단계 튜토리얼 구간에는 없음)
    // 금 간 표식: 부품 몸통 모양에 맞춰 종류마다 따로 그렸다 (한 장을 공통으로 쓰면 몸통 밖으로 삐져나온다)
    [SerializeField] private Sprite defectMarkBolt;
    [SerializeField] private Sprite defectMarkGear;
    [SerializeField] private Sprite defectMarkSpring;

    [Header("급한 주문 부품 (docs/spec-sub-content.md SUB-2)")]
    [SerializeField, Range(0f, 1f)] private float rushChance = 0.10f; // 부품 하나당 확률 (NORMAL 기준, 불량이 아닐 때만 굴린다)
    [SerializeField] private int rushStartStep = 2;                    // 이 단계부터 나온다 (불량보다 한 단계 늦게)
    [SerializeField] private Sprite rushTagSprite;                     // 꼬리표 (강조색 없이 회색)

    [Header("실수 튕김 (튜닝 값, POL-3)")]
    [SerializeField] private Vector2 ejectVelocity = new Vector2(2f, 6f); // 초기 속도 (units/초)
    [SerializeField] private float ejectGravity = -20f;                  // units/초²
    [SerializeField] private float ejectSpin = 720f;                     // 도/초
    [SerializeField] private float ejectLifetime = 0.6f;                 // 초

    private readonly List<Part> parts = new List<Part>();

    // 생성 대기열: 앞으로 낼 부품의 종류와, 그 부품 뒤 다음 부품까지의 간격(박)
    private struct QueuedPart
    {
        public PartType type;
        public float gapBeats;
    }

    private readonly Queue<QueuedPart> queue = new Queue<QueuedPart>();
    private float spawnCountdown; // 다음 부품이 나올 때까지 남은 시간 (초)
    private Part lastSpawned;     // 간격 확인용 (직전에 생성한 부품)
    private bool lastWasDefective; // 불량이 연속으로 나오지 않게 직전 부품이 불량이었는지 기억

    // 판정 스크립트가 읽기 위한 목록. 먼저 생성된(오른쪽에 있는) 부품이 앞쪽에 있다.
    public IReadOnlyList<Part> Parts => parts;

    // 판정 스크립트가 "진행 방향"을 계산할 때 쓴다.
    public int Direction => direction;

    // 부품이 놓이는 높이 (벨트 위 표시가 같은 높이를 쓴다).
    public float PartY => partY;

    private void Update()
    {
        // 근무 중일 때만 벨트가 움직인다. 결과 화면에서는 그대로 멈춘다.
        if (!gameRoot.IsPlaying) return;

        // 남은 시간이 0 이하가 되면 부품을 낸다. 시작할 때 0이라 첫 부품은 바로 나온다.
        spawnCountdown -= Time.deltaTime;
        if (spawnCountdown <= 0f && !SpawnBlocked())
        {
            float gapBeats = Spawn();

            // 다음 부품까지의 시간 = 박자 간격. 단, 두 부품이 minPartDistance보다 가까워지지 않게 한다.
            float seconds = Mathf.Max(gapBeats * difficulty.BeatLength, minPartDistance / difficulty.Speed);
            spawnCountdown += seconds;
        }

        else if (spawnCountdown <= 0f)
        {
            spawnCountdown = 0f; // 자리가 날 때까지 생성을 미룬다 (부품을 버리지 않고, 자리가 나면 한 개씩 나온다)
        }

        MoveParts();
    }

    // 직전에 낸 부품이 아직 생성 위치에서 최소 간격 안에 있어 새 부품을 낼 자리가 없는가.
    // 평소에는 생성 간격 계산이 간격을 지켜 주므로 걸리지 않는다. 부품 끼임으로 줄이 기계 입구까지 차면 걸려서 생성을 미룬다.
    // 멈춤 표시(IsStuck) 대신 거리만 본다: 방금 생성돼 아직 멈춤 표시가 안 붙은 부품 위에 새 부품이 겹쳐 나오는 문제를 막는다.
    private bool SpawnBlocked()
    {
        if (parts.Count == 0) return false;

        Part last = parts[parts.Count - 1];
        return Mathf.Abs(last.transform.position.x - spawnX) < minPartDistance - 0.01f;
    }

    private void MoveParts()
    {
        float dx = difficulty.Speed * Time.deltaTime * direction;

        // 먼저 이동: 앞쪽(먼저 생성된) 부품부터 차례로 움직인다. 끼임을 기다리는 중(Catching)이거나 끼인 중(Broken)이면
        // 입구(BlockX)를 아직 못 지난 부품은 "입구"와 "바로 앞 부품 + 최소 간격"을 넘지 못하게 막는다. 이미 지난 부품은 평소처럼 흐른다.
        // 기다리는 중에 입구에 처음 닿아 막힌 부품이 끼인 부품이 된다 (BeltBreak.Jam).
        bool broken = beltBreak != null && (beltBreak.IsBroken || beltBreak.IsCatching);
        float blockFront = broken ? beltBreak.BlockX * direction : float.MaxValue; // 진행 방향으로 갈수록 커지는 값
        float limit = blockFront;
        foreach (Part moving in parts)
        {
            float front = moving.transform.position.x * direction;
            float newFront = front + Mathf.Abs(dx);
            bool stuck = false;

            if (broken && front <= blockFront + 0.0001f)
            {
                if (newFront >= limit) { newFront = Mathf.Max(front, limit); stuck = true; }
                limit = newFront - minPartDistance;
            }

            Vector3 pos = moving.transform.position;
            moving.transform.position = new Vector3(newFront * direction, pos.y, pos.z);
            moving.SetStuck(stuck);
            if (stuck && beltBreak.IsCatching) beltBreak.Jam(moving);
        }

        // 뒤에서부터 돌아야 반복 중에 목록에서 지워도 순서가 꼬이지 않는다.
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            Part part = parts[i];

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
        PerfCounters.PartsCreated++;

        ApplyVariant(part);
        CheckDistance();
        parts.Add(part);
        lastSpawned = part;
        return next.gapBeats;
    }

    // 불량 표식 그림. 부품 끼임에서 빼낸 부품이 불량이 될 때(BeltBreak)도 쓴다.
    public Sprite DefectMarkFor(PartType type)
    {
        switch (type)
        {
            case PartType.Gear: return defectMarkGear;
            case PartType.Spring: return defectMarkSpring;
            default: return defectMarkBolt;
        }
    }

    // 생성 직후 불량·급한 주문 여부를 굴린다. 확률 = 기본 확률 × 난이도 배율 × 오늘 요일 빈도. 연속 불량은 금지.
    private void ApplyVariant(Part part)
    {
        bool defective = false;
        if (!lastWasDefective && difficulty.Step >= defectStartStep)
        {
            float rate = week != null ? week.DefectRate : 1f;
            float chance = defectChance * GameSettings.DefectChanceMultiplier * rate;
            defective = Random.value < chance;
        }

        if (defective)
        {
            part.SetVariant(PartVariant.Defective, DefectMarkFor(part.Type));
        }
        else if (difficulty.Step >= rushStartStep)
        {
            // 불량과 급한 주문은 한 부품에 겹치지 않는다: 불량이 아닐 때만 급한 주문을 굴린다.
            float rushRate = week != null ? week.RushRate : 1f;
            if (Random.value < rushChance * GameSettings.RushChanceMultiplier * rushRate)
            {
                part.SetVariant(PartVariant.Rush, rushTagSprite);
            }
        }
        lastWasDefective = defective;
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
    // 해금된(unlockStep ≤ 현재 단계) 박자 패턴 중 하나를 무작위로 고르고, 부품 종류는 단계별 비율로 고른다.
    private void FillQueue()
    {
        int step = difficulty.Step;

        SpawnPatternSet.BeatPattern beat = PickBeatPattern(step);
        Debug.Log($"[Pattern] {beat.name}");

        for (int i = 0; i < beat.gaps.Length; i++)
        {
            float gap = beat.gaps[i];

            // 마지막 부품 뒤에는 패턴 사이 쉼을 더한다.
            if (i == beat.gaps.Length - 1) gap += difficulty.RestBeats;

            queue.Enqueue(new QueuedPart { type = patterns.PickPartType(step), gapBeats = gap });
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
        PerfCounters.PartsProcessed++; // 벨트에서 완료하고 퇴장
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
        PerfCounters.PartsProcessed++; // 불량 튕김 또는 선반에서 치움
        PartEject eject = part.gameObject.AddComponent<PartEject>();
        Vector2 velocity = new Vector2(throwDirection * Mathf.Abs(ejectVelocity.x), ejectVelocity.y);
        eject.Init(velocity, ejectGravity, ejectSpin, ejectLifetime);
    }
}
