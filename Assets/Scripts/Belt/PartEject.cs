using TMPro;
using UnityEngine;

// 실수한 부품이 포물선으로 튀어 오르다 사라지는 연출. 도트 규칙에 따라 회전하지 않는다 (spin 값은 쓰지 않는다).
// 움직임과 투명해짐은 계단식(StepMotion 간격, 1픽셀 격자, 알파 4단계)이다.
// 벨트 위 부품은 Conveyor가 한꺼번에 움직이지만, 이 부품은 목록에서 빠져 있어서 스스로 움직인다.
// 그래서 이 스크립트만 부품마다 Update를 가진다.
// Time.deltaTime을 쓰므로 일시정지(timeScale 0) 중에는 함께 멈춘다.
public class PartEject : MonoBehaviour
{
    private Vector2 velocity;
    private float gravity;
    private float spin;
    private float lifetime;
    private float timer;
    private float stepElapsed;       // 마지막으로 움직인 뒤 모인 시간
    private Vector3 exactPosition;   // 격자에 맞추기 전 위치
    private const float AlphaSteps = 4f;

    private SpriteRenderer[] sprites;
    private Color[] spriteColors;
    private TMP_Text[] labels;
    private Color[] labelColors;

    public void Init(Vector2 initialVelocity, float gravityValue, float spinSpeed, float life)
    {
        velocity = initialVelocity;
        gravity = gravityValue;
        spin = spinSpeed;
        lifetime = life;
        exactPosition = transform.position;

        // 투명해질 때 원래 색의 알파를 기준으로 줄이도록 시작 색을 기억해 둔다.
        sprites = GetComponentsInChildren<SpriteRenderer>();
        spriteColors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) spriteColors[i] = sprites[i].color;

        labels = GetComponentsInChildren<TMP_Text>();
        labelColors = new Color[labels.Length];
        for (int i = 0; i < labels.Length; i++) labelColors[i] = labels[i].color;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        timer += dt;

        if (timer >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        // 계단식(StepMotion): 간격이 찰 때까지 모아 두었다가 한 번에 움직이고, 그 사이에는 멈춰 있다. (꺼져 있으면 매 프레임)
        stepElapsed += dt;
        if (StepMotion.Enabled && stepElapsed < StepMotion.Seconds) return;
        float step = stepElapsed;
        stepElapsed = 0f;

        // 중력으로 속도가 줄고, 속도만큼 움직인다. 정확한 위치(exactPosition)는 따로 쌓고, 화면에는 1픽셀 격자에 맞춰 보여 준다.
        velocity.y += gravity * step;
        exactPosition += (Vector3)(velocity * step);
        transform.position = StepMotion.Enabled ? StepMotion.Snap(exactPosition) : exactPosition;

        // 투명해짐도 단계로 끊는다 (1 → 0.75 → 0.5 → 0.25). 꺼져 있으면 부드럽게.
        float progress = timer / lifetime;
        float alpha = StepMotion.Enabled ? 1f - Mathf.Floor(progress * AlphaSteps) / AlphaSteps : 1f - progress;
        for (int i = 0; i < sprites.Length; i++)
        {
            Color c = spriteColors[i];
            c.a *= alpha;
            sprites[i].color = c;
        }
        for (int i = 0; i < labels.Length; i++)
        {
            Color c = labelColors[i];
            c.a *= alpha;
            labels[i].color = c;
        }
    }
}
