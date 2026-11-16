using UnityEngine;

// 플레이 공간(벨트·노동자·부품·이벤트) 켜고 끄기: 시작 화면에서만 숨기고 나머지 상태에서는 보인다.
// 이 스크립트는 PlayArea가 아닌, 항상 켜져 있는 다른 오브젝트에 붙인다.
// PlayArea 자신에 붙이면 PlayArea를 끄는 순간 이 스크립트도 꺼져 구독이 풀리고, 다시 켤 수 없게 된다.
public class PlayAreaView : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private GameObject playArea;

    private void OnEnable()
    {
        gameRoot.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        gameRoot.StateChanged -= OnStateChanged;
    }

    private void OnStateChanged(GameRoot.GameState state)
    {
        playArea.SetActive(state != GameRoot.GameState.Ready);
    }
}
