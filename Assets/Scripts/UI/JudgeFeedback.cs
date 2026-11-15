using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 판정 글자: Perfect / Great / Good / 실수 / 밀림 / 처리를 잠깐 띄웠다가 지운다 (PRD 4.1).
// 위치는 Judge가 정해 준다: 완료·더미 처리는 부품 위, 실수는 노동자 위, 밀림은 호퍼 위.
// 판정은 Judge가 하고, 여기서는 결과와 위치를 받아서 보여 주기만 한다.
public class JudgeFeedback : MonoBehaviour
{
    [SerializeField] private Judge judge;
    [SerializeField] private Pile pile; // 호퍼에서 떨어질 때 "-1"을 띄우기 위해

    [Header("표시 (임시 값)")]
    [SerializeField] private float lifetime = 0.5f;      // 글자가 떠 있는 시간 (초)
    [SerializeField] private float riseDistance = 0.6f;  // 위로 올라가는 거리 (units)
    [SerializeField] private float heightAbovePart = 0.7f;
    [SerializeField] private float fontSize = 4f;
    [SerializeField] private Sprite plateSprite;          // 글자 뒤 어두운 판 (9-slice). 배경이 무엇이든 글자가 보이게
    [SerializeField] private float platePadding = 2f / 30f; // 판 안쪽 여백 (2px)

    // 화면에 떠 있는 글자 하나의 상태
    private class Popup
    {
        public TextMeshPro Text;
        public SpriteRenderer Plate; // 없을 수도 있다 (판 그림이 연결되지 않은 경우)
        public Vector3 StartPosition;
        public float Timer;
    }

    private readonly List<Popup> popups = new List<Popup>();

    private void OnEnable()
    {
        judge.JudgedAt += OnJudgedAt;
        pile.Dropped += OnDropped;
    }

    private void OnDisable()
    {
        judge.JudgedAt -= OnJudgedAt;
        pile.Dropped -= OnDropped;
    }

    private void Update()
    {
        // 뒤에서부터 돌아야 목록에서 지워도 순서가 꼬이지 않는다.
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            Popup popup = popups[i];
            popup.Timer += Time.deltaTime;
            float t = popup.Timer / lifetime;

            if (t >= 1f)
            {
                Destroy(popup.Text.gameObject); // 판은 글자의 자식이라 함께 사라진다
                popups.RemoveAt(i);
                continue;
            }

            // 위로 올라가면서 점점 투명해진다.
            popup.Text.transform.position = popup.StartPosition + Vector3.up * (riseDistance * t);
            Color color = popup.Text.color;
            color.a = 1f - t;
            popup.Text.color = color;
            if (popup.Plate != null) popup.Plate.color = new Color(1f, 1f, 1f, 1f - t);
        }
    }

    private void OnJudgedAt(JudgeResult result, Vector3 position)
    {
        Spawn(LabelOf(result), ColorOf(result), position);
    }

    // 호퍼에서 부품이 떨어져 목숨이 줄었다.
    private void OnDropped(Vector3 position)
    {
        Spawn("-1", new Color32(0xF0, 0xF0, 0xF0, 255), position); // 어두운 판 위라 밝게
    }

    private void Spawn(string label, Color color, Vector3 position)
    {
        var go = new GameObject("JudgeText", typeof(TextMeshPro));
        go.transform.position = position + Vector3.up * heightAbovePart;

        TextMeshPro text = go.GetComponent<TextMeshPro>();
        text.text = label;
        text.color = color;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.sortingOrder = 12; // 부품과 선반 위 키 글자(10)보다 앞에 둔다

        SpriteRenderer plate = MakePlate(text);
        popups.Add(new Popup { Text = text, Plate = plate, StartPosition = go.transform.position });
    }

    // 글자에 맞춘 어두운 판을 글자 바로 뒤(그리기 순서 한 칸 아래)에 붙인다. 판은 글자의 자식이라 함께 떠오른다.
    private SpriteRenderer MakePlate(TextMeshPro text)
    {
        if (plateSprite == null) return null;

        var go = new GameObject("Plate");
        go.transform.SetParent(text.transform, false);
        var plate = go.AddComponent<SpriteRenderer>();
        plate.sprite = plateSprite;
        plate.drawMode = SpriteDrawMode.Sliced;
        plate.sortingOrder = text.sortingOrder - 1;

        TextPlate.Fit(text, plate, platePadding); // 글자 모양에 맞춘 크기·위치
        return plate;
    }

    // Perfect / Great / Good / Mistake는 영문, 나머지는 한글 (PRD 4.1). 도트 폰트에 한글이 들어 있다.
    private string LabelOf(JudgeResult result)
    {
        switch (result)
        {
            case JudgeResult.Perfect: return "Perfect";
            case JudgeResult.Great: return "Great";
            case JudgeResult.Good: return "Good";
            case JudgeResult.Mistake: return "Mistake";
            case JudgeResult.Cleared: return "처리";
            default: return "밀림";
        }
    }

    private Color ColorOf(JudgeResult result)
    {
        switch (result)
        {
            case JudgeResult.Perfect: return new Color32(0xE8, 0xA3, 0x3D, 255); // 강조색(앰버)은 이 하나뿐 (PRD 5.1)
            case JudgeResult.Great: return new Color32(0xE6, 0xE6, 0xE6, 255); // 예전 Good 글자색 그대로
            case JudgeResult.Good: return new Color32(0xC8, 0xC8, 0xC8, 255); // 팔레트 4단계(밝은 회색): Great보다 한 단계 어둡게
            case JudgeResult.Mistake: return new Color32(0xF0, 0xF0, 0xF0, 255); // 어두운 판 위라 밝게 (예전 검정은 판에 묻힌다)
            case JudgeResult.Cleared: return new Color32(0xE6, 0xE6, 0xE6, 255);
            default: return new Color32(0x8A, 0x8A, 0x8A, 255); // 밀림: 어두운 판 위에서 보이는 중간 회색
        }
    }
}
