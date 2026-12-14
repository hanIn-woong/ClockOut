using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// 부품의 상태 (PRD 2.5).
// Waiting 대기 / InProgress 작업 중(키를 하나 이상 맞게 입력) / Done 완료 / Pile 더미(미완료로 벨트 끝에 닿음)
public enum PartState { Waiting, InProgress, Done, Pile }

// 부품의 변형 (docs/spec-sub-content.md). Normal 평범 / Defective 불량(손대지 말고 흘려보냄) / Rush 급한 주문(점수 2배)
public enum PartVariant { Normal, Defective, Rush }

// 벨트 위 부품 하나. 종류, 키 순서와 진행, 상태, 상태에 따른 겉모습만 가진다.
// 이동은 Conveyor가 모든 부품을 한꺼번에 처리한다 (부품마다 Update를 두지 않음).
// 키가 맞는지 판단하는 규칙(판정)은 Judge가 맡고, 여기서는 "한 칸 진행"만 처리한다.
public class Part : MonoBehaviour
{
    [SerializeField] private PartType type;
    [SerializeField] private PartData data; // 키 개수 (PRD 2.3)
    // 그림 바닥을 벨트 윗면에 맞추기 위한 y 보정. 스프라이트 피벗이 가운데가 아닌 모양(삼각형)에 쓴다.
    [SerializeField] private float yOffset = 0f;
    [Header("도트 그림 (색 변경·크기 변경 없이 그림을 바꿔 끼운다)")]
    [SerializeField] private Sprite doneSprite;    // 완료: 조립된 모양
    [SerializeField] private Sprite pileSprite;    // 더미: 기울어진 모양 (회전 대신 별도 그림)
    [SerializeField] private Sprite outlineSprite; // 작업 대상 테두리 (강조색, 본체보다 1픽셀 크다)
    [SerializeField] private Color progressKeyColor = new Color(0.91f, 0.64f, 0.24f); // 입력한 키에 켜지는 강조색 #E8A33D

    [SerializeField] private Color dimKeyColor = new Color(0.541f, 0.541f, 0.541f); // 작업 대상이 아닌 부품의 키 글자 #8A8A8A (팔레트 3단계)

    private bool isTargeted; // 지금 작업 대상인가 (Judge가 SetTargeted로 알려 준다)
    private SpriteRenderer body;
    private SpriteRenderer outline; // 작업 대상 표시 (PRD 2.4)
    private SpriteRenderer variantMark; // 불량 금 표식, 급한 주문 꼬리표 (일반 부품에는 없음)
    private Sprite baseSprite;          // 끼이기 전 원래 그림 (SetJammed가 되돌릴 때 쓴다)
    private Sprite normalSprite;        // 생성 때의 미완료 그림 (완료가 취소될 때 되돌린다)
    private TMP_Text label;
    private const string doneKeyColorHex = "6A6A6A"; // 패드에서 입력을 마친 키 (회색)
    private WorkKey[] sequence;
    private int progress; // 지금까지 맞게 입력한 키 개수

    // 키 순서를 보일지 여부. 노동자가 선 구역의 부품만 보이도록 Conveyor가 매 프레임 정해 준다.
    private bool keysVisible;

    public PartType Type => type;
    public float YOffset => yOffset;
    public PartState State { get; private set; } = PartState.Waiting;
    public PartVariant Variant { get; private set; } = PartVariant.Normal;

    // 벨트 위에서 완료 판정을 받았을 때의 기록. 완료가 취소될 때 점수·집계를 되돌리는 데 쓴다 (Judge와 ScoreKeeper가 채운다).
    public JudgeResult Grade { get; set; }
    public bool GradedAsRush { get; set; }
    public int AwardedPoints { get; set; }

    // 완료가 취소되었다 (끼였다 빼냈더니 불량이 됨). 점수·결과·목표 집계가 받아서 되돌린다.
    public static event System.Action<Part> Revoked;

    // 부품 끼임으로 멈춰 선 부품인가(끼인 부품과 줄 선 부품). 멈춘 동안은 키 글자를 숨기고 작업 대상에서 빠진다 (Judge가 본다).
    public bool IsStuck { get; private set; }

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
        normalSprite = body.sprite;
        label = GetComponentInChildren<TMP_Text>();

