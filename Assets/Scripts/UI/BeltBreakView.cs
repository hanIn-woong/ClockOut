using TMPro;
using UnityEngine;

// 부품 끼임 표시 (docs/spec-jam-extend.md REV-3). 코드 이름은 옛 이름 BeltBreak 그대로.
// 예고 "!"와 수리 키 안내(예고부터 끝까지), 끼인 부품 들썩임, 기한 다이얼, 수리 게이지(도트 막대), 파편·먼지, 카메라 흔들림.
// 규칙은 BeltBreak가 맡고, 여기서는 그 값을 읽어서 보여 주기만 한다. 오브젝트는 필요할 때 코드로 만들어 둔다.
// 도트 규칙: 회전·크기·색을 부드럽게 바꾸지 않는다. 깜빡임 없이 1픽셀 단위로만 움직인다 (광과민성 안전).
public class BeltBreakView : MonoBehaviour
{
    [SerializeField] private BeltBreak beltBreak;
    [SerializeField] private Worker worker;

    [Header("위치")]
    [SerializeField] private float signY = 1.5f;     // "!"의 높이
    [SerializeField] private float dialY = 1.7f;     // 기한 다이얼 높이
    [SerializeField] private float barY = 1.25f;     // 수리 게이지 막대 높이
    [SerializeField] private float hintY = 2.1f;     // 수리 키 안내 글자 높이
    [SerializeField] private float hintFontSize = 3f;
    [SerializeField] private float fontSize = 4f;
    [SerializeField] private float pixelsPerUnit = 30f;
    [SerializeField] private float shakeInterval = 0.1f; // "!"를 1픽셀 옮기는 간격 (초)

    [Header("그림")]
    [SerializeField] private Sprite[] dialFrames;   // 호퍼 다이얼과 같은 그림: 0~4 바늘 위치 / 5 강조색 바늘
    [SerializeField] private Sprite[] barFrames;    // 0 빈 칸 / 1 찬 칸 (jam_gauge_sheet)
    [SerializeField] private Sprite[] debrisFrames; // 0·1 나사 파편 (jam_debris_sheet)
    [SerializeField] private int barCells = 5;
    [SerializeField] private float dialWarnSeconds = 2f; // 기한이 이만큼 남으면 강조색 바늘

    [Header("끼임 연출")]
    [SerializeField] private float jiggleInterval = 0.15f; // 끼인 부품이 1픽셀 들썩이는 간격
    [SerializeField] private int debrisCount = 2;
    [SerializeField] private Vector2 debrisSpeed = new Vector2(1.5f, 3.5f); // x는 좌우 무작위 폭, y는 위로
    [SerializeField] private float debrisGravity = -14f;
    [SerializeField] private float debrisLife = 0.5f;
    [SerializeField] private float cameraShakeSeconds = 0.15f; // 카메라 1도트 흔들림
    [SerializeField] private float cameraShakeStep = 0.05f;

    private TextMeshPro sign;           // 예고 "!"
    private TextMeshPro hint;           // 수리 키 안내 ("Space 꾹"). 예고부터 수리가 끝날 때까지 보인다
    private SpriteRenderer dial;
    private SpriteRenderer[] bar;
    private float shakeTimer;
    private bool shakeToggle;

    private Part jammed;                // 끼인 부품 (연출 중에만)
    private float jammedBaseY;
    private float jiggleTimer;
    private bool jiggleUp;

    private Transform cam;
    private Vector3 camBase;
    private float camShake;
    private bool camBaseSet;

    private void OnEnable()
    {
        beltBreak.WarningStarted += OnWarningStarted;
        beltBreak.Jammed += OnJammed;
        beltBreak.Broke += OnBroke;
        beltBreak.Repaired += OnRepaired;
        WorkerInput.LabelsChanged += RefreshHint; // 장치가 바뀌면 키 이름도 바꾼다
    }

    private void OnDisable()
    {
        beltBreak.WarningStarted -= OnWarningStarted;
        beltBreak.Jammed -= OnJammed;
        beltBreak.Broke -= OnBroke;
        beltBreak.Repaired -= OnRepaired;
        WorkerInput.LabelsChanged -= RefreshHint;
        StopCameraShake();
    }

