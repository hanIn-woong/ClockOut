using UnityEngine;

// 주간 합계 최고 점수 저장 (PRD 2.11, 2.12). PlayerPrefs에 저장하므로 게임을 껐다 켜도 남는다.
// 씬에 붙이지 않는 static 도구라서, 어느 화면에서든 같은 값을 읽고 쓸 수 있다.
public static class HighScore
{
    // 난이도마다 따로 저장한다. 쉬운 난이도 기록과 섞이지 않게 하기 위해서다.
    private static string Key => "BestWeekScore_" + GameSettings.Level;

    // 지금까지의 최고 점수. 기록이 없으면 0.
    public static int Best => PlayerPrefs.GetInt(Key, 0);

    // 점수를 제출한다. 최고 기록을 갱신했으면 true를 돌려준다.
    public static bool Submit(int score)
    {
        if (score <= Best) return false;

        PlayerPrefs.SetInt(Key, score);
        PlayerPrefs.Save();
        return true;
    }
}
