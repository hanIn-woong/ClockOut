using UnityEngine;

// 호퍼 주변 그림 연출: 검사 게이트(밀 때 팔이 뻗음), 뚜껑(떨어질 때 열림), 타이머 게이지 바늘 (PRD 2.6, 5.4).
// 규칙은 Pile이 정하고, 여기서는 Pile의 값과 이벤트를 읽어 그림만 바꾼다. 시간은 Time.deltaTime이라 일시정지에 멈춘다.
public class HopperView : MonoBehaviour
{
    [SerializeField] private Pile pile;

    [Header("검사 게이트")]
    [SerializeField] private SpriteRenderer gate;
    [SerializeField] private Sprite[] gateFrames;      // 0 대기 / 1 밀기
    [SerializeField] private float gatePushTime = 0.2f;

    [Header("호퍼 앞면 (뚜껑)")]
    [SerializeField] private SpriteRenderer front;
    [SerializeField] private Sprite[] frontFrames;     // 0 닫힘 / 1 열림
    [SerializeField] private float lidOpenTime = 0.3f;

    [Header("타이머 게이지")]
    [SerializeField] private SpriteRenderer dial;
    [SerializeField] private Sprite[] dialFrames;      // 0~4 바늘 위치 / 5 강조색 바늘 (마지막 구간 깜빡임)
    [SerializeField] private float warnSeconds = 2f;
    [SerializeField] private float blinkInterval = 0.2f;

    private float gateTimer = 999f;
    private float lidTimer = 999f;

    private void OnEnable()
    {
        pile.Added += OnAdded;
        pile.Dropped += OnDropped;
    }

    private void OnDisable()
    {
        pile.Added -= OnAdded;
        pile.Dropped -= OnDropped;
    }

    private void OnAdded()
    {
        gateTimer = 0f;
    }

    private void OnDropped(Vector3 position)
    {
        lidTimer = 0f;
    }

    private void Update()
    {
        gateTimer += Time.deltaTime;
        lidTimer += Time.deltaTime;

        gate.sprite = gateFrames[gateTimer < gatePushTime ? 1 : 0];
        front.sprite = frontFrames[lidTimer < lidOpenTime ? 1 : 0];

        // 바늘: 경과 시간 비율을 5단계로. 부품이 있고 마지막 2초면 강조색 프레임과 번갈아 깜빡인다.
        float ratio = Mathf.Clamp01(pile.LidTimer / pile.LidSeconds);
        int index = Mathf.Min(4, (int)(ratio * 5f));
        bool warn = pile.Count > 0 && pile.LidSeconds - pile.LidTimer <= warnSeconds;
        if (warn && (int)(Time.time / blinkInterval) % 2 == 0) index = 5;
        dial.sprite = dialFrames[index];
    }
}
