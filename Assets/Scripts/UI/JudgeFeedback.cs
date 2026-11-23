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

    // 화면에 떠 있는 글자 하나의 상태
    private class Popup
    {
        public TextMeshPro Text;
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
                Destroy(popup.Text.gameObject);
                popups.RemoveAt(i);
                continue;
            }

            // 위로 올라가면서 점점 투명해진다. 계단식(StepMotion): 간격마다 한 번씩 올라가고 1픽셀 격자에 맞추며, 투명도는 4단계로 끊는다.
            if (StepMotion.Enabled)
            {
                float stepped = StepMotion.Quantize(popup.Timer, lifetime);
                popup.Text.transform.position = StepMotion.Snap(popup.StartPosition + Vector3.up * (riseDistance * stepped));
                t = Mathf.Floor(stepped * 4f) / 4f;
            }
            else
            {
                popup.Text.transform.position = popup.StartPosition + Vector3.up * (riseDistance * t);
            }
            Color color = popup.Text.color;
            color.a = 1f - t;
            popup.Text.color = color;
        }
    }

    private void OnJudgedAt(JudgeResult result, Vector3 position)
    {
        string label = LabelOf(result);
        // 급한 주문을 벨트 위에서 완료했다면 점수 2배 표시를 붙인다.
        bool completed = result == JudgeResult.Perfect || result == JudgeResult.Great || result == JudgeResult.Good;
        if (completed && judge.LastWasRush) label += " ×2";
        Spawn(label, ColorOf(result), position);
    }

    // 호퍼에서 부품이 떨어져 목숨이 줄었다.
    private void OnDropped(Vector3 position)
    {
        Spawn("-1", new Color32(0xF0, 0xF0, 0xF0, 255), position); // 어두운 그림자와 대비되게 밝게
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
        text.sortingOrder = 12; // 부품과 선반 위 키 글자보다 앞에 둔다
        go.AddComponent<TextShadow>(); // 1픽셀 어두운 그림자 (글자 설정이 끝난 뒤에 붙여야 같은 모양으로 복사된다)

        popups.Add(new Popup { Text = text, StartPosition = go.transform.position });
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
            case JudgeResult.Rejected: return "불량";
            case JudgeResult.RushLate: return "지연";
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
            case JudgeResult.Mistake: return new Color32(0xF0, 0xF0, 0xF0, 255); // 그림자가 검정이라 글자는 밝게
            case JudgeResult.Cleared:
            case JudgeResult.Rejected: return new Color32(0xE6, 0xE6, 0xE6, 255);
            case JudgeResult.RushLate: return new Color32(0x8A, 0x8A, 0x8A, 255); // 팔레트 3단계(흐린 회색): 벌칙이 아니라 아쉬움으로 읽히게
            default: return new Color32(0xC8, 0xC8, 0xC8, 255); // 밀림
        }
    }
}
