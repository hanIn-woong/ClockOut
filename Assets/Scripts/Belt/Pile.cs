using System;
using System.Collections.Generic;
using UnityEngine;

// 대기 선반 + 폐기 호퍼 (PRD 2.6). (클래스 이름은 옛 "더미" 그대로)
// - 검사 게이트에서 넘어온 미완료 부품은 선반 맨 위에 포물선으로 올라가 위로 쌓인다.
// - 처리 순서는 맨 아래(가장 오래된) 부품부터. 처리하면 사라지고 위 부품이 한 칸씩 내려온다.
// - 바닥 덮개 타이머: 선반에 부품이 있으면 돌고, lidSeconds가 차면 맨 아래 부품이 아래 폐기 호퍼로 떨어진다.
//   용량을 넘으면 즉시 떨어진다. 떨어진 부품은 호퍼 유리창 안에 쌓여 남는다.
// 떨어질 때 Dropped 이벤트를 내고, 목숨을 깎는 일은 Gauge가 맡는다.
// 쌓고 치우고 떨어뜨리는 일만 한다. 어떤 키가 맞는지, 언제 치우는지는 Judge가 정한다.
public class Pile : MonoBehaviour
{
    [SerializeField] private Worker worker;       // 선반 작업 위치(x)와 "노동자가 선반 앞에 있는지"를 알기 위해
    [SerializeField] private Conveyor conveyor;   // 밀린 부품을 벨트 목록에서 넘겨받기 위해
    [SerializeField] private GameRoot gameRoot;   // 근무 중에만 덮개 타이머를 센다

    [Header("선반 (PRD 2.6)")]
    [SerializeField] private int capacity = 5;          // 용량. 넘치면 맨 아래 부품이 즉시 떨어진다
    [SerializeField] private float lidSeconds = 8f;     // 바닥 덮개가 열리기까지의 시간 (초)

    [Header("선반 위 부품 배치 (1px = 1/30 unit)")]
    [SerializeField] private float rackX = -7.3f;       // 선반 중심 x
    [SerializeField] private float rackBaseY = -1.4f;   // 맨 아래 부품의 중심 y (바닥이 벨트 윗면 +1px)
    [SerializeField] private float stackStep = 0.3f;    // 한 칸 높이 (9px)
    [SerializeField] private float flightSeconds = 0.3f; // 게이트에서 선반 맨 위로 올라가는 시간
    [SerializeField] private float flightArc = 0.6f;     // 포물선 높이
    [SerializeField] private float slideSeconds = 0.15f; // 아래 칸이 비어 내려앉는 시간
    [SerializeField] private float stepSeconds = 0.08f;  // 날아가고 떨어지는 움직임을 이 간격마다 뚝뚝 끊어서 보여 준다 (계단식, 0이면 부드럽게). 칸 이동(Slide)에는 쓰지 않는다

    [Header("폐기 호퍼 안 부품 배치")]
    [SerializeField] private float hopperX = -7.3f;
    [SerializeField] private float hopperBaseY = -3.4667f; // 맨 아래 칸 중심 y
    [SerializeField] private float hopperStep = 0.2333f;   // 한 칸 높이 (7px)
    [SerializeField] private float dropSeconds = 0.3f;     // 선반에서 호퍼로 떨어지는 시간
    [SerializeField] private float rejectSeconds = 0.5f;   // 게이트에서 걸러진 불량이 호퍼로 날아가는 시간
    [SerializeField] private float rejectArc = 0.3f;       // 그때의 포물선 높이

    [Header("폐기 호퍼 비우기")]
    [SerializeField] private float hopperStaySeconds = 6f; // 호퍼 안에 머무는 시간. 지나면 가장 오래된 부품부터 아래로 빠져나간다
    [SerializeField] private float exitGapSeconds = 0.3f;  // 연달아 빠져나갈 때 최소 간격
    [SerializeField] private float exitSeconds = 0.4f;     // 아래로 빠져나가는 시간
    [SerializeField] private float exitY = -4.9f;          // 이 높이까지 내려가면 화면 밖이라 지운다

    // 아래에서 위로 쌓인 순서. 0번이 맨 아래(작업 대상).
    private readonly List<Part> stack = new List<Part>();
    private readonly List<Part> discarded = new List<Part>(); // 폐기 호퍼 안 (오래된 순서, 시간이 지나면 아래로 빠져나감)
    private readonly List<float> discardedAge = new List<float>(); // discarded와 같은 순서, 호퍼에 들어온 뒤 지난 시간
    private float sinceExit = 999f;

    private enum MoveKind { Flight, Slide, Drop, Exit }

    private struct Move
    {
        public Part part;
        public Vector3 from;
        public Vector3 to;
        public float timer;
        public float duration;
        public MoveKind kind;
        public float arc; // Flight 포물선 높이
    }

