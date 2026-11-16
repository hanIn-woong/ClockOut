using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// 도트 글자 그림자: 같은 글자를 오른쪽 아래로 1픽셀 밀어 어두운 색으로 한 번 더 그린다 (옛 도트 게임 방식).
// 판(상자)처럼 배경을 가리지 않으면서, 벽·창문·노동자 위에서도 글자 윤곽이 보이게 한다.
// 폰트가 비트맵 방식이라 TMP 내장 외곽선·밑그림 효과를 쓸 수 없어서 글자를 하나 더 만든다.
// 글자 내용·투명도·그리기 순서는 매 프레임 원본에 맞춘다. 색 태그(<color>)는 지워서 그림자는 항상 한 색이다.
[RequireComponent(typeof(TMP_Text))]
public class TextShadow : MonoBehaviour
{
    [SerializeField] private Color shadowColor = new Color32(0x1A, 0x1A, 0x1A, 255);
    // 그림자 위치 (오른쪽 아래). 월드 글자는 1/30 unit, 화면(UI) 글자는 4 = 1080p에서 게임 화면 1픽셀
    [SerializeField] private Vector2 offset = new Vector2(1f / 30f, -1f / 30f);

    private static readonly Regex Tags = new Regex("<[^>]+>");

    private TMP_Text source;
    private TMP_Text shadow;
    private string lastText;

    // 코드로 붙일 때(판정 글자) 값을 정한다. Awake보다 먼저 부르지 않아도 되도록 그림자가 있으면 바로 반영한다.
    public void Configure(Color color, Vector2 pixelOffset)
    {
        shadowColor = color;
        offset = pixelOffset;
        if (shadow != null) Place();
    }

    private void Awake()
    {
        source = GetComponent<TMP_Text>();
        shadow = source is TextMeshProUGUI ? MakeUiShadow() : MakeWorldShadow();
        shadow.raycastTarget = false;
        Place();
        Sync();
    }

    // 월드 글자: 자식으로 만든다. 그리기 순서를 원본보다 한 칸 낮춰 뒤에 그린다.
    private TMP_Text MakeWorldShadow()
    {
        var go = new GameObject("Shadow", typeof(TextMeshPro));
        go.transform.SetParent(transform, false);
        var tmp = go.GetComponent<TextMeshPro>();
        CopyStyle(tmp);
        return tmp;
    }

    // 화면(UI) 글자: UI는 자식이 부모 위에 그려지므로, 같은 부모 아래 원본 바로 앞 형제로 만든다.
    private TMP_Text MakeUiShadow()
    {
        var go = new GameObject(name + "Shadow", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform.parent, false);
        go.transform.SetSiblingIndex(transform.GetSiblingIndex());
        var rt = (RectTransform)go.transform;
        var src = (RectTransform)transform;
        rt.anchorMin = src.anchorMin; rt.anchorMax = src.anchorMax; rt.pivot = src.pivot; rt.sizeDelta = src.sizeDelta;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        CopyStyle(tmp);
        go.SetActive(gameObject.activeSelf);
        return tmp;
    }

    private void CopyStyle(TMP_Text tmp)
    {
        tmp.font = source.font;
        tmp.fontSharedMaterial = source.fontSharedMaterial;
        tmp.fontSize = source.fontSize;
        tmp.alignment = source.alignment;
        tmp.enableWordWrapping = source.enableWordWrapping;
        tmp.characterSpacing = source.characterSpacing;
        if (tmp is TextMeshPro && source is TextMeshPro)
        {
            ((RectTransform)tmp.transform).sizeDelta = ((RectTransform)source.transform).sizeDelta;
        }
    }

    private void Place()
    {
        if (source is TextMeshProUGUI)
        {
            var rt = (RectTransform)shadow.transform;
            rt.anchoredPosition = ((RectTransform)transform).anchoredPosition + offset;
        }
        else
        {
            shadow.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
        }
    }

    // UI 그림자는 형제라 원본과 함께 켜고 끈다 (월드 그림자는 자식이라 자동으로 따라간다).
    private void OnEnable()
    {
        if (shadow != null && source is TextMeshProUGUI) shadow.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (shadow != null && source is TextMeshProUGUI) shadow.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (shadow != null && source is TextMeshProUGUI) Destroy(shadow.gameObject);
    }

    private void LateUpdate()
    {
        Sync();
    }

    private void Sync()
    {
        if (source.text != lastText)
        {
            lastText = source.text;
            shadow.text = lastText == null ? "" : Tags.Replace(lastText, "");
        }

        Color c = shadowColor;
        c.a *= source.color.a; // 판정 글자가 사라질 때 그림자도 함께 투명해진다
        shadow.color = c;

        if (source is TextMeshPro world && shadow is TextMeshPro worldShadow)
        {
            worldShadow.sortingLayerID = world.sortingLayerID;
            worldShadow.sortingOrder = world.sortingOrder - 1; // 선반에 올라가 순서가 바뀌어도 따라간다
        }
    }
}
