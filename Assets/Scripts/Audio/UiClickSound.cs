using UnityEngine;
using UnityEngine.UI;

// 메뉴 버튼 소리 (docs/audio-plan.md 1장 18번). 씬의 모든 버튼에 "누르면 딸깍"을 한 번에 붙인다.
// 버튼마다 따로 연결하지 않아서, 나중에 버튼이 늘어도 빠지지 않는다.
// (TITLE·다시 하기처럼 씬을 다시 불러오는 버튼은 소리가 나자마자 씬이 바뀌어 거의 들리지 않는다.)
public class UiClickSound : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.3f; // C등급 (audio-plan 3장)

    private void Awake()
    {
        // 꺼져 있는 화면(일시정지·결과)의 버튼도 포함해서 찾는다.
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            button.onClick.AddListener(Play);
        }
    }

    private void Play()
    {
        if (clickClip != null) source.PlayOneShot(clickClip, volume);
    }
}
