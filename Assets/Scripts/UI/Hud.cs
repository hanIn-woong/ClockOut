using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD: 점수, 콤보, 근무 시계, 경고 게이지를 화면에 표시한다 (PRD 3.1).
// 값은 ScoreKeeper, Gauge, Clock에서 읽기만 하고 직접 계산하지 않는다.
public class Hud : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private Clock clock;
    [SerializeField] private ScoreKeeper scoreKeeper;
    [SerializeField] private Gauge gauge;

    [Header("화면 요소")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private Image[] gaugeCells;   // 게이지 칸 5개, 왼쪽부터

    [Header("게이지 색")]
    [SerializeField] private Color filledColor = new Color(0.9f, 0.3f, 0.2f);
    [SerializeField] private Color emptyColor = new Color(0.25f, 0.25f, 0.25f);

    private void OnEnable()
    {
        scoreKeeper.Changed += RefreshScore;
        gauge.Changed += RefreshGauge;
    }

    private void OnDisable()
    {
        scoreKeeper.Changed -= RefreshScore;
        gauge.Changed -= RefreshGauge;
    }

    private void Start()
    {
        RefreshScore();
        RefreshGauge(gauge.Count);
    }

    private void Update()
    {
        // 시작 화면에서는 HUD를 숨기고, 근무와 결과 화면에서는 보인다.
        hudPanel.SetActive(gameRoot.State != GameRoot.GameState.Ready);

        // 시계는 매 프레임 바뀌므로 이벤트 없이 읽어서 갱신한다.
        timeText.text = clock.TimeText;
    }

    private void RefreshScore()
    {
        scoreText.text = $"SCORE {scoreKeeper.Score}";
        comboText.text = $"COMBO {scoreKeeper.Combo}  x{scoreKeeper.Multiplier:0.0}";
    }

    private void RefreshGauge(int count)
    {
        for (int i = 0; i < gaugeCells.Length; i++)
        {
            gaugeCells[i].color = i < count ? filledColor : emptyColor;
        }
    }
}
