using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// 난이도 선택 화면: 새로 시작할 때 쉬움·보통·어려움 중 하나를 고른다. 버튼마다 그 난이도의 최고 기록을 보여 준다.
// 고르면 그 난이도로 새 주를 시작하고, Esc / 패드 B는 아무것도 바꾸지 않고 타이틀로 돌아간다.
public class DifficultySelect : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private GameObject panel;        // 난이도 선택 화면 전체 (평소에는 꺼져 있다)
    [SerializeField] private GameObject titleMenu;    // 열려 있는 동안 끄는 타이틀 버튼 묶음
    [SerializeField] private Button[] levelButtons;   // 쉬움, 보통, 어려움 순서 (DifficultyLevel 값과 같은 순서)
    [SerializeField] private MenuFocus menuFocus;     // 패널에 붙은 패드 자동 선택
    [SerializeField] private Button backTarget;       // 닫을 때 선택을 돌려줄 타이틀 버튼 (새로 시작)

    public bool IsOpen => panel.activeSelf;

    private void Awake()
    {
        for (int i = 0; i < levelButtons.Length; i++)
        {
            DifficultyLevel level = (DifficultyLevel)i;
            levelButtons[i].onClick.AddListener(() => Pick(level));
        }

        // 패드 이동은 위아래 세 버튼 사이로만 (다른 패널로 새지 않게 Explicit)
        for (int i = 0; i < levelButtons.Length; i++)
        {
            levelButtons[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? levelButtons[i - 1] : null,
                selectOnDown = i < levelButtons.Length - 1 ? levelButtons[i + 1] : null,
            };
        }

        panel.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen) return;

        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (back) Close();
    }

    public void Open()
    {
        for (int i = 0; i < levelButtons.Length; i++)
        {
            DifficultyLevel level = (DifficultyLevel)i;
            levelButtons[i].GetComponentInChildren<TMP_Text>().text =
                $"{GameSettings.DisplayName(level)}  최고 {NumberFormat.Score(HighScore.GetBest(level))}";
        }

        titleMenu.SetActive(false);
        panel.SetActive(true);
        UiModal.Open();

        // 마지막으로 고른 난이도의 버튼이 처음 선택된다. 패드를 쓰는 중이 아니어도 선택해 두어 키보드 방향키로 바로 움직인다.
        Button start = levelButtons[(int)GameSettings.Level];
        menuFocus.SetDefault(start);
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(start.gameObject);
    }

    private void Close()
    {
        panel.SetActive(false);
        UiModal.Close();
        titleMenu.SetActive(true);
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(backTarget.gameObject);
    }

    private void Pick(DifficultyLevel level)
    {
        panel.SetActive(false);
        UiModal.Close();
        titleMenu.SetActive(true);
        gameRoot.OnNewWeekButton(level);
    }
}
