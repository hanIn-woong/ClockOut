using TMPro;
using UnityEngine;

// 부품의 상태 (PRD 2.1.1).
// Waiting 대기: 판정 대상 / Done 완료: Perfect·Good로 처리됨 / Missed 놓침: 처리 없이 지나감
// 튕김(실수)은 부품이 벨트 목록에서 빠져 PartEject가 맡으므로 여기에는 상태로 두지 않는다.
public enum PartState { Waiting, Done, Missed }

// 벨트 위 부품 하나. 종류와 상태, 상태에 따른 겉모습만 가진다.
// 이동은 Conveyor가 모든 부품을 한꺼번에 처리한다 (부품마다 Update를 두지 않음).
public class Part : MonoBehaviour
{
    [SerializeField] private PartType type;
    // 그림 바닥을 벨트 윗면에 맞추기 위한 y 보정. 스프라이트 피벗이 가운데가 아닌 모양(삼각형)에 쓴다.
    [SerializeField] private float yOffset = 0f;
    [SerializeField] private Color doneColor = new Color(0.5f, 0.5f, 0.5f); // 완료 색 (PRD 5장). 기본 색(밝은 회색)보다 어둡게

    private SpriteRenderer body;
    private TMP_Text label;
    private Color originalColor;

    public PartType Type => type;
    public float YOffset => yOffset;
    public PartState State { get; private set; } = PartState.Waiting;

    private void Awake()
    {
        // 변형 프리팹(Gear, Spring)도 같은 구조이므로 코드에서 찾는다.
        body = GetComponent<SpriteRenderer>();
        label = GetComponentInChildren<TMP_Text>();
        originalColor = body.color;
    }

    // Perfect·Good로 처리됨: 회색으로 바뀌고 키 글자를 숨긴다. 대기 상태일 때만 바뀐다.
    public void MarkDone()
    {
        if (State != PartState.Waiting) return;
        State = PartState.Done;
        body.color = doneColor;
        if (label != null) label.gameObject.SetActive(false);
    }

    // 처리하지 못하고 지나감: 원래 색을 어둡게 한다 (글자는 유지). 대기 상태일 때만 바뀐다.
    public void MarkMissed()
    {
        if (State != PartState.Waiting) return;
        State = PartState.Missed;
        body.color = new Color(originalColor.r * 0.5f, originalColor.g * 0.5f, originalColor.b * 0.5f, originalColor.a);
    }
}