        MakeOutline();
        MakeSequence();
        RefreshLabel();
        if (label != null) label.gameObject.SetActive(false); // 구역에 들어오기 전에는 숨김
    }

    // 장치가 바뀌면(키보드 ↔ 패드) 키 글자를 다시 그린다.
    private void OnEnable()
    {
        WorkerInput.LabelsChanged += RefreshLabel;
        RefreshLabel();
    }

    private void OnDisable()
    {
        WorkerInput.LabelsChanged -= RefreshLabel;
    }

    public void SetStuck(bool stuck)
    {
        if (IsStuck == stuck) return;
        IsStuck = stuck;
        if (label == null) return;
        label.gameObject.SetActive(!stuck && keysVisible && State != PartState.Done);
    }

    // 변형을 정하고 표식 그림을 부품 위에 얹는다. 키 글자는 그대로 보인다 (읽고 판단하게 하려는 것).
    // 이미 표식이 있으면 먼저 지운다 (급한 주문 꼬리표가 불량으로 바뀔 때 꼬리표가 떨어진다).
    public void SetVariant(PartVariant variant, Sprite markSprite)
    {
        Variant = variant;
        if (variantMark != null)
        {
            Destroy(variantMark.gameObject);
            variantMark = null;
        }
        if (variant == PartVariant.Normal || markSprite == null) return;

        GameObject go = new GameObject("VariantMark");
        go.transform.SetParent(transform, false);
        variantMark = go.AddComponent<SpriteRenderer>();
        variantMark.sprite = markSprite;
        variantMark.sortingLayerID = body.sortingLayerID;
        variantMark.sortingOrder = body.sortingOrder + 1;
    }

    // 부품 끼임 (docs/spec-jam-extend.md REV-3): 끼면 기울어진 그림(pileSprite)으로 바꾸고, 빼내면 원래 그림으로 되돌린다.
    // 스프라이트 회전은 도트 규칙에 어긋나 기울어진 그림을 따로 쓴다. 표식·테두리는 똑바로 선 그림 기준이라 끼인 동안 숨긴다.
    public void SetJammed(bool jammed)
    {
        if (jammed)
        {
            baseSprite = body.sprite;
            if (pileSprite != null) body.sprite = pileSprite;
            outline.enabled = false;
        }
        else if (baseSprite != null)
        {
            body.sprite = baseSprite;
        }
        if (variantMark != null) variantMark.enabled = !jammed;
    }

    // 키 순서 표시를 켜고 끈다. 완료된 부품은 켜도 계속 숨긴다.
    public void SetKeysVisible(bool visible)
    {
        if (keysVisible == visible) return;
        keysVisible = visible;
        if (label != null) label.gameObject.SetActive(visible && State != PartState.Done && !IsStuck);
    }

    // 테두리 그림을 부품 뒤에 깐다. 크기를 키우지 않고 처음부터 1픽셀 큰 별도 그림을 쓴다 (도트 규칙).
    private void MakeOutline()
    {
        GameObject go = new GameObject("Outline");
        go.transform.SetParent(transform, false);

        outline = go.AddComponent<SpriteRenderer>();
        outline.sprite = outlineSprite;
        outline.sortingLayerID = body.sortingLayerID;
        outline.sortingOrder = body.sortingOrder - 1;
        outline.enabled = false;
    }

    // 작업 대상일 때 테두리를 켠다. 완료된 부품은 켜지지 않는다.
    // 대상 여부가 바뀌면 키 글자 색도 다시 그린다 (대상만 밝게, 나머지는 흐리게 - docs/spec-readability-extend.md RDB-1).
    public void SetTargeted(bool targeted)
    {
        outline.enabled = targeted && State != PartState.Done;
        if (isTargeted == targeted) return;
        isTargeted = targeted;
        RefreshLabel();
    }

    // 생성될 때 작업 키 1·2·3 중에서 키 개수만큼 무작위로 키 순서를 정한다 (PRD 2.3).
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
        if (doneSprite != null) body.sprite = doneSprite;
        if (label != null) label.gameObject.SetActive(false);
    }

    // 완료 취소: 처리를 마친 부품이 끼였다 빼내며 불량이 되면 "처리하지 않은 부품"으로 돌아간다.
    // 키 진행과 실수 기록을 지우고 원래 그림으로 되돌린다. 그 뒤로는 일반 불량품과 똑같이 다룬다.
    public void RevokeDone()
    {
        if (State != PartState.Done) return;

        State = PartState.Waiting;
        progress = 0;
        HadMistake = false;
        if (normalSprite != null) body.sprite = normalSprite;
        RefreshLabel();
        if (label != null) label.gameObject.SetActive(keysVisible && !IsStuck);
        Revoked?.Invoke(this);
    }

    // 처리하지 못하고 게이트에 닿음(밀림): 대기 선반으로 넘어간다. 그림은 그대로이고, 선반 레일(7) 뒤인 6에 그린다.
    // 대상 테두리와 키 글자는 레일보다 앞(9)에 그린다. 위치는 Pile이 정한다. 완료 전(대기·작업 중)일 때만 바뀐다.
    public void MarkPile()
    {
        if (State != PartState.Waiting && State != PartState.InProgress) return;
        State = PartState.Pile;
        outline.enabled = false;
        body.sortingOrder = 6;
        if (variantMark != null) variantMark.sortingOrder = 7;
        outline.sortingOrder = 9;
        if (label is TextMeshPro world) world.sortingOrder = 9;
    }

    // 선반 바닥이 열려 폐기 호퍼로 떨어짐: 어둡고 기울어진 별도 그림으로 바꾸고 호퍼 유리창 안(4)에 그린다.
    public void MarkDiscarded()
    {
        outline.enabled = false;
        if (pileSprite != null) body.sprite = pileSprite;
        body.sortingOrder = 4;
        if (variantMark != null) variantMark.sortingOrder = 5;
        if (label != null) label.gameObject.SetActive(false);
    }

    // 불량으로 걸러져 호퍼에 들어감: 불량이 한눈에 보이도록 금 간 원래 그림 그대로 호퍼 유리창 안(4)에 그린다. 미처리 부품(기울어진 어두운 그림)과 구분된다.
    public void MarkRejected()
    {
        outline.enabled = false;
        body.sortingOrder = 4;
        if (variantMark != null) variantMark.sortingOrder = 5;
        if (label != null) label.gameObject.SetActive(false);
    }

    // 키보드 글자에는 태그가 없으므로 그대로 쓰고, 패드 글자(색 태그 있음)만 Regex로 태그를 벗긴다.
    private static string StripTags(string key) => key.IndexOf('<') < 0 ? key : Regex.Replace(key, "<[^>]+>", "");

    // 키 순서를 "A S D"(패드는 "X Y B") 형태로 표시한다. 이미 입력한 키는 강조색으로 켠다.
    // 글자는 WorkerInput이 지금 쓰는 장치에 맞춰 알려 준다.
    private void RefreshLabel()
    {
        if (label == null) return;

        string hex = ColorUtility.ToHtmlStringRGB(progressKeyColor);
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < sequence.Length; i++)
        {
            if (i > 0) text.Append(' '); // 키보드·패드 모두 키 사이를 띄운다
            string key = WorkerInput.GetLabel(sequence[i]);
            if (!isTargeted)
            {
                // 작업 대상이 아니면 입력 여부와 상관없이 글자 전체를 흐린 색 하나로 그린다 (진행은 그대로 남음).
                text.Append($"<color=#{ColorUtility.ToHtmlStringRGB(dimKeyColor)}>{StripTags(key)}</color>");
            }
            else if (i < progress)
            {
                // 패드 글자는 이미 색 태그가 있어서, 태그를 벗기고 회색으로 눌러 "입력함"을 나타낸다.
                if (WorkerInput.IsPad) text.Append($"<color=#{doneKeyColorHex}>{StripTags(key)}</color>");
                else text.Append($"<color=#{hex}>{key}</color>");
            }
            else text.Append(key);
        }
        label.text = text.ToString();
    }
}
