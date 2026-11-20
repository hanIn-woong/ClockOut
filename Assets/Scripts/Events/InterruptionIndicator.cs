using TMPro;
using UnityEngine;

// 방해 이벤트 알림: 예고 때 노동자 머리 위에 강조색 "!"와 해제 키(예: "! SPACE")를, 묶임 동안은 해제 키와 남은 횟수(예: "SPACE 7")를 보여 준다.
// 처음 하는 사람이 "무슨 키로 풀지"를 알 수 있게 하려고 해제 키를 같이 적는다. 키 이름은 지금 쓰는 장치(키보드/패드)에 맞춰진다.
// 이벤트별 그림(파리, 사장 화면)은 따로 붙이고, 여기서는 공통 표시만 맡는다.
public class InterruptionIndicator : MonoBehaviour
{
    [SerializeField] private InterruptionDirector director;
    [SerializeField] private TMP_Text text; // 노동자 머리 위에 따라다니는 글자 (노동자의 자식)

    private InterruptionData data; // 지금 진행 중인 이벤트
    private int current, needed;   // 해제 진행. 예고 중에는 needed가 0이다.

    private void OnEnable()
    {
        director.WarningStarted += OnWarning;
        director.ProgressChanged += OnProgress;
        director.Released += OnReleased;
        WorkerInput.LabelsChanged += Refresh; // 이벤트 중에 키보드 ↔ 패드가 바뀌면 글자도 바꾼다
        text.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        director.WarningStarted -= OnWarning;
        director.ProgressChanged -= OnProgress;
        director.Released -= OnReleased;
        WorkerInput.LabelsChanged -= Refresh;
    }

    private void OnWarning(InterruptionData warned)
    {
        data = warned;
        needed = 0;
        Refresh();
        text.gameObject.SetActive(true);
    }

    private void OnProgress(int now, int total)
    {
        current = now;
        needed = total;
        Refresh();
    }

    private void OnReleased(InterruptionData released, bool byInput)
    {
        data = null;
        text.gameObject.SetActive(false);
    }

    private void Refresh()
    {
        if (data == null) return;

        string hint = WorkerInput.GetReleaseHint(data.Input);
        // "!"는 예고 때만 붙인다. 묶인 뒤에는 해제 키와 남은 횟수만 보여 줘서 글자를 줄인다.
        text.text = needed > 0 ? $"{hint} {needed - current}" : $"! {hint}";
    }
}
