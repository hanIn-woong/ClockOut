using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 크레딧 화면 (UI-6). 내용은 docs/AssetCredits.md 기준이다. 한 카드에 다 들어가지 않아 페이지 2장으로 나누고
// ← →(패드 좌우)나 "다음 쪽" 버튼으로 넘긴다. 스크롤은 쓰지 않는다. Esc / 패드 B / 닫기로 닫는다.
public class CreditsPanel : MonoBehaviour
{
    [SerializeField] private GameObject panel;   // 크레딧 화면 전체 (평소에는 꺼져 있다)
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private TMP_Text pageText;  // "1 / 2"
    [SerializeField] private Button nextButton;
    [SerializeField] private Button closeButton;

    // <pos=N>은 TMP가 그 가로 위치에서 글자를 시작하게 하는 태그라서, 항목 이름 칸과 내용 칸이 두 열로 보인다.
    private const string Page1 =
        "기획·개발<pos=300>한인웅\n\n" +
        "음악<pos=300>\"Hyperfun\", \"Gold Rush\"\n" +
        "<pos=300>Kevin MacLeod (incompetech.com)\n" +
        "<pos=300>Licensed under Creative Commons:\n" +
        "<pos=300>By Attribution 4.0\n" +
        "<pos=300>\"Silent Movie 60\" Sascha Ende (ende.app)\n" +
        "<pos=300>License: CC BY 4.0";

    private const string Page2 =
        "폰트<pos=300>갈무리 (Galmuri11)\n" +
        "<pos=300>Lee Minseo, SIL Open Font License 1.1\n\n" +
        "그림·효과음<pos=300>AI(Claude)로 생성\n\n" +
        "엔진<pos=300>Unity";

    private static readonly string[] Pages = { Page1, Page2 };

    private int page;
    private Selectable backTarget;
    private MenuFocus[] pausedFocus;

    public bool IsOpen => panel.activeSelf;

    private void Awake()
    {
        nextButton.onClick.AddListener(NextPage);
        closeButton.onClick.AddListener(Close);

        // 패드 이동은 Explicit: 다음 쪽 ↕ 닫기
        nextButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = closeButton };
        closeButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = nextButton };
        panel.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen) return;

        Keyboard kb = Keyboard.current;
        Gamepad pad = Gamepad.current;
        bool back = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
        if (back) { Close(); return; }

        bool flip = (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame))
                    || (pad != null && (pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame));
        if (flip) NextPage();
    }

    // back: 닫을 때 선택을 돌려줄 버튼 (타이틀의 크레딧 버튼)
    public void Open(Selectable back)
    {
        if (IsOpen) return;
        backTarget = back;
        page = 0;
        Show();

        pausedFocus = FindObjectsByType<MenuFocus>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (MenuFocus focus in pausedFocus) focus.enabled = false;

        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        UiModal.Open();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    private void Close()
    {
        if (!IsOpen) return;

        panel.SetActive(false);
        UiModal.Close();
        if (pausedFocus != null)
        {
            foreach (MenuFocus focus in pausedFocus) if (focus != null) focus.enabled = true;
            pausedFocus = null;
        }
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(backTarget != null && backTarget.gameObject.activeInHierarchy ? backTarget.gameObject : null);
    }

    private void NextPage()
    {
        page = (page + 1) % Pages.Length;
        Show();
    }

    private void Show()
    {
        bodyText.text = Pages[page];
        pageText.text = $"{page + 1} / {Pages.Length}";
    }
}
