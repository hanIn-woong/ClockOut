using TMPro;
using UnityEngine;

// 월드 글자(부품 키 글자, 판정 글자) 뒤에 까는 어두운 판의 크기·위치를 글자에 맞춘다.
// 줄 높이가 아니라 실제로 그려지는 글자 모양의 범위를 재서, 판이 글자보다 쓸데없이 커지지 않게 한다.
// 크기와 위치는 도트 격자(1/30 unit)에 맞춘다.
public static class TextPlate
{
    private const float PixelsPerUnit = 30f;

    public static void Fit(TMP_Text text, SpriteRenderer plate, float padding)
    {
        text.ForceMeshUpdate();
        TMP_TextInfo info = text.textInfo;

        bool any = false;
        Vector2 min = Vector2.zero, max = Vector2.zero;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo c = info.characterInfo[i];
            if (!c.isVisible) continue; // 띄어쓰기는 건너뛴다

            if (!any) { min = c.bottomLeft; max = c.topRight; any = true; }
            min = Vector2.Min(min, c.bottomLeft);
            max = Vector2.Max(max, c.topRight);
        }
        if (!any) return;

        // 판 크기: 글자 범위 + 사방 여백, 픽셀 단위로 올림
        Vector2 size = (max - min) + Vector2.one * padding * 2f;
        plate.size = new Vector2(Mathf.Ceil(size.x * PixelsPerUnit), Mathf.Ceil(size.y * PixelsPerUnit)) / PixelsPerUnit;

        // 판 위치: 글자 범위의 가운데 (글자 기준 좌표 → 판의 부모 기준 좌표)
        Vector3 center = text.transform.TransformPoint((min + max) * 0.5f);
        plate.transform.position = new Vector3(Snap(center.x), Snap(center.y), plate.transform.position.z);
    }

    private static float Snap(float v) => Mathf.Round(v * PixelsPerUnit) / PixelsPerUnit;
}
