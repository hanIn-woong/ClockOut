using System;
using UnityEngine;

// 판정 결과 종류. 게이지·점수·화면 표시는 Judged 이벤트를 받아서 처리한다.
// Perfect / Great / Good: 완료 등급. 마지막 키를 누른 순간 부품이 판정선(구역 가운데)에 얼마나 가까운지로 정한다.
//   실수가 있었던 부품은 타이밍과 관계없이 Good이다.
//   판정 창은 키 개수와 난이도에 따라 넓어지거나 좁아진다.
// RushLate: 급한 주문 부품을 처리 못 하고 벨트 끝에 닿음(지연). 선반으로 간다 (일반 밀림과 같고 글자만 "지연")
// Rejected: 불량 부품을 건드리지 않고 흘려보내 게이트가 걸러 냄(선별)
// Mistake: 틀린 키 (불량 부품에 키를 누른 것도 실수) / Pushed: 처리 못 하고 벨트 끝에 닿음(밀림) / Cleared: 선반 부품을 처리해서 치움 (등급 없음)
// (새 값은 맨 뒤에 붙인다. 순서를 바꾸면 기존 직렬화 값이 어긋날 수 있다.)
public enum JudgeResult { Perfect, Good, Mistake, Pushed, Cleared, Great, Rejected, RushLate }