    private readonly List<Move> moves = new List<Move>();

    public int Capacity => capacity;
    public int Count => stack.Count;
    public float RackX => rackX;

    // 작업 대상은 맨 아래(가장 오래된) 부품
    public Part Bottom => stack.Count > 0 ? stack[0] : null;

    // 덮개 타이머 (게이지 연출이 읽는다)
    public float LidTimer { get; private set; }
    public float LidSeconds => lidSeconds;

    public bool Contains(Part part) => stack.Contains(part);

    // 부품이 선반으로 올라갈 때 / 선반에서 떨어질 때(인자는 떨어진 위치) 발생한다.
    public event Action Added;
    public event Action<Vector3> Dropped;

    // 개수가 바뀔 때마다 한 번 발생한다. 인자는 새 개수.
    public event Action<int> CountChanged;

    // 밀린 부품을 선반 맨 위로 받는다.
    public void Add(Part part)
    {
        conveyor.Release(part);
        part.MarkPile();

        part.transform.SetParent(transform, true);
        part.transform.rotation = Quaternion.identity;

        stack.Add(part);
        StartMove(part, SlotPosition(stack.Count - 1, part), flightSeconds, MoveKind.Flight);

        Added?.Invoke();
        CountChanged?.Invoke(stack.Count);

        // 용량 초과: 맨 아래 부품이 즉시 떨어진다 (타이머는 그대로).
        if (stack.Count > capacity) DropBottom();
    }

    // 불량 부품을 게이트에서 걸러 호퍼로 보낸다. 선반을 거치지 않고, 목숨도 깎지 않는다(Dropped도 내지 않는다).
    public void Reject(Part part)
    {
        conveyor.Release(part);
        part.MarkRejected();

        part.transform.SetParent(transform, true);
        part.transform.rotation = Quaternion.identity;

        StartMove(part, HopperSlot(discarded.Count, part), rejectSeconds, MoveKind.Flight, rejectArc);
        discarded.Add(part);
        discardedAge.Add(0f);
    }

    // 처리를 끝낸 부품을 선반에서 뺀다. 오브젝트는 Judge가 Conveyor.Eject로 던져 버린다.
    public void Remove(Part part)
    {
        if (!stack.Remove(part)) return;
        CancelMove(part);
        Reposition();
        CountChanged?.Invoke(stack.Count);
    }

    // 맨 아래 부품이 바닥 덮개 밑 폐기 호퍼로 떨어진다. 목숨을 깎는 것은 Dropped를 받는 쪽(Gauge)이다.
    private void DropBottom()
    {
        Part bottom = stack[0];
        stack.RemoveAt(0);
        CancelMove(bottom);

        bottom.SetKeysVisible(false);
        bottom.SetTargeted(false);
        bottom.MarkDiscarded();
        Vector3 at = bottom.transform.position;
        StartMove(bottom, HopperSlot(discarded.Count, bottom), dropSeconds, MoveKind.Drop);
        discarded.Add(bottom);
        discardedAge.Add(0f);

        Reposition();

        Debug.Log("[Pile] 부품이 폐기 호퍼로 떨어짐");
        Dropped?.Invoke(at);
        CountChanged?.Invoke(stack.Count);
    }

    private void Update()
    {
        AnimateMoves();
        UpdateLid();
        UpdateHopper();

        // 키 순서는 노동자가 선반 작업 위치에 있을 때 맨 아래 부품에만 보인다.
        for (int i = 0; i < stack.Count; i++)
        {
            stack[i].SetKeysVisible(worker.AtPile && i == 0);
        }
    }

    // 선반에 부품이 있는 동안만 타이머가 돈다. 비면 0으로 돌아간다. 시간은 Time.deltaTime이라 일시정지에 멈춘다.
    private void UpdateLid()
    {
        if (stack.Count == 0)
        {
            LidTimer = 0f;
            return;
        }
        if (!gameRoot.IsPlaying) return;

        LidTimer += Time.deltaTime;
        if (LidTimer >= lidSeconds)
        {
            LidTimer = 0f;
            DropBottom();
        }
    }

    // 호퍼 안 부품은 시간이 지나면 가장 오래된 것부터 아래로 빠져나간다. 시간은 근무 중에만 센다.
    private void UpdateHopper()
    {
        if (!gameRoot.IsPlaying) return;

        sinceExit += Time.deltaTime;
        for (int i = 0; i < discardedAge.Count; i++) discardedAge[i] += Time.deltaTime;

        if (discarded.Count > 0 && discardedAge[0] >= hopperStaySeconds && sinceExit >= exitGapSeconds)
        {
            Part leaving = discarded[0];
            discarded.RemoveAt(0);
            discardedAge.RemoveAt(0);
            sinceExit = 0f;

            CancelMove(leaving);
            Vector3 p = leaving.transform.position;
            StartMove(leaving, new Vector3(p.x, exitY, p.z), exitSeconds, MoveKind.Exit);
            RepositionHopper();
        }
    }

