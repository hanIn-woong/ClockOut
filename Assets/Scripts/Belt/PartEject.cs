using TMPro;
using UnityEngine;

// 실수한 부품이 위로 튀어 오르며 회전하다 투명해져 사라지는 연출.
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

        // 중력으로 속도가 줄고, 속도만큼 움직이며, 오른쪽으로 튀므로 시계 방향으로 돈다.
        velocity.y += gravity * dt;
        transform.position += (Vector3)(velocity * dt);
        transform.Rotate(0f, 0f, -spin * dt);

        if (timer >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        float alpha = 1f - timer / lifetime;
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
