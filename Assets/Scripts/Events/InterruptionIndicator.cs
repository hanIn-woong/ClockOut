using TMPro;
using UnityEngine;

// 방해 이벤트 알림: 예고 때 노동자 머리 위에 강조색 "!"와 해제 키(예: "! SPACE")를, 묶임 동안은 해제 키와 남은 횟수(예: "SPACE 7")를 보여 준다.
// 처음 하는 사람이 "무슨 키로 풀지"를 알 수 있게 하려고 해제 키를 같이 적는다. 키 이름은 지금 쓰는 장치(키보드/패드)에 맞춰진다.
// 이벤트별 그림(파리, 사장 화면)은 따로 붙이고, 여기서는 공통 표시만 맡는다.
public class InterruptionIndicator : MonoBehaviour
{
    [SerializeField] private InterruptionDirector director;
    [SerializeField] private TMP_Text text; // 노동자 머리 위에 따라다니는 글자 (노동자의 자식)

    [Header("입력 표시")]
    [SerializeField] private float punchSeconds = 0.15f;  // 해제 입력이 인정될 때 글자가 커졌다 돌아오는 시간
    [SerializeField] private float punchScale = 1.4f;     // 가장 커졌을 때 배율
    [SerializeField] private Color flashColor = Color.white; // 입력 순간 번쩍이는 색 (평소 글자색은 강조색이라 흰색이 눈에 띈다)

    private Vector3 baseScale;
    private Color baseColor;
    private float punchTimer;      // 0이면 평소 상태

    private InterruptionData data; // 지금 진행 중인 이벤트
    private int current, needed;   // 해제 진행. 예고 중에는 needed가 0이다.

    private void Awake()
    {
        baseScale = text.transform.localScale;
        baseColor = text.color;
    }

    private void OnEnable()
    {
        director.WarningStarted += OnWarning;
        director.ProgressChanged += OnProgress;
        director.Released += OnReleased;
        WorkerInput.LabelsChanged += Refresh; // 이벤트 중에 키보드 ↔ 패드가 바뀌면 글자도 바꾼다
        text.gameObject.SetActive(false);
        ResetPunch();
    }

    // 입력이 인정될 때 글자를 잠깐 키우고 색을 번쩍인 뒤 원래대로 돌린다 (눌렀다는 표시).
    // 남은 횟수 숫자만 줄어서는 눌렀는지 잘 안 보여서 추가했다. 시간은 Time.deltaTime이라 일시정지 중에는 멈춘다.
    private void Update()
    {
        if (punchTimer <= 0f) return;

        punchTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(punchTimer / punchSeconds); // 1에서 0으로
        text.transform.localScale = baseScale * Mathf.Lerp(1f, punchScale, t);
        text.color = Color.Lerp(baseColor, flashColor, t);
    }

    private void ResetPunch()
    {
        punchTimer = 0f;
        text.transform.localScale = baseScale;
        text.color = baseColor;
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
        if (now > 0) punchTimer = punchSeconds; // 0은 묶임 시작이라 입력이 아니다
    }

    private void OnReleased(InterruptionData released, bool byInput)
    {
        data = null;
        text.gameObject.SetActive(false);
        ResetPunch();
    }

    private void Refresh()
    {
        if (data == null) return;

        string hint = WorkerInput.GetReleaseHint(data.Input);
        // "!"는 예고 때만 붙인다. 묶인 뒤에는 해제 키와 남은 횟수만 보여 줘서 글자를 줄인다.
        text.text = needed > 0 ? $"{hint} {needed - current}" : $"! {hint}";
    }
}
