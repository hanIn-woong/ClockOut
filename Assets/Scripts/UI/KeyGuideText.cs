using TMPro;
using UnityEngine;

// 키 안내 글자 (HUD 하단, 시작 화면 목표 문구): 지금 쓰는 장치(키보드/패드)에 맞는 버튼 이름으로 글자를 채운다.
// 글자는 템플릿으로 적고, 자리표시자 {move} {keys} {mash}를 버튼 이름으로 바꾼다.
//   {move} 이동 안내(← →) / {keys} 작업 키 3개(A S D, 패드 X Y B) / {mash} Space(패드 A). Space는 방해 이벤트를 푸는 작업 키라 작업 칸에 같이 적는다.
// 버튼 이름은 WorkerInput이 입력 바인딩에서 읽어 오므로 여기에 키 이름을 직접 적지 않는다.
[RequireComponent(typeof(TMP_Text))]
public class KeyGuideText : MonoBehaviour
{
    [SerializeField] private WorkerInput workerInput; // 키 이름을 알고 있는 쪽 (시작 화면에서는 꺼져 있어도 된다)

    [TextArea]
    [SerializeField] private string template = "{move}  이동        {keys} {mash}  작업";

    private TMP_Text text;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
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
        // 장치가 바뀐 직후에는 WorkerInput이 아직 이름을 못 바꿨을 수 있다. 시작 화면에서는 아예 꺼져 있다. 직접 갱신한다.
        workerInput.RefreshLabels();

        string keys = $"{WorkerInput.GetLabel(WorkKey.Key1)} {WorkerInput.GetLabel(WorkKey.Key2)} {WorkerInput.GetLabel(WorkKey.Key3)}";
        text.text = template
            .Replace("{move}", "← →")
            .Replace("{keys}", keys)
            .Replace("{mash}", WorkerInput.GetMashLabel());
    }
}
