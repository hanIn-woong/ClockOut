using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 설정 화면: 음악·효과음 볼륨(0~10)과 전체화면/창 모드 (UI-2). 타이틀과 일시정지 화면 두 곳에서 같은 패널을 연다.
// 값은 바꾸는 즉시 적용하고, 저장은 닫을 때 한 번만 한다 (슬라이더를 한 칸 움직일 때마다 파일을 쓰지 않는다).
// Esc / 패드 B로 닫는다. 시간(timeScale)을 쓰지 않아 일시정지 중에도 동작한다.
public class SettingsPanel : MonoBehaviour
{
    [SerializeField] private GameObject panel;        // 설정 화면 전체 (평소에는 꺼져 있다)
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text musicValue;
    [SerializeField] private TMP_Text sfxValue;
    [SerializeField] private Button screenButton;     // 누르거나 ← →로 전체화면 ↔ 창
    [SerializeField] private TMP_Text screenLabel;
    [SerializeField] private GameObject screenTitle;  // 화면 항목의 제목 글자 (웹에서는 항목과 함께 숨긴다)
    [SerializeField] private Button closeButton;
    [SerializeField] private UiClickSound clickSound; // 효과음 크기를 들려줄 때 쓴다

    private Selectable backTarget;       // 닫을 때 선택을 돌려줄 버튼 (연 쪽의 설정 버튼)
    private MenuFocus[] pausedFocus;

    public bool IsOpen => panel.activeSelf;

    private void Awake()
    {
        musicSlider.wholeNumbers = sfxSlider.wholeNumbers = true;
        musicSlider.minValue = sfxSlider.minValue = 0;
        musicSlider.maxValue = sfxSlider.maxValue = 10;
        musicSlider.onValueChanged.AddListener(OnMusicChanged);
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        screenButton.onClick.AddListener(ToggleScreen);
        closeButton.onClick.AddListener(Close);

        // 웹은 브라우저가 전체화면을 맡으므로 화면 항목을 숨긴다.
        bool screenRow = !GameSettings.IsWeb;
        screenButton.gameObject.SetActive(screenRow);
        if (screenTitle != null) screenTitle.SetActive(screenRow);

        // 패드 이동은 Explicit: 음악 ↕ 효과음 ↕ 화면 ↕ 닫기. 슬라이더의 좌우는 값 변경에 쓰이므로 좌우 이동 대상을 두지 않는다.
        Selectable[] order = screenRow
            ? new Selectable[] { musicSlider, sfxSlider, screenButton, closeButton }
            : new Selectable[] { musicSlider, sfxSlider, closeButton };
        for (int i = 0; i < order.Length; i++)
        {
            order[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? order[i - 1] : null,
                selectOnDown = i < order.Length - 1 ? order[i + 1] : null,
            };
        }

        panel.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen) return;

        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (back) { Close(); return; }

        // 화면 항목은 ← →로도 바꾼다.
        EventSystem es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject == screenButton.gameObject)
        {
            bool horizontal = (Keyboard.current != null && (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame))
                              || (Gamepad.current != null && (Gamepad.current.dpad.left.wasPressedThisFrame || Gamepad.current.dpad.right.wasPressedThisFrame));
            if (horizontal) ToggleScreen();
        }
    }

    // back: 닫을 때 선택을 돌려줄 버튼 (타이틀의 설정 버튼 / 일시정지의 설정 버튼)
    public void Open(Selectable back)
    {
        if (IsOpen) return;
        backTarget = back;

        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        RefreshTexts();

        // 뒤 화면들의 패드 자동 선택을 잠시 끈다 (확인 창과 같은 방식).
        pausedFocus = FindObjectsByType<MenuFocus>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (MenuFocus focus in pausedFocus) focus.enabled = false;

        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        UiModal.Open();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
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

        SaveSystem.SaveSettings(); // 닫을 때 한 번만 저장
    }

    private void OnMusicChanged(float value)
    {
        GameSettings.SetMusicVolume((int)value);
        RefreshTexts();
    }

    private void OnSfxChanged(float value)
    {
        GameSettings.SetSfxVolume((int)value);
        RefreshTexts();
        if (clickSound != null) clickSound.Play(); // 바뀐 효과음 크기를 바로 들려준다
    }

    private void ToggleScreen()
    {
        GameSettings.SetFullscreen(!GameSettings.Fullscreen);
        RefreshTexts();
    }

    private void RefreshTexts()
    {
        musicValue.text = GameSettings.MusicVolume.ToString();
        sfxValue.text = GameSettings.SfxVolume.ToString();
        screenLabel.text = GameSettings.Fullscreen ? "<  전체화면  >" : "<  창 모드  >";
    }
}
