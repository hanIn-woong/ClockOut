using TMPro;
using UnityEngine;

// 부품의 상태 (PRD 2.5).
// Waiting 대기 / InProgress 작업 중(키를 하나 이상 맞게 입력) / Done 완료 / Pile 더미(미완료로 벨트 끝에 닿음)
public enum PartState { Waiting, InProgress, Done, Pile }

// 벨트 위 부품 하나. 종류, 키 순서와 진행, 상태, 상태에 따른 겉모습만 가진다.
// 이동은 Conveyor가 모든 부품을 한꺼번에 처리한다 (부품마다 Update를 두지 않음).
// 키가 맞는지 판단하는 규칙(판정)은 Judge가 맡고, 여기서는 "한 칸 진행"만 처리한다.
public class Part : MonoBehaviour
{
    [SerializeField] private PartType type;
    [SerializeField] private PartData data; // 키 개수 (PRD 2.3)
    // 그림 바닥을 벨트 윗면에 맞추기 위한 y 보정. 스프라이트 피벗이 가운데가 아닌 모양(삼각형)에 쓴다.
    [SerializeField] private float yOffset = 0f;
    [SerializeField] private Color doneColor = new Color(0.5f, 0.5f, 0.5f); // 완료 색 (PRD 5장). 기본 색(밝은 회색)보다 어둡게
    [SerializeField] private Color progressKeyColor = new Color(1f, 0.82f, 0.2f); // 입력한 키에 켜지는 색 (임시 강조색)
    [SerializeField] private float outlineScale = 1.25f; // 대상 테두리: 스프라이트를 이만큼 키워 뒤에 깐다

    private SpriteRenderer body;
    private SpriteRenderer outline; // 작업 대상 표시 (PRD 2.4)
    private TMP_Text label;
    private Color originalColor;
    private WorkKey[] sequence;
    private int progress; // 지금까지 맞게 입력한 키 개수

    // 키 순서를 보일지 여부. 노동자가 선 구역의 부품만 보이도록 Conveyor가 매 프레임 정해 준다.
    private bool keysVisible;

    public PartType Type => type;
    public float YOffset => yOffset;
    public PartState State { get; private set; } = PartState.Waiting;

    // 이 부품에서 실수가 한 번이라도 있었는지. 완료 때 Good/Perfect를 가른다 (PRD 2.7).
    public bool HadMistake { get; private set; }

    public int KeyCount => sequence.Length;
    public int Progress => progress;
    public WorkKey NextKey => sequence[progress]; // 완료된 부품에서는 쓰지 않는다
    public bool IsComplete => progress >= sequence.Length;

    private void Awake()
    {
        // 변형 프리팹(Gear, Spring)도 같은 구조이므로 코드에서 찾는다.
        body = GetComponent<SpriteRenderer>();
        label = GetComponentInChildren<TMP_Text>();
        originalColor = body.color;

        MakeOutline();
        MakeSequence();
        RefreshLabel();
        if (label != null) label.gameObject.SetActive(false); // 구역에 들어오기 전에는 숨김
    }

    // 키 순서 표시를 켜고 끈다. 완료된 부품은 켜도 계속 숨긴다.
    public void SetKeysVisible(bool visible)
    {
        if (keysVisible == visible) return;
        keysVisible = visible;
        if (label != null) label.gameObject.SetActive(visible && State != PartState.Done);
    }

    // 같은 스프라이트를 조금 키워 부품 뒤에 깔면 테두리처럼 보인다. 프리팹을 고치지 않고 코드로 만든다.
    // 스프라이트 중심이 피벗과 다른 모양(삼각형)도 테두리가 고르게 보이도록 위치를 보정한다.
    private void MakeOutline()
    {
        GameObject go = new GameObject("Outline");
        go.transform.SetParent(transform, false);
        go.transform.localScale = new Vector3(outlineScale, outlineScale, 1f);
        go.transform.localPosition = (Vector3)(-(outlineScale - 1f) * (Vector2)body.sprite.bounds.center);

        outline = go.AddComponent<SpriteRenderer>();
        outline.sprite = body.sprite;
        outline.color = progressKeyColor;
        outline.sortingLayerID = body.sortingLayerID;
        outline.sortingOrder = body.sortingOrder - 1;
        outline.enabled = false;
    }

    // 작업 대상일 때 테두리를 켠다. 완료된 부품은 켜지지 않는다.
    public void SetTargeted(bool targeted)
    {
        outline.enabled = targeted && State != PartState.Done;
    }

    // 생성될 때 A·S·D 중에서 키 개수만큼 무작위로 키 순서를 정한다 (PRD 2.3).
    private void MakeSequence()
    {
        int count = 1;
        if (data != null) count = data.KeyCount;
        else Debug.LogError($"[Part] {name}: PartData가 연결되지 않았습니다. 키 1개로 처리합니다.", this);

        sequence = new WorkKey[count];
        for (int i = 0; i < count; i++)
        {
            sequence[i] = (WorkKey)Random.Range(0, 3);
        }
    }

    // 키 하나를 맞게 입력했을 때 호출한다. 마지막 키까지 맞추면 완료가 된다.
    public void AdvanceKey()
    {
        if (State == PartState.Done || IsComplete) return;

        progress++;
        if (IsComplete)
        {
            MarkDone();
        }
        else
        {
            // 더미 부품은 상태가 Pile인 채로 진행만 기록한다.
            if (State == PartState.Waiting) State = PartState.InProgress;
            RefreshLabel();
        }
    }

    // 실수: 이 부품의 진행을 처음부터 다시 시작한다 (PRD 2.4).
    public void ResetProgress()
    {
        if (State == PartState.Done) return;

        progress = 0;
        HadMistake = true;
        if (State == PartState.InProgress) State = PartState.Waiting; // 더미 부품은 Pile 유지
        RefreshLabel();
    }

    // 완료: 회색으로 바뀌고 키 글자를 숨긴다. 완료되기 전 상태(대기·작업 중·더미)에서만 바뀐다.
    public void MarkDone()
    {
        if (State == PartState.Done) return;
        State = PartState.Done;
        progress = sequence.Length;
        outline.enabled = false;
        body.color = doneColor;
        if (label != null) label.gameObject.SetActive(false);
    }

    // 처리하지 못하고 벨트 끝에 닿음(밀림): 더미로 넘어간다. 어둡게 칠하고 테두리를 끈다.
    // 위치·기울기는 Pile이 정한다. 완료 전(대기·작업 중)일 때만 바뀐다.
    public void MarkPile()
    {
        if (State != PartState.Waiting && State != PartState.InProgress) return;
        State = PartState.Pile;
        outline.enabled = false;
        body.color = new Color(originalColor.r * 0.5f, originalColor.g * 0.5f, originalColor.b * 0.5f, originalColor.a);
    }

    // 키 순서를 "A S D" 형태로 표시한다. 이미 입력한 키는 강조색으로 켠다.
    private void RefreshLabel()
    {
        if (label == null) return;

        string hex = ColorUtility.ToHtmlStringRGB(progressKeyColor);
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < sequence.Length; i++)
        {
            if (i > 0) text.Append(' ');
            if (i < progress) text.Append($"<color=#{hex}>{sequence[i]}</color>");
            else text.Append(sequence[i]);
        }
        label.text = text.ToString();
    }
}