// 작업 구역 방식 판정 (PRD 2.4).
// 노동자가 선 구역의 부품 중 가장 앞선 미완료 부품이 작업 대상이고, 키를 맞게 누르면 그 부품에 고정된다.
// 노동자가 선반 작업 위치에 있으면 대기 선반 맨 아래(가장 오래된) 부품이 작업 대상이다 (PRD 2.4).
// 부품을 움직이거나 생성하지 않는다. 부품의 진행·상태는 Part가 기록하고, 여기서는 규칙만 적용한다.
public class Judge : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Conveyor conveyor;
    [SerializeField] private WorkerInput workerInput;
    [SerializeField] private Worker worker;
    [SerializeField] private Pile pile;
    [SerializeField] private Difficulty difficulty; // 거리 오차를 시간 오차로 바꿀 때 벨트 속도를 쓴다

    [Header("표시 (임시 값)")]
    [SerializeField] private float mistakeTextHeight = 1.0f; // 실수 글자가 노동자 위치에서 떠 있는 높이

    [Header("타이밍 판정 창 (초, 리듬 게임 방식)")]
    // 오차 = 판정선(구역 가운데)까지 거리 ÷ 벨트 속도. 이른 쪽과 늦은 쪽을 똑같이 본다.
    [SerializeField] private float perfectWindow = 0.10f; // 이 안이면 Perfect
    [SerializeField] private float greatWindow = 0.25f;   // 이 안이면 Great, 그 밖(구역 안)은 Good
    // 키가 하나 늘 때마다 창을 넓힌다. 키가 많을수록 글자를 읽고 앞 키를 누를 시간이 판정선 전에 더 필요하다.
    [SerializeField] private float perfectPerKey = 0.02f;
    [SerializeField] private float greatPerKey = 0.03f;

    // 방금 알린 판정이 급한 주문 부품을 벨트 위에서 완료한 것인가. Judged 이벤트 인자는 그대로 두고, 받는 쪽이 이 값을 읽는다.
    public bool LastWasRush { get; private set; }

    // 방금 벨트 위에서 완료 판정을 받은 부품. ScoreKeeper가 얻은 점수를 부품에 적어 둔다 (완료 취소 때 되돌리려고).
    public Part LastPart { get; private set; }

    // 판정 결과가 나올 때마다 한 번 발생한다. 두 번째 인자는 그 부품의 키 개수(점수 계산용).
    public event Action<JudgeResult, int> Judged;

    // 작업 대상에 맞는 키를 누를 때마다 한 번 발생한다 (마지막 키 포함). 키 입력 효과음이 쓴다.
    public event Action KeyHit;

    // 결과와 함께 판정이 난 부품의 위치를 알린다. 판정 글자 표시처럼 위치가 필요한 쪽이 쓴다.
    public event Action<JudgeResult, Vector3> JudgedAt;

    private Part locked;  // 키를 맞게 눌러 고정된 부품 (없으면 null)
    private Part target;  // 지금 작업 대상 (테두리가 켜진 부품)

    private void OnEnable()
    {
        workerInput.KeyPressed += OnKeyPressed;
    }

    private void OnDisable()
    {
        workerInput.KeyPressed -= OnKeyPressed;
    }

    private void Update()
    {
        if (!gameRoot.IsPlaying) return;

        CheckPushed();
        UpdateTarget();
    }

    // 처리되지 않은 부품이 구역4 끝(벨트 끝)에 닿으면 밀림.
    // 뒤에서부터 돌아야 목록이 바뀌어도 순서가 꼬이지 않는다.
    private void CheckPushed()
    {
        for (int i = conveyor.Parts.Count - 1; i >= 0; i--)
        {
            Part part = conveyor.Parts[i];
            if (!IsUnfinished(part)) continue;

            if (part.transform.position.x <= worker.BeltEndX)
            {
                if (locked == part) locked = null;

                // 불량 부품은 선반에 올리지 않고 게이트가 걸러 낸다. 건드리지 않고 흘려보냈으므로 "선별".
                if (part.Variant == PartVariant.Defective)
                {
                    Vector3 rejectPosition = part.transform.position;
                    part.SetTargeted(false);
                    pile.Reject(part); // 호퍼로 날아가 유리창 안에 쌓인다
                    Notify(JudgeResult.Rejected, rejectPosition, part.KeyCount);
                    continue;
                }

                pile.Add(part); // 검사 게이트가 호퍼로 밀어낸다 (벨트 목록에서 호퍼로 넘어감)
                // 밀림 글자는 선반 위에 띄운다.
                Vector3 pilePosition = new Vector3(pile.RackX, part.transform.position.y + 1f, 0f);
                // 급한 주문을 놓치면 "지연": 선반으로 가는 것은 같고 글자만 다르다.
                Notify(part.Variant == PartVariant.Rush ? JudgeResult.RushLate : JudgeResult.Pushed, pilePosition, part.KeyCount);
            }
        }
    }

    // 작업 대상을 정하고, 바뀌었으면 테두리를 옮긴다.
    private void UpdateTarget()
    {
        // 고정된 부품이 완료됐거나 노동자의 구역을 벗어났으면 고정을 푼다. (진행은 부품에 남는다)
        // 호퍼 부품이 뚜껑으로 떨어졌으면 그 부품도 놓는다.
        if (locked != null && locked.State == PartState.Pile && !pile.Contains(locked)) locked = null;
        if (locked != null && (!IsUnfinished(locked) || locked.IsStuck || !worker.IsInZone(locked.transform.position.x)))
        {
            locked = null;
        }

        Part next = locked != null ? locked : (worker.AtPile ? pile.Bottom : FindTarget());
        if (next == target) return;

        if (target != null) target.SetTargeted(false);
        target = next;
        if (target != null) target.SetTargeted(true);
    }

    // 노동자가 선 구역 안의 미완료 부품 중 진행 방향으로 가장 앞선(가장 왼쪽) 부품.
    private Part FindTarget()
    {
        Part best = null;
        float bestFront = float.MinValue;

        foreach (Part part in conveyor.Parts)
        {
            if (!IsUnfinished(part)) continue;
            if (part.IsStuck) continue; // 부품 끼임으로 멈춘 부품은 작업할 수 없다
            float x = part.transform.position.x;
            if (!worker.IsInZone(x)) continue;

            float front = x * conveyor.Direction; // 진행 방향으로 갈수록 커지는 값
            if (front > bestFront)
            {
                best = part;
                bestFront = front;
            }
        }

        return best;
    }

    private void OnKeyPressed(WorkKey key)
    {
        // 이동 중이거나 경직 중에는 작업 키를 무시한다.
        if (!worker.CanWork) return;

        // 작업 대상이 없으면 헛손질이므로 벌점 없이 무시한다.
        if (target == null) return;

        Vector3 position = target.transform.position;

        // 불량 부품은 맞는 키든 틀린 키든 누르는 순간 실수다. 부품은 그 자리에서 튕겨 나간다.
        if (target.Variant == PartVariant.Defective)
        {
            Part bad = target;
            bad.SetTargeted(false);
            locked = null;
            target = null;
            conveyor.Eject(bad, -1);
            worker.Stagger();
            Notify(JudgeResult.Mistake, worker.transform.position + Vector3.up * mistakeTextHeight, bad.KeyCount);
            return;
        }

        // 틀린 키: 그 부품의 진행을 처음부터 다시 하고, 노동자가 잠깐 경직된다.
        if (target.NextKey != key)
        {
            Part part = target;
            part.ResetProgress();
            if (locked == part) locked = null;
            worker.Stagger();
            // 실수 글자는 노동자 위에 띄운다.
            Notify(JudgeResult.Mistake, worker.transform.position + Vector3.up * mistakeTextHeight, part.KeyCount);
            return;
        }

        // 맞는 키: 한 칸 진행하고 그 부품에 고정된다. 마지막 키였다면 완료.
        bool fromPile = target.State == PartState.Pile;
        target.AdvanceKey();
        locked = target;
        KeyHit?.Invoke();

        if (target.State == PartState.Done)
        {
            if (fromPile)
            {
                // 선반 부품은 등급 없이 치운다: 선반에서 빼고 왼쪽으로 던져 버린다.
                pile.Remove(target);
                conveyor.Eject(target, -1);
                Notify(JudgeResult.Cleared, position, target.KeyCount);
            }
            else
            {
                JudgeResult grade = Grade(target);
                target.Grade = grade;
                target.GradedAsRush = target.Variant == PartVariant.Rush;
                LastPart = target;
                Notify(grade, position, target.KeyCount, target.GradedAsRush);
            }
            locked = null;
            target = null; // 같은 프레임에 키가 더 들어와도 완료된 부품을 건드리지 않게 비운다. 다음 대상은 UpdateTarget이 고른다.
        }
    }

    // 완료 등급: 마지막 키를 누른 순간 부품이 판정선(노동자가 선 구역의 가운데)에서 몇 초 떨어져 있는지로 정한다.
    // 거리를 시간으로 바꾸는 이유: 벨트 속도가 단계·난이도마다 달라도 같은 판정 창을 쓰기 위해서다.
    private JudgeResult Grade(Part part)
    {
        if (part.HadMistake) return JudgeResult.Good;

        float distance = Mathf.Abs(part.transform.position.x - worker.GetStandX(worker.ZoneIndex));
        float offset = distance / difficulty.Speed;

        float perfect = Window(perfectWindow, perfectPerKey, part.KeyCount);
        float great = Window(greatWindow, greatPerKey, part.KeyCount);

        if (offset <= perfect) return JudgeResult.Perfect;
        if (offset <= great) return JudgeResult.Great;
        return JudgeResult.Good;
    }

    // 판정 창(초) = (기본 + 키당 추가 × (키 개수 - 1)) × 난이도 배율
    private static float Window(float baseWindow, float perKey, int keyCount)
    {
        return (baseWindow + perKey * (keyCount - 1)) * GameSettings.JudgeWindowMultiplier;
    }

    // 아직 처리 중인 부품인가: 대기, 작업 중, 더미. 완료된 부품은 대상이 아니다.
    // (벨트 위 부품 목록에는 더미 부품이 없으므로, 밀림 확인과 구역 대상 찾기에는 영향이 없다.)
    private static bool IsUnfinished(Part part)
    {
        return part.State != PartState.Done;
    }

    private void Notify(JudgeResult result, Vector3 position, int keyCount, bool rush = false)
    {
        LastWasRush = rush;
        // [임시 확인용] 판정 결과를 Console로 확인한다.
        Debug.Log($"[Judge] {result} (키 {keyCount}개)");
        Judged?.Invoke(result, keyCount);
        JudgedAt?.Invoke(result, position);
    }
}
