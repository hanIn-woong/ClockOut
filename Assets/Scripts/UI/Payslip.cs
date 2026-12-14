using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 금요일 퇴근 결과: 1930년대 급여 봉투 위 지급 전표 (PRD 2.13, docs/art/payslip_notes.md).
// 맡는 일: 금액 계산, 전표 글자 채우기, 연출(타자기 → 종 → 도장 "쾅" → 버튼 활성화).
// 봉투·전표·장식선·구분선의 배치는 씬에 미리 해 두고 여기서는 건드리지 않는다.
// 금액은 반올림 오차가 없도록 센트 단위 정수로 계산한다.
public class Payslip : MonoBehaviour
{
    // 전표의 한 줄(장부 줄). 타자기는 줄 순서대로, 줄 안에서는 왼쪽 글자부터 찍는다.
    [Serializable]
    public class Row
    {
        public TMP_Text[] texts;
    }

    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private WeekRunner week;

    [Header("급여 계산 (센트 단위)")]
    [SerializeField] private int dailyWageCents = 400;       // 일당 $4.00
    [SerializeField] private int pointsPerDollar = 10000;    // 점수 10,000점당 성과급 $1 (보통 실력으로 기본급의 30~60%)
    [SerializeField] private int mistakeFineCents = 10;      // 실수 1회당 공제 10¢
    [SerializeField] private int dropFineCents = 25;         // 폐기 1개당 공제 25¢
    [SerializeField, Range(0f, 1f)] private float payCutRatio = 0.2f; // 공제가 (기본급+성과급)의 이 비율 이상이면 "감봉"

    [Header("채울 글자")]
    [SerializeField] private TMP_Text slipNoText;      // 0줄 오른쪽: 사원 번호와 마감일
    [SerializeField] private TMP_Text baseName, baseDollar, baseCent;
    [SerializeField] private TMP_Text bonusName, bonusDollar, bonusCent;
    [SerializeField] private TMP_Text allowanceName, allowanceDollar, allowanceCent; // 수당: 오늘의 목표를 달성한 날 수 x 1일분 (WeekData.goalBonusCents)
    [SerializeField] private TMP_Text mistakeName, mistakeDollar, mistakeCent;
    [SerializeField] private TMP_Text dropName, dropDollar, dropCent;
    [SerializeField] private TMP_Text netText;         // 실수령액 금액 (88)
    [SerializeField] private TMP_Text daysLine1, daysLine2, weekLine;

    [Header("도장")]
    [SerializeField] private GameObject stamp;         // 링 + 글자 (처음에는 숨김)
    [SerializeField] private Image stampRing;          // 흰 그림을 강조색으로 칠한다
    [SerializeField] private TMP_Text stampText;       // "지급" / "감봉"
    [SerializeField] private Color stampColor = new Color32(0xE8, 0xA3, 0x3D, 255);

    [Header("연출")]
    [SerializeField] private Row[] rows;               // 타자기 순서
    [SerializeField] private RectTransform sheet;      // 도장을 찍을 때 눌리는 전표 묶음 (봉투는 움직이지 않음)
    [SerializeField] private Button[] buttons;         // 도장을 찍은 뒤에 누를 수 있다
    [SerializeField] private float charInterval = 0.025f;
    [SerializeField] private float keySoundInterval = 0.07f;
    [SerializeField] private float stampDelay = 0.3f;  // 종소리 뒤 도장까지
    [SerializeField] private float pressDistance = 8f; // 도장에 눌리는 거리 (캔버스 8 = 게임 화면 2픽셀)
    [SerializeField] private float pressTime = 0.06f;

    [Header("소리")]
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip typeKeyClip, typeBellClip, stampClip;
    [SerializeField, Range(0f, 1f)] private float typeVolume = 0.3f;
    [SerializeField, Range(0f, 1f)] private float stampVolume = 0.6f;

    [Header("버튼")]
    [SerializeField] private Button newWeekButton, titleButton, quitButton;
    [SerializeField] private ConfirmDialog quitConfirm; // 종료 버튼은 확인 창을 연다

    private Vector2 sheetHome;

    private void Awake()
    {
        sheetHome = sheet.anchoredPosition;
        // 새 주 시작: 씬을 다시 불러온다. 금요일 뒤라 WeekRunner가 월요일로 되돌린다.
        newWeekButton.onClick.AddListener(gameRoot.OnRetryButton);
        titleButton.onClick.AddListener(gameRoot.OnRestartButton);
        quitButton.onClick.AddListener(OnQuitButton);
        if (!GameSettings.CanQuit) // 웹에서는 종료할 수 없다: 종료 버튼 자리를 반으로 나눠 남은 버튼을 가운데로 모은다
        {
            quitButton.gameObject.SetActive(false);
            RectTransform quitRect = (RectTransform)quitButton.transform;
            RectTransform titleRect = (RectTransform)titleButton.transform;
            Vector2 shift = Vector2.right * ((quitRect.anchoredPosition.x - titleRect.anchoredPosition.x) / 2f);
            ((RectTransform)newWeekButton.transform).anchoredPosition += shift;
            titleRect.anchoredPosition += shift;
        }
    }

