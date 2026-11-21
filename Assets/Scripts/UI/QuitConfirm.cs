using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 종료 확인 창: 시작·결과·급여명세서의 종료 버튼이 바로 게임을 끄지 않고 이 창을 연다.
// 처음에 "취소"가 선택되어 있어서 연타하던 키가 눌러도 종료되지 않는다. Esc / 패드 B로도 닫을 수 있다.
// 창이 열려 있는 동안은 뒤 화면의 패드 자동 선택(MenuFocus)이 선택을 가져가지 못하게 잠시 끈다.
// 시간은 쓰지 않는다 (timeScale과 상관없이 입력만 본다).
public class QuitConfirm : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private GameObject panel;     // 확인 창 전체 (평소에는 꺼져 있다)
    [SerializeField] private Button yesButton;     // 종료
    [SerializeField] private Button noButton;      // 취소 (처음 선택됨)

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

    public void Open()
    {
        if (IsOpen) return;

        EventSystem es = EventSystem.current;
        previousSelection = es != null ? es.currentSelectedGameObject : null;

        // 뒤 화면들의 패드 자동 선택을 잠시 끈다.
        pausedFocus = FindObjectsByType<MenuFocus>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (MenuFocus focus in pausedFocus) focus.enabled = false;

        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        if (es != null) es.SetSelectedGameObject(noButton.gameObject);
    }

    public void Close()
    {
        if (!IsOpen) return;

        panel.SetActive(false);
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

    private void OnYes()
    {
        gameRoot.QuitGame();
    }
}
