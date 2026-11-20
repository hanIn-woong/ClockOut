using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

// 방해 이벤트 알림: 예고 때 노동자 머리 위에 강조색 "!"를, 묶임 동안은 해제 키와 남은 횟수(예: "SPACE 7")를 보여 준다.
// 처음 하는 사람이 "무슨 키로 풀지"를 알 수 있게 해제 키를 적되, 예고 때는 "!"만 보이고 키는 묶인 뒤에 나온다. 키 이름은 지금 쓰는 장치(키보드/패드)에 맞춰진다.
// 이벤트별 그림(파리, 사장 화면)은 따로 붙이고, 여기서는 공통 표시만 맡는다.
public class InterruptionIndicator : MonoBehaviour
{
    [SerializeField] private InterruptionDirector director;
    [SerializeField] private TMP_Text text; // 노동자 머리 위에 따라다니는 글자 (노동자의 자식)

    [Header("입력 표시 (광과민성 안전: 깜빡이지 않고, 입력할수록 한 방향으로만 단계적으로 밝아진다)")]
    [FormerlySerializedAs("flashColor")]
    [SerializeField] private Color progressColor = Color.white; // 해제가 다 되었을 때의 글자색. 평소(강조색)에서 이 색으로 입력 횟수만큼 단계적으로 다가간다

    [Header("눌림 표시 (정수 픽셀 이동, 깜빡임 없음)")]
    [SerializeField] private float pixelsPerUnit = 30f;   // 기준 해상도 PPU (PRD 1.5). 1픽셀의 월드 길이를 구하는 데 쓴다
    [SerializeField] private int pressDepthPixels = 1;    // 눌렸을 때 내려가는 픽셀 수

    private Color baseColor;
    private Vector3 basePosition;  // 글자의 평소 위치 (노동자 기준)

    private InterruptionData data; // 지금 진행 중인 이벤트
    private int current, needed;   // 해제 진행. 예고 중에는 needed가 0이다.

    private void Awake()
    {
        baseColor = text.color;
        basePosition = text.transform.localPosition;
    }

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
        current = 0;
        text.transform.localPosition = basePosition;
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
        text.transform.localPosition = basePosition;
        text.gameObject.SetActive(false);
    }

    private void Refresh()
    {
        if (data == null) return;

        // 예고 때는 "!"만 보인다. 해제 키는 묶인 뒤에 나온다.
        if (needed <= 0)
        {
            text.text = "!";
            text.color = baseColor;
            return;
        }

        // 묶인 동안: 해제 키와 남은 횟수. 입력이 인정될 때마다 숫자가 줄고 글자색이 한 단계 밝아진다(눌렀다는 표시).
        // 깜빡임(시간에 따라 되돌아오는 변화)은 광과민성 위험이 있어 쓰지 않는다. 변화는 입력당 한 번, 한 방향뿐이다.
        string hint = WorkerInput.GetReleaseHint(data.Input);
        text.text = $"{hint} {needed - current}";
        text.color = Color.Lerp(baseColor, progressColor, (float)current / needed);

        // 키 캡이 눌리는 느낌: 입력이 인정될 때마다 글자가 1픽셀 내려가고, 다음 입력에서 원위치로 올라온다.
        // 홀수 번째 입력은 눌림, 짝수 번째 입력은 복귀다. 되돌아오는 시간 변화가 없어 깜빡임이 아니다.
        bool pressed = current % 2 == 1;
        float parentScale = text.transform.parent != null ? text.transform.parent.lossyScale.y : 1f;
        float depth = pressed ? pressDepthPixels / pixelsPerUnit / parentScale : 0f;
        text.transform.localPosition = basePosition + Vector3.down * depth;
    }
}