    private void OnQuitButton()
    {
        if (quitConfirm != null) quitConfirm.Open();
        else gameRoot.QuitGame();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // 금요일 퇴근 직후 ResultScreen이 부른다 (주간 기록은 이미 WeekProgress에 들어가 있다).
    public void Show(bool newBest)
    {
        gameObject.SetActive(true);
        Fill(newBest);
        StopAllCoroutines();
        StartCoroutine(Play());
    }

    // ---------- 계산과 글자 ----------
    private void Fill(bool newBest)
    {
        int days = WeekProgress.DayScores.Count;           // 퇴근에 성공한 날 = 출근일 수
        int weekScore = WeekProgress.CarriedScore;
        int mistakes = WeekProgress.MistakeTotal;
        int drops = WeekProgress.DroppedTotal;

        int basePay = days * dailyWageCents;
        int bonus = (int)(((long)weekScore * 100 + pointsPerDollar / 2) / pointsPerDollar); // 반올림
        int mistakeFine = mistakes * mistakeFineCents;
        int dropFine = drops * dropFineCents;
        int goalDays = 0;
        foreach (bool met in WeekProgress.DayGoals) if (met) goalDays++;
        int allowance = goalDays * week.GoalBonusCents;
        int net = Mathf.Max(0, basePay + bonus + allowance - mistakeFine - dropFine); // 실수령액 = 기본급 + 성과급 + 수당 - 공제
        bool payCut = (mistakeFine + dropFine) >= (basePay + bonus + allowance) * payCutRatio;

        slipNoText.text = "No.1936  금요일 마감"; // 게임 안 날짜가 없어서 요일로 쓴다 (1936 = 영화 개봉 연도)

        baseName.text = $"기본급  {days}일 × {NumberFormat.Money(dailyWageCents)}";
        SetAmount(baseDollar, baseCent, basePay, false);
        bonusName.text = $"성과급  {NumberFormat.Score(weekScore)}점";
        SetAmount(bonusDollar, bonusCent, bonus, false);
        allowanceName.text = $"수당  목표 달성 {goalDays}일";
        SetAmount(allowanceDollar, allowanceCent, allowance, false);
        mistakeName.text = $"공제01  실수 {mistakes}회";
        SetAmount(mistakeDollar, mistakeCent, mistakeFine, true);
        dropName.text = $"공제02  폐기 {drops}개";
        SetAmount(dropDollar, dropCent, dropFine, true);
        netText.text = NumberFormat.Money(net);

        daysLine1.text = DayScores(0, 3);
        daysLine2.text = DayScores(3, 5);
        weekLine.text = $"주간 {NumberFormat.Score(weekScore)}  최고 {NumberFormat.Score(HighScore.Best)}" + (newBest ? " (갱신!)" : "");

        stampText.text = payCut ? "감봉" : "지급";
        stampRing.color = stampColor;
        stampText.color = stampColor;

        Debug.Log($"[Payslip] 기본급 {basePay}¢ 성과급 {bonus}¢ 공제 {mistakeFine}+{dropFine}¢ 실수령 {net}¢ 도장 {stampText.text}");
    }

    // 달러 칸 "$20" / "-$1", 센트 칸 "00"
    private static void SetAmount(TMP_Text dollar, TMP_Text cent, int cents, bool minus)
    {
        dollar.text = (minus ? "-$" : "$") + (cents / 100);
        cent.text = (cents % 100).ToString("00");
    }

    // 천 단위 쉼표. 컴퓨터 지역 설정과 관계없이 항상 쉼표로.

    // "월 21,300  화 19,850  수 18,900" (요일 이름의 첫 글자만)
    private string DayScores(int from, int to)
    {
        var line = new System.Text.StringBuilder();
        for (int i = from; i < to && i < WeekProgress.DayScores.Count; i++)
        {
            if (line.Length > 0) line.Append("  ");
            line.Append(week.DayNameAt(i).Substring(0, 1)).Append(' ').Append(NumberFormat.Score(WeekProgress.DayScores[i]));
        }
        return line.ToString();
    }

    // ---------- 연출 ----------
    // 결과 화면은 시간이 멈춰 있을 수 있어 실제 시간(unscaled)으로 진행한다.
    private IEnumerator Play()
    {
        stamp.SetActive(false);
        sheet.anchoredPosition = sheetHome;
        foreach (var b in buttons) b.interactable = false;

        // 글자를 모두 숨긴 뒤 글자 수를 미리 계산해 둔다.
        foreach (var row in rows)
            foreach (var t in row.texts)
            {
                t.ForceMeshUpdate();
                t.maxVisibleCharacters = 0;
            }

        // 위 줄부터 한 글자씩 찍는다.
        float keyTimer = keySoundInterval;
        foreach (var row in rows)
            foreach (var t in row.texts)
            {
                int total = t.textInfo.characterCount;
                for (int shown = 1; shown <= total; shown++)
                {
                    t.maxVisibleCharacters = shown;
                    if (keyTimer >= keySoundInterval && !char.IsWhiteSpace(t.textInfo.characterInfo[shown - 1].character))
                    {
                        Play(typeKeyClip, typeVolume);
                        keyTimer = 0f;
                    }
                    yield return new WaitForSecondsRealtime(charInterval);
                    keyTimer += charInterval;
                }
            }

        Play(typeBellClip, typeVolume);
        yield return new WaitForSecondsRealtime(stampDelay);

        // 도장 "쾅": 크기 변화·회전 없이 그대로 나타나고, 전표를 잠깐 눌렀다 되돌린다.
        stamp.SetActive(true);
        Play(stampClip, stampVolume);
        sheet.anchoredPosition = sheetHome + Vector2.down * pressDistance;
        yield return new WaitForSecondsRealtime(pressTime);
        sheet.anchoredPosition = sheetHome;

        foreach (var b in buttons) b.interactable = true;
    }

    private void Play(AudioClip clip, float volume)
    {
        if (clip != null) source.PlayOneShot(clip, volume);
    }
}
