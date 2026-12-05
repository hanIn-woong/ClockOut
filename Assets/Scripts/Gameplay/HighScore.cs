// 주간 합계 최고 점수 (PRD 2.11, 2.12). 값은 메모리에 두고, 갱신되면 저장 파일(SaveSystem)에 쓴다.
// 씬에 붙이지 않는 static 도구라서, 어느 화면에서든 같은 값을 읽고 쓸 수 있다.
public static class HighScore
{
    // 난이도마다 따로 둔다. 쉬운 난이도 기록과 섞이지 않게 하기 위해서다.
    private static readonly int[] best = new int[3];

    // 지금 난이도의 최고 점수. 기록이 없으면 0.
    public static int Best => GetBest(GameSettings.Level);

    public static int GetBest(DifficultyLevel level) => best[(int)level];

    // 저장 파일에서 불러온 값을 한 번에 넣는다 (SaveSystem 전용).
    public static void SetAll(int easy, int normal, int hard)
    {
        best[(int)DifficultyLevel.Easy] = easy;
        best[(int)DifficultyLevel.Normal] = normal;
        best[(int)DifficultyLevel.Hard] = hard;
    }

    // 점수를 제출한다. 최고 기록을 갱신했으면 저장하고 true를 돌려준다.
    public static bool Submit(int score)
    {
        if (score <= Best) return false;

        best[(int)GameSettings.Level] = score;
        SaveSystem.Save();
        return true;
    }
}