    // 남은 호퍼 부품들을 한 칸씩 내려앉힌다.
    private void RepositionHopper()
    {
        for (int i = 0; i < discarded.Count; i++)
        {
            Part part = discarded[i];
            Vector3 target = HopperSlot(i, part);

            int m = IndexOfMove(part);
            if (m >= 0)
            {
                Move move = moves[m];
                move.to = target;
                moves[m] = move;
            }
            else if ((part.transform.position - target).sqrMagnitude > 0.0001f)
            {
                StartMove(part, target, slideSeconds, MoveKind.Slide);
            }
        }
    }

    // 선반 부품들을 자기 칸으로 보낸다. 이미 이동 중이면 목적지만 바꾸고, 아니면 짧게 내려앉는다.
    private void Reposition()
    {
        for (int i = 0; i < stack.Count; i++)
        {
            Part part = stack[i];
            Vector3 target = SlotPosition(i, part);

            int m = IndexOfMove(part);
            if (m >= 0)
            {
                Move move = moves[m];
                move.to = target;
                moves[m] = move;
            }
            else if ((part.transform.position - target).sqrMagnitude > 0.0001f)
            {
                StartMove(part, target, slideSeconds, MoveKind.Slide);
            }
        }
    }

    private void StartMove(Part part, Vector3 to, float duration, MoveKind kind, float arc = -1f)
    {
        moves.Add(new Move { part = part, from = part.transform.position, to = to, timer = 0f, duration = duration, kind = kind, arc = arc < 0f ? flightArc : arc });
    }

    private void CancelMove(Part part)
    {
        int m = IndexOfMove(part);
        if (m >= 0) moves.RemoveAt(m);
    }

    private int IndexOfMove(Part part)
    {
        for (int i = 0; i < moves.Count; i++)
        {
            if (moves[i].part == part) return i;
        }
        return -1;
    }

    private void AnimateMoves()
    {
        for (int i = moves.Count - 1; i >= 0; i--)
        {
            Move move = moves[i];
            move.timer += Time.deltaTime;
            float t = Mathf.Clamp01(move.timer / move.duration);

            // 계단식: 간격마다 한 번씩만 움직인다. 도트 규칙에 맞게 위치는 1픽셀 격자에 맞춘다. 끝(t = 1)은 정확한 자리로 간다.
            bool stepped = stepSeconds > 0f && move.kind != MoveKind.Slide && t < 1f;
            if (stepped) t = Mathf.Min(1f, Mathf.Floor(move.timer / stepSeconds) * stepSeconds / move.duration);

            Vector3 position;
            switch (move.kind)
            {
                case MoveKind.Flight:
                    // 포물선: 직선 이동에 위로 솟았다 내려오는 높이를 더한다.
                    position = Vector3.Lerp(move.from, move.to, t) + Vector3.up * (move.arc * Mathf.Sin(t * Mathf.PI));
                    break;
                case MoveKind.Drop:
                case MoveKind.Exit:
                    position = Vector3.Lerp(move.from, move.to, t * t); // 점점 빨라지며 떨어진다
                    break;
                default:
                    position = Vector3.Lerp(move.from, move.to, 1f - (1f - t) * (1f - t)); // 미끄러지듯 멈춘다
                    break;
            }
            if (stepped) position = new Vector3(Mathf.Round(position.x * 30f) / 30f, Mathf.Round(position.y * 30f) / 30f, position.z);
            move.part.transform.position = position;

            if (move.timer >= move.duration)
            {
                moves.RemoveAt(i);
                if (move.kind == MoveKind.Exit) Destroy(move.part.gameObject); // 호퍼 아래로 빠져나가 화면 밖
            }
            else moves[i] = move;
        }
    }

    // 선반 i번째 칸(0 = 맨 아래)의 부품 중심. 바닥은 벨트 윗면 +1px에서 시작해 9px씩 올라간다.
    // 그림 아래 투명 여백만큼(part.YOffset) 내려서 부품이 떠 보이지 않게 한다.
    private Vector3 SlotPosition(int index, Part part)
    {
        return new Vector3(rackX, rackBaseY + part.YOffset + index * stackStep, 0f);
    }

    // 폐기 호퍼 j번째 칸. 7px씩 올라가고 좌우로 1px씩 어긋나게 쌓인다 (PRD 2.5).
    private Vector3 HopperSlot(int index, Part part)
    {
        float jitter = ((index % 3) - 1) / 30f;
        return new Vector3(hopperX + jitter, hopperBaseY + part.YOffset + index * hopperStep, 0f);
    }
}
