using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System;
using TMPro;
using UnityEngine.UI;

// 확인 창: 문구·예 버튼 글자·예를 눌렀을 때 할 일을 받아서 연다. 종료 확인(Open())과 새로 시작 덮어쓰기 확인이 같은 창을 쓴다.
// 시작·결과·급여명세서의 종료 버튼은 바로 게임을 끄지 않고 이 창을 연다.
// 처음에 "취소"가 선택되어 있어서 연타하던 키가 눌러도 종료되지 않는다. Esc / 패드 B로도 닫을 수 있다.
// 창이 열려 있는 동안은 뒤 화면의 패드 자동 선택(MenuFocus)이 선택을 가져가지 못하게 잠시 끈다.
// 시간은 쓰지 않는다 (timeScale과 상관없이 입력만 본다).
public class ConfirmDialog : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private GameObject panel;     // 확인 창 전체 (평소에는 꺼져 있다)
    [SerializeField] private Button yesButton;     // 종료
    [SerializeField] private Button noButton;      // 취소 (처음 선택됨)
    [SerializeField] private TMP_Text messageText; // 문구
    [SerializeField] private TMP_Text yesLabelText; // 예 버튼 글자

    private const int QuitFontSize = 88;
    private Action onYes;

    private GameObject previousSelection;
    private MenuFocus[] pausedFocus;

    public bool IsOpen => panel.activeSelf;

    private void Awake()
    {
        yesButton.onClick.AddListener(OnYes);
        noButton.onClick.AddListener(Close);

        // 패드로 두 버튼 사이만 오갈 수 있게 한다 (뒤 화면 버튼으로 새지 않게).
        var yesNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = noButton };
        var noNav = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = yesButton };
        yesButton.navigation = yesNav;
        noButton.navigation = noNav;

        panel.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen) return;

        bool cancel = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                      || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (cancel) Close();
    }

    // 종료 확인 (기존 호출 그대로)
    public void Open()
    {
        Open("종료할까요?", "종료", gameRoot.QuitGame, QuitFontSize);
    }

    // 문구가 긴 확인은 글자 크기를 작게 넘긴다. 도트 폰트라 정수배(44)를 쓴다.
    public void Open(string message, string yesLabel, Action onYes, int fontSize = 44)
    {
        if (IsOpen) return;

        messageText.text = message;
        messageText.fontSize = fontSize;
        yesLabelText.text = yesLabel;
        this.onYes = onYes;

        EventSystem es = EventSystem.current;
        previousSelection = es != null ? es.currentSelectedGameObject : null;

        // 뒤 화면들의 패드 자동 선택을 잠시 끈다.
        pausedFocus = FindObjectsByType<MenuFocus>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (MenuFocus focus in pausedFocus) focus.enabled = false;

        panel.SetActive(true);
        UiModal.Open();
        panel.transform.SetAsLastSibling();
        if (es != null) es.SetSelectedGameObject(noButton.gameObject);
    }

    public void Close()
    {
        if (!IsOpen) return;

        panel.SetActive(false);
        UiModal.Close();
        if (pausedFocus != null)
        {
            foreach (MenuFocus focus in pausedFocus) if (focus != null) focus.enabled = true;
            pausedFocus = null;
        }

        EventSystem es = EventSystem.current;
        if (es != null)
        {
            bool back = previousSelection != null && previousSelection.activeInHierarchy;
            es.SetSelectedGameObject(back ? previousSelection : null);
        }
    }

    // 창을 먼저 닫아 뒤 화면의 선택을 돌려 놓은 뒤, 받아 둔 일을 한다 (다음 화면이 선택을 다시 정한다).
    private void OnYes()
    {
        Action callback = onYes;
        Close();
        callback?.Invoke();
    }
}
