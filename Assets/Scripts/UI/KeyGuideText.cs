using TMPro;
using UnityEngine;

// 키 안내 글자 (HUD 하단, 시작 화면 목표 문구): 지금 쓰는 장치(키보드/패드)에 맞는 버튼 이름으로 글자를 채운다.
// 글자는 템플릿으로 적고, 자리표시자 {move} {keys} {mash} {pause}를 버튼 이름으로 바꾼다.
//   {pause} 일시정지 키(Esc / 패드 Start). 여러 줄 템플릿도 된다.
//   {move} 이동 안내(← →) / {keys} 작업 키 3개(A S D, 패드 X Y B) / {mash} Space(패드 A). Space는 방해 이벤트를 푸는 작업 키라 작업 칸에 같이 적는다.
// 버튼 이름은 WorkerInput이 입력 바인딩에서 읽어 오므로 여기에 키 이름을 직접 적지 않는다.
// 편집 모드에서도 돌아서, 실행 전 씬 화면이 템플릿과 같은 글자(키보드 기준)로 보인다.
[ExecuteAlways]
[RequireComponent(typeof(TMP_Text))]
public class KeyGuideText : MonoBehaviour
{
    [SerializeField] private WorkerInput workerInput; // 키 이름을 알고 있는 쪽 (시작 화면에서는 꺼져 있어도 된다)
    [SerializeField] private MenuInput menuInput;     // {pause}(일시정지 키 이름)가 필요할 때만 연결한다

    [TextArea]
    [SerializeField] private string template = "{move}  이동        {keys} {mash}  작업";

    private TMP_Text text;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    // Inspector에서 템플릿을 고치면 실행 전 화면의 글자도 바로 바뀐다.
    private void OnValidate()
    {
        if (!Application.isPlaying && isActiveAndEnabled) Refresh();
    }

    private void OnEnable()
    {
        InputDeviceWatcher.SchemeChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        InputDeviceWatcher.SchemeChanged -= Refresh;
    }

    private void Refresh()
    {
        if (text == null) text = GetComponent<TMP_Text>();

        // 장치가 바뀐 직후에는 WorkerInput이 아직 이름을 못 바꿨을 수 있다. 시작 화면에서는 아예 꺼져 있다. 직접 갱신한다.
        // 편집 모드에서는 입력 시스템을 건드리지 않고 기본(키보드) 이름을 쓴다.
        if (Application.isPlaying && workerInput != null) workerInput.RefreshLabels();

        string keys = $"{WorkerInput.GetLabel(WorkKey.Key1)} {WorkerInput.GetLabel(WorkKey.Key2)} {WorkerInput.GetLabel(WorkKey.Key3)}";
        text.text = template
            .Replace("{move}", "← →")
            .Replace("{keys}", keys)
            .Replace("{mash}", WorkerInput.GetMashLabel())
            .Replace("{pause}", Application.isPlaying && menuInput != null ? menuInput.PauseLabel : "Esc");
    }
}
