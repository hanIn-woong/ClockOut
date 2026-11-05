using TMPro;
using UnityEngine;

// 방해 이벤트 알림: 예고 때 노동자 머리 위에 강조색 "!"를, 묶임 동안은 해제 진행(예: "! 3/8")을 보여 준다.
// 이벤트별 그림(파리, 사장 화면)은 따로 붙이고, 여기서는 공통 표시만 맡는다.
public class InterruptionIndicator : MonoBehaviour
{
    [SerializeField] private InterruptionDirector director;
    [SerializeField] private TMP_Text text; // 노동자 머리 위에 따라다니는 글자 (노동자의 자식)

    private void OnEnable()
    {
        director.WarningStarted += OnWarning;
        director.ProgressChanged += OnProgress;
        director.Released += OnReleased;
        text.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        director.WarningStarted -= OnWarning;
        director.ProgressChanged -= OnProgress;
        director.Released -= OnReleased;
    }

    private void OnWarning(InterruptionData data)
    {
        text.text = "!";
        text.gameObject.SetActive(true);
    }

    private void OnProgress(int current, int needed)
    {
        text.text = $"! {current}/{needed}";
    }

    private void OnReleased(InterruptionData data, bool byInput)
    {
        text.gameObject.SetActive(false);
    }
}
