using System;
using System.Collections.Generic;
using UnityEngine;

// 벨트 끝 더미 (PRD 2.6). 처리하지 못하고 벨트 끝에 닿은 부품이 여기로 떨어져 위로 쌓인다.
// 더미가 capacity개가 되면 라인 정지(Gauge가 알림을 받아 게임을 끝낸다).
// 쌓고 치우는 일만 한다. 어떤 키가 맞는지, 언제 치우는지는 Judge가 정한다.
public class Pile : MonoBehaviour
{
    [SerializeField] private Worker worker;       // 더미 위치(x)와 "노동자가 더미에 있는지"를 알기 위해
    [SerializeField] private Conveyor conveyor;   // 밀린 부품을 벨트 목록에서 넘겨받기 위해

    [Header("더미 (PRD 2.6)")]
    [SerializeField] private int capacity = 5;          // 이 개수가 되면 라인 정지

    [Header("표시 (임시 값)")]
    [SerializeField] private float baseY = -0.6f;       // 맨 아래 부품의 높이 (벨트 윗면, Conveyor.partY와 맞춤)
    [SerializeField] private float stackStep = 0.45f;   // 한 층마다 올라가는 높이 (부품이 살짝 겹쳐 보이게)
    [SerializeField] private float fallDuration = 0.25f; // 벨트 끝에서 더미로 떨어지는 시간 (초)
    [SerializeField] private float maxTilt = 12f;       // 쌓인 부품의 기울기 범위 (도)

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

    // 개수가 바뀔 때마다 한 번 발생한다. 인자는 새 개수.
    public event Action<int> CountChanged;

    // 밀린 부품을 더미 맨 위로 받는다.
    public void Add(Part part)
    {
        conveyor.Release(part);
        part.MarkPile();

        part.transform.SetParent(transform, true);
        part.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-maxTilt, maxTilt));

        stack.Add(part);
        falls.Add(new Fall
        {
            part = part,
            from = part.transform.position,
            to = SlotPosition(stack.Count - 1, part),
            timer = 0f
        });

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

        // 키 순서는 노동자가 더미에 있을 때 맨 위 부품에만 보인다.
        for (int i = 0; i < stack.Count; i++)
        {
            Part part = stack[i];
            part.SetKeysVisible(worker.AtPile && part == Top);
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
        return new Vector3(worker.GetStandX(Worker.PileIndex), baseY + part.YOffset + index * stackStep, 0f);
    }
}