    private void Awake()
    {
        sign = MakeText("BeltBreakSign");
        hint = MakeText("BeltBreakHint");
        hint.fontSize = hintFontSize;

        dial = MakeSprite("JamDial", null);
        bar = new SpriteRenderer[barCells];
        for (int i = 0; i < barCells; i++) bar[i] = MakeSprite("JamBar" + i, barFrames.Length > 0 ? barFrames[0] : null);
        if (Camera.main != null) cam = Camera.main.transform;
        Hide();
    }

    private TextMeshPro MakeText(string objectName)
    {
        var go = new GameObject(objectName, typeof(TextMeshPro));
        go.transform.SetParent(transform, false);
        TextMeshPro text = go.GetComponent<TextMeshPro>();
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color32(0xF0, 0xF0, 0xF0, 255);
        text.sortingOrder = 12;
        go.AddComponent<TextShadow>(); // 글자 설정이 끝난 뒤에 붙여야 같은 모양으로 복사된다
        return text;
    }

    private SpriteRenderer MakeSprite(string objectName, Sprite sprite)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 12;
        return sr;
    }

    private void Hide()
    {
        sign.gameObject.SetActive(false);
        hint.gameObject.SetActive(false);
        dial.gameObject.SetActive(false);
        foreach (var cell in bar) cell.gameObject.SetActive(false);
    }

    private void OnWarningStarted(int zone)
    {
        sign.text = "!";
        sign.gameObject.SetActive(true);
        shakeTimer = 0f;
        PlaceSign(zone);

        // 예고부터 미리 고칠 수 있으므로 키 안내와 수리 게이지를 바로 보여 준다 (다이얼은 끼인 뒤에).
        hint.transform.position = new Vector3(worker.GetStandX(zone), hintY, 0f);
        RefreshHint();
        hint.gameObject.SetActive(true);
        ShowBar(zone);
        RefreshGauge();
    }

    private void RefreshHint()
    {
        if (!beltBreak.IsActive) return;
        hint.text = $"{WorkerInput.GetMashLabel()} 꾹";
    }

    // 수리 게이지 막대: 칸 폭(6픽셀) + 1픽셀 간격으로 구역 가운데 정렬
    private void ShowBar(int zone)
    {
        float x = worker.GetStandX(zone);
        float step = (barFrames.Length > 0 ? barFrames[0].rect.width + 1f : 7f) / pixelsPerUnit;
        float start = x - step * (barCells - 1) * 0.5f;
        for (int i = 0; i < barCells; i++)
        {
            bar[i].transform.position = new Vector3(start + step * i, barY, 0f);
            bar[i].gameObject.SetActive(true);
        }
    }

    // 부품이 끼인 순간: 파편 2개, 카메라 1도트 흔들림, 부품 들썩임 시작.
    private void OnJammed(Part part)
    {
        jammed = part;
        jammedBaseY = part.transform.position.y;
        jiggleTimer = 0f;
        jiggleUp = false;
        SpawnDebris(part.transform.position, debrisCount);
        StartCameraShake();
    }

    private void OnBroke(int zone)
    {
        sign.gameObject.SetActive(false);

        float x = worker.GetStandX(zone);
        dial.transform.position = new Vector3(x, dialY, 0f);
        dial.gameObject.SetActive(true);

        ShowBar(zone); // 예고 때 이미 떠 있지만 직접 Trigger 되는 경우를 위해 다시 둔다
        RefreshGauge();
    }

    // 빼냄: 끼인 부품을 제자리로 돌리고 먼지 한 번.
    private void OnRepaired(int zone)
    {
        Hide();
        if (jammed != null)
        {
            Vector3 pos = jammed.transform.position;
            jammed.transform.position = new Vector3(pos.x, jammedBaseY, pos.z);
            SpawnDebris(jammed.transform.position, 3);
            jammed = null;
        }
    }

    private void Update()
    {
        if (beltBreak.CurrentPhase == BeltBreak.Phase.Warning || beltBreak.CurrentPhase == BeltBreak.Phase.Catching)
        {
            RefreshGauge(); // 미리 고치는 진행
            shakeTimer += Time.deltaTime;
            if (shakeTimer >= shakeInterval)
            {
                shakeTimer = 0f;
                shakeToggle = !shakeToggle;
                PlaceSign(beltBreak.BrokenZone);
            }
        }
        else if (beltBreak.IsBroken)
        {
            RefreshGauge();
            Jiggle();
        }

        UpdateCameraShake();
    }

    // "!"를 구역 위에 둔다. 번갈아 1픽셀씩 위아래로 흔든다.
    private void PlaceSign(int zone)
    {
        float y = signY + (shakeToggle ? 1f / pixelsPerUnit : 0f);
        sign.transform.position = new Vector3(worker.GetStandX(zone), y, 0f);
    }

    // 끼인 부품이 간격마다 1픽셀 위아래로 번갈아 움직인다 (x는 Conveyor가 맡고 y만 만진다).
    private void Jiggle()
    {
        if (jammed == null) return;
        jiggleTimer += Time.deltaTime;
        if (jiggleTimer < jiggleInterval) return;
        jiggleTimer = 0f;
        jiggleUp = !jiggleUp;
        Vector3 pos = jammed.transform.position;
        jammed.transform.position = new Vector3(pos.x, jammedBaseY + (jiggleUp ? 1f / pixelsPerUnit : 0f), pos.z);
    }

    // 다이얼: 기한 경과 비율을 5단계 바늘로, 마지막 구간은 강조색 바늘(깜빡임 없이 그대로).
    // 막대: 수리 진행에 따라 칸 단위로 찬다.
    private void RefreshGauge()
    {
        if (dial.gameObject.activeSelf && dialFrames.Length >= 6)
        {
            float total = Mathf.Max(beltBreak.DeadlineTotal, 0.01f);
            float elapsed = Mathf.Clamp01(1f - beltBreak.DeadlineRemaining / total);
            int index = Mathf.Min(4, (int)(elapsed * 5f));
            if (beltBreak.DeadlineRemaining <= dialWarnSeconds) index = 5;
            dial.sprite = dialFrames[index];
        }

        int filled = Mathf.FloorToInt(beltBreak.RepairProgress * barCells + 0.0001f);
        for (int i = 0; i < barCells; i++)
        {
            if (barFrames.Length >= 2) bar[i].sprite = barFrames[i < filled ? 1 : 0];
        }
    }

    // 파편: 기존 부품 튕김(PartEject)을 그대로 쓴다. 회전하지 않고 점점 투명해진다.
    private void SpawnDebris(Vector3 position, int count)
    {
        if (debrisFrames.Length == 0) return;
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("JamDebris");
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = debrisFrames[Random.Range(0, debrisFrames.Length)];
            sr.sortingOrder = 11;
            Vector2 velocity = new Vector2(Random.Range(-debrisSpeed.x, debrisSpeed.x), debrisSpeed.y * Random.Range(0.6f, 1f));
            go.AddComponent<PartEject>().Init(velocity, debrisGravity, 0f, debrisLife);
        }
    }

    // 카메라 흔들림: 1도트(1/30 유닛)씩 좌우로만 옮기고 제자리로 돌린다 (Pixel Perfect Camera에 맞춤).
    private void StartCameraShake()
    {
        if (cam == null) return;
        if (camShake <= 0f) camBase = cam.position;
        camBaseSet = true;
        camShake = cameraShakeSeconds;
    }

    private void UpdateCameraShake()
    {
        if (cam == null || camShake <= 0f) return;

        camShake -= Time.deltaTime;
        if (camShake <= 0f)
        {
            StopCameraShake();
            return;
        }
        bool right = (int)(camShake / cameraShakeStep) % 2 == 0;
        cam.position = camBase + new Vector3((right ? 1f : -1f) / pixelsPerUnit, 0f, 0f);
    }

    private void StopCameraShake()
    {
        bool wasShaking = camShake > 0f || camBaseSet;
        camShake = 0f;
        if (cam != null && wasShaking) cam.position = camBase; // 흔들던 중이었다면 제자리로
    }
}
