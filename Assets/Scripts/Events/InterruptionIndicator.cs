using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// 방해 이벤트 알림: 예고 때 노동자 머리 위에 강조색 "!"와 해제 키(예: "! SPACE")를, 묶임 동안은 해제 키와 남은 횟수(예: "SPACE 7")를 보여 준다.
// 처음 하는 사람이 "무슨 키로 풀지"를 알 수 있게 하려고 해제 키를 같이 적는다. 키 이름은 지금 쓰는 장치(키보드/패드)에 맞춰진다.
// 이벤트별 그림(파리, 사장 화면)은 따로 붙이고, 여기서는 공통 표시만 맡는다.
public class InterruptionIndicator : MonoBehaviour
{
    [SerializeField] private InterruptionDirector director;
    [SerializeField] private TMP_Text text; // 노동자 머리 위에 따라다니는 글자 (노동자의 자식)

    [Header("입력 표시 (도트 규칙: 크기는 그대로, 색만 계단식으로 바꾼다)")]
    [SerializeField] private float flashSeconds = 0.1f;   // 해제 입력이 인정될 때 글자가 흰색으로 바뀌어 있는 시간
    [SerializeField] private Color flashColor = Color.white; // 입력 순간의 색 (평소 글자색은 강조색이라 흰색이 눈에 띈다)

    private Color baseColor;
    private float flashTimer;      // 0이면 평소 상태

    private InterruptionData data; // 지금 진행 중인 이벤트
    private int current, needed;   // 해제 진행. 예고 중에는 needed가 0이다.

    private void Awake()
    {
        baseColor = text.color;
    }

    private void OnEnable()
    {
        director.WarningStarted += OnWarning;
        director.ProgressChanged += OnProgress;
        director.Released += OnReleased;
        WorkerInput.LabelsChanged += Refresh; // 이벤트 중에 키보드 ↔ 패드가 바뀌면 글자도 바꾼다
        text.gameObject.SetActive(false);
    }

    // 입력이 인정되면 글자를 곧바로 흰색으로 바꿨다가 flashSeconds 뒤에 곧바로 되돌린다 (눌렀다는 표시).
    // 크기를 키우거나 색을 서서히 바꾸지 않는다: 도트 그림에는 그런 중간 단계가 없다.
    // 시간은 Time.deltaTime이라 일시정지 중에는 멈춘다.
    private void Update()
    {
        if (flashTimer <= 0f) return;

        flashTimer -= Time.deltaTime;
        if (flashTimer <= 0f) ResetFlash();
    }

    private void ResetFlash()
    {
        flashTimer = 0f;
        text.color = baseColor;
        Refresh();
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
        if (now > 0) flashTimer = flashSeconds; // 0은 묶임 시작이라 입력이 아니다
        Refresh();
    }

    private void OnReleased(InterruptionData released, bool byInput)
    {
        data = null;
        text.gameObject.SetActive(false);
        flashTimer = 0f;
        text.color = baseColor;
    }

    private void Refresh()
    {
        if (data == null) return;

        string hint = WorkerInput.GetReleaseHint(data.Input);
        // "!"는 예고 때만 붙인다. 묶인 뒤에는 해제 키와 남은 횟수만 보여 줘서 글자를 줄인다.
        string shown = needed > 0 ? $"{hint} {needed - current}" : $"! {hint}";

        // 번쩍이는 동안은 패드 글자의 버튼 색 태그를 벗겨서 글자 전체가 같은 색(흰색)으로 보이게 한다.
        if (flashTimer > 0f)
        {
            shown = Regex.Replace(shown, "<[^>]+>", "");
            text.color = flashColor;
        }
        text.text = shown;
    }
}
