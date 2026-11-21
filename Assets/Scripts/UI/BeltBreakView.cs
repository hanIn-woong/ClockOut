using TMPro;
using UnityEngine;

// 벨트 고장 표시 (docs/spec-sub-content.md SUB-3): 예고 "!", 튀어나온 벨트 판, 수리 게이지와 기한.
// 규칙은 BeltBreak가 맡고, 여기서는 그 값을 읽어서 보여 주기만 한다. 오브젝트는 필요할 때 코드로 만들어 둔다.
// 도트 규칙: 크기·색을 부드럽게 바꾸지 않는다. 깜빡임 대신 "!"를 1픽셀씩 흔들기만 한다 (광과민성 안전).
public class BeltBreakView : MonoBehaviour
{
    [SerializeField] private BeltBreak beltBreak;
    [SerializeField] private Worker worker;
    [SerializeField] private Conveyor conveyor;     // 벨트 높이를 알기 위해
    [SerializeField] private Sprite plateSprite;   // 튀어나온 벨트 판
    [SerializeField] private float plateOffsetY = 0.3f; // 판의 높이 = 부품 높이 - 이 값 (벨트 윗면에 닿게)
    [SerializeField] private float signY = 1.5f;    // "!"와 게이지 글자의 높이
    [SerializeField] private float fontSize = 4f;
    [SerializeField] private float pixelsPerUnit = 30f;
    [SerializeField] private float shakeInterval = 0.1f; // "!"를 1픽셀 옮기는 간격 (초)
    [SerializeField] private int gaugeCells = 5;

    private TextMeshPro sign;        // 예고 "!"
    private TextMeshPro gauge;       // 수리 게이지 + 기한
    private SpriteRenderer plate;
    private float shakeTimer;
    private bool shakeToggle;

    private void OnEnable()
    {
        beltBreak.WarningStarted += OnWarningStarted;
        beltBreak.Broke += OnBroke;
        beltBreak.Repaired += OnRepaired;
    }

    private void OnDisable()
    {
        beltBreak.WarningStarted -= OnWarningStarted;
        beltBreak.Broke -= OnBroke;
        beltBreak.Repaired -= OnRepaired;
    }

    private void Awake()
    {
        sign = MakeText("BeltBreakSign");
        gauge = MakeText("BeltBreakGauge");

        GameObject go = new GameObject("BeltBreakPlate");
        go.transform.SetParent(transform, false);
        plate = go.AddComponent<SpriteRenderer>();
        plate.sprite = plateSprite;
        plate.sortingOrder = 3; // 부품(4)보다 뒤: 멈춘 부품이 판 앞에 서 있는 모양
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

    private void Hide()
    {
        sign.gameObject.SetActive(false);
        gauge.gameObject.SetActive(false);
        plate.gameObject.SetActive(false);
    }

    private void OnWarningStarted(int zone)
    {
        sign.text = "!";
        sign.gameObject.SetActive(true);
        shakeTimer = 0f;
        PlaceSign(zone);
    }

    private void OnBroke(int zone)
    {
        sign.gameObject.SetActive(false);

        plate.transform.position = new Vector3(beltBreak.BlockX, conveyor.PartY - plateOffsetY, 0f);
        plate.gameObject.SetActive(true);

        gauge.transform.position = new Vector3(worker.GetStandX(zone), signY, 0f);
        gauge.gameObject.SetActive(true);
        RefreshGauge();
    }

    private void OnRepaired(int zone)
    {
        Hide();
    }

    private void Update()
    {
        if (beltBreak.CurrentPhase == BeltBreak.Phase.Warning)
        {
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
        }
    }

    // "!"를 구역 위에 둔다. 번갈아 1픽셀씩 위아래로 흔든다 (벨트가 덜컹거리는 느낌).
    private void PlaceSign(int zone)
    {
        float y = signY + (shakeToggle ? 1f / pixelsPerUnit : 0f);
        sign.transform.position = new Vector3(worker.GetStandX(zone), y, 0f);
    }

    // 둘째 줄은 수리 게이지(■□), 첫 줄은 남은 기한(초).
    private void RefreshGauge()
    {
        int filled = Mathf.FloorToInt(beltBreak.RepairProgress * gaugeCells + 0.0001f);
        string cells = new string('■', filled) + new string('□', gaugeCells - filled);
        int seconds = Mathf.CeilToInt(beltBreak.DeadlineRemaining);
        gauge.text = $"기한 {seconds}\n수리 {cells}";
    }
}
