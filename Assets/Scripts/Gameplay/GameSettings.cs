// 난이도 선택 (PRD 2.12, 42번). 시작 화면에서 고르고, 씬을 다시 불러도 값이 유지된다(static).
// 하루 규칙은 그대로 두고 벨트 간격과 방해 이벤트만 바꾼다.
public enum DifficultyLevel { Easy, Normal, Hard }

public static class GameSettings
{
    public static DifficultyLevel Level { get; private set; } = DifficultyLevel.Normal;

    // Easy → Normal → Hard → Easy 순서로 돌려 가며 고른다.
    public static void NextLevel()
    {
        Level = (DifficultyLevel)(((int)Level + 1) % 3);
    }

    // 부품 사이 간격(1박 길이)에 곱한다. 클수록 여유롭다.
    public static float BeatMultiplier
    {
        get
        {
            switch (Level)
            {
                case DifficultyLevel.Easy: return 1.2f;
                case DifficultyLevel.Hard: return 0.85f;
                default: return 1f;
            }
        }
    }

    // Easy에서는 방해 이벤트가 나오지 않는다.
    public static bool InterruptionsEnabled => Level != DifficultyLevel.Easy;

    // 이벤트 사이 간격에 곱한다. Hard는 더 자주 나온다.
    public static float InterruptionIntervalMultiplier => Level == DifficultyLevel.Hard ? 0.7f : 1f;
}
