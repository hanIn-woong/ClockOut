using System;
using System.Collections.Generic;
using UnityEngine;

// 호퍼 (PRD 2.6). 검사 게이트에서 밀려난 미완료 부품이 여기로 떨어져 위로 쌓인다. (클래스 이름은 옛 "더미" 그대로)
// 뚜껑 타이머: 부품이 하나라도 있으면 돌고, lidSeconds가 차면 맨 아래 부품이 떨어진다. 용량을 넘으면 즉시 떨어진다.
// 떨어질 때 Dropped 이벤트를 내고, 목숨을 깎는 일은 Gauge가 맡는다.
// 쌓고 치우고 떨어뜨리는 일만 한다. 어떤 키가 맞는지, 언제 치우는지는 Judge가 정한다.
public class Pile : MonoBehaviour
{
    [SerializeField] private Worker worker;       // 더미 위치(x)와 "노동자가 더미에 있는지"를 알기 위해
    [SerializeField] private Conveyor conveyor;   // 밀린 부품을 벨트 목록에서 넘겨받기 위해
    [SerializeField] private GameRoot gameRoot;   // 근무 중에만 뚜껑 타이머를 센다

    [Header("더미 (PRD 2.6)")]
    [SerializeField] private int capacity = 5;          // 용량. 넘치면 맨 아래 부품이 즉시 떨어진다
    [SerializeField] private float lidSeconds = 8f;     // 뚜껑이 열리기까지의 시간 (초)

    [Header("표시")]
    [SerializeField] private float baseY = -1.725f;     // 맨 아래 부품의 높이 (호퍼 바닥)
    [SerializeField] private float stackStep = 0.28f;   // 한 층마다 올라가는 높이 (부품이 겹쳐 보이게)
    [SerializeField] private float dropLife = 0.5f;     // 떨어지는 부품이 보이는 시간 (초)
    [SerializeField] private float fallDuration = 0.25f; // 벨트 끝에서 더미로 떨어지는 시간 (초)

    // 아래에서 위로 쌓인 순서. 마지막이 맨 위(작업 대상).
    private readonly List<Part> stack = new List<Part>();

    private struct Fall
    {
        public Part part;
        public Vector3 from;
        public Vector3 to;
        public float timer;
    }

    private readonly List<Fall> falls = new List<Fall>();

    public int Capacity => capacity;
    public int Count => stack.Count;
    public Part Top => stack.Count > 0 ? stack[stack.Count - 1] : null;

    // 뚜껑 타이머 (게이지 연출이 읽는다)
    public float LidTimer { get; private set; }
    public float LidSeconds => lidSeconds;

    public bool Contains(Part part) => stack.Contains(part);

    // 부품이 호퍼로 들어올 때 / 호퍼 아래로 떨어질 때(인자는 떨어진 위치) 발생한다.
    public event Action Added;
    public event Action<Vector3> Dropped;

    // 개수가 바뀔 때마다 한 번 발생한다. 인자는 새 개수.
    public event Action<int> CountChanged;

    // 밀린 부품을 더미 맨 위로 받는다.
    public void Add(Part part)
    {
        conveyor.Release(part);
        part.MarkPile();

        part.transform.SetParent(transform, true);
        // 기울어진 모양은 Part가 더미 그림으로 바꿔 보여 주므로 여기서 회전하지 않는다.
        part.transform.rotation = Quaternion.identity;

        stack.Add(part);
        falls.Add(new Fall
        {
            part = part,
            from = part.transform.position,
            to = SlotPosition(stack.Count - 1, part),
            timer = 0f
        });

        Added?.Invoke();
        CountChanged?.Invoke(stack.Count);

        // 용량 초과: 맨 아래 부품이 즉시 떨어진다 (타이머는 그대로).
        if (stack.Count > capacity) DropBottom();
    }

    // 맨 아래 부품이 뚜껑 밑으로 떨어져 사라진다. 목숨을 깎는 것은 Dropped를 받는 쪽(Gauge)이다.
    private void DropBottom()
    {
        Part bottom = stack[0];
        stack.RemoveAt(0);
        for (int i = falls.Count - 1; i >= 0; i--)
        {
            if (falls[i].part == bottom) falls.RemoveAt(i);
        }

        bottom.SetKeysVisible(false);
        bottom.SetTargeted(false);
        bottom.transform.SetParent(null, true);
        Vector3 at = bottom.transform.position;
        bottom.gameObject.AddComponent<PartEject>().Init(Vector2.zero, -25f, 0f, dropLife);

        // 위 부품들이 한 칸씩 내려앉는다.
        for (int i = 0; i < stack.Count; i++)
        {
            if (!IsFalling(stack[i])) stack[i].transform.position = SlotPosition(i, stack[i]);
        }

        Debug.Log("[Pile] 부품이 호퍼 밖으로 떨어짐");
        Dropped?.Invoke(at);
        CountChanged?.Invoke(stack.Count);
    }

    // 처리를 끝낸 부품을 더미에서 뺀다. 오브젝트는 Judge가 Conveyor.Eject로 던져 버린다.
    public void Remove(Part part)
    {
        if (!stack.Remove(part)) return;

        for (int i = falls.Count - 1; i >= 0; i--)
        {
            if (falls[i].part == part) falls.RemoveAt(i);
        }

        // 아래 칸이 비면 위 부품이 내려앉도록 위치를 다시 맞춘다 (보통은 맨 위를 빼므로 바뀌지 않는다).
        for (int i = 0; i < stack.Count; i++)
        {
            if (!IsFalling(stack[i])) stack[i].transform.position = SlotPosition(i, stack[i]);
        }

        CountChanged?.Invoke(stack.Count);
    }

    private void Update()
    {
        AnimateFalls();
        UpdateLid();

        // 키 순서는 노동자가 더미에 있을 때 맨 위 부품에만 보인다.
        for (int i = 0; i < stack.Count; i++)
        {
            Part part = stack[i];
            part.SetKeysVisible(worker.AtPile && part == Top);
        }
    }

    // 호퍼에 부품이 있는 동안만 타이머가 돈다. 비면 0으로 돌아간다. 시간은 Time.deltaTime이라 일시정지에 멈춘다.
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

    // 떨어지는 동안 점점 빨라지게(t²) 움직인다.
    private void AnimateFalls()
    {
        for (int i = falls.Count - 1; i >= 0; i--)
        {
            Fall fall = falls[i];
            fall.timer += Time.deltaTime;

            float t = Mathf.Clamp01(fall.timer / fallDuration);
            fall.part.transform.position = Vector3.Lerp(fall.from, fall.to, t * t);

            if (t >= 1f) falls.RemoveAt(i);
            else falls[i] = fall;
        }
    }

    private bool IsFalling(Part part)
    {
        foreach (Fall fall in falls)
        {
            if (fall.part == part) return true;
        }
        return false;
    }

    private Vector3 SlotPosition(int index, Part part)
    {
        // 층마다 좌우로 1픽셀씩 어긋나게 쌓는다 (PRD 2.5). 1픽셀 = 1/30 unit.
        float jitter = ((index % 3) - 1) / 30f;
        return new Vector3(worker.GetStandX(Worker.PileIndex) + jitter, baseY + part.YOffset + index * stackStep, 0f);
    }
}
