using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 메뉴 화면이 열렸을 때, 패드를 쓰는 중이면 처음 선택할 버튼을 자동으로 골라 준다.
// 화면 패널(또는 카드) 오브젝트에 붙인다. 오브젝트가 꺼져 있으면 Update도 돌지 않으므로
// "화면이 열려 있는 동안만" 동작한다.
// 키보드·마우스를 쓰는 중에는 아무것도 선택하지 않아서 선택 표시가 보이지 않는다.
public class MenuFocus : MonoBehaviour
{
    [SerializeField] private Selectable defaultButton; // 이 화면에서 처음 선택할 버튼

    // 화면이 열릴 때 처음 선택할 버튼을 바꾼다 (이어하기가 보이면 이어하기, 난이도 선택은 지금 난이도).
    // 지금 선택이 이 화면의 꺼진 버튼이면 Update의 기존 규칙이 새 기본 버튼으로 다시 고른다.
    public void SetDefault(Selectable button)
    {
        defaultButton = button;
    }

    private void OnEnable()
    {
        InputDeviceWatcher.SchemeChanged += OnSchemeChanged;
    }

    private void OnDisable()
    {
        InputDeviceWatcher.SchemeChanged -= OnSchemeChanged;
    }

    private void Update()
    {
        EventSystem es = EventSystem.current;
        if (es == null || defaultButton == null) return;
        if (InputDeviceWatcher.CurrentScheme != InputDeviceWatcher.GamepadScheme) return;

        // 도장을 찍기 전의 급여명세서처럼 아직 누를 수 없는 버튼이면 기다린다.
        if (!defaultButton.IsInteractable()) return;

        // 선택이 없거나, 꺼진 버튼이거나, 이 화면의 버튼이 아니면 기본 버튼을 고른다.
        GameObject selected = es.currentSelectedGameObject;
        bool needSelect = selected == null
                          || !selected.activeInHierarchy
                          || !selected.transform.IsChildOf(transform);
        if (needSelect) es.SetSelectedGameObject(defaultButton.gameObject);
    }

    // 패드에서 키보드로 바꾸면, 이 화면 버튼의 선택 표시를 지운다.
    private void OnSchemeChanged()
    {
        if (InputDeviceWatcher.CurrentScheme == InputDeviceWatcher.GamepadScheme) return;

        EventSystem es = EventSystem.current;
        if (es == null) return;
        GameObject selected = es.currentSelectedGameObject;
        if (selected != null && selected.transform.IsChildOf(transform))
            es.SetSelectedGameObject(null);
    }
}
