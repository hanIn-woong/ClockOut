using UnityEngine;

// 도트 그림 프레임을 일정한 간격으로 돌려 보여 준다 (벨트, 기계 등 계속 움직이는 배경 소품용).
// 시간은 Time.deltaTime이라 일시정지(timeScale 0)에 함께 멈춘다.
[RequireComponent(typeof(SpriteRenderer))]
public class FrameLoop : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float interval = 0.15f; // 한 프레임을 보여 주는 시간 (초)

    private SpriteRenderer target;
    private float timer;

    private void Awake()
    {
        target = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        timer += Time.deltaTime;
        target.sprite = frames[(int)(timer / interval) % frames.Length];
    }
}
