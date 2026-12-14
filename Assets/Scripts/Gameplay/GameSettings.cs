using UnityEngine;

// 난이도 선택 (PRD 2.12, 42번). 시작 화면에서 고르고, 씬을 다시 불러도 값이 유지된다(static).
// 하루 규칙은 그대로 두고 벨트 간격과 방해 이벤트만 바꾼다.
public enum DifficultyLevel { Easy, Normal, Hard }

public static class GameSettings
{
    public static DifficultyLevel Level { get; private set; } = DifficultyLevel.Normal;

    // 설정 화면 값 (UI-2). 볼륨은 0~10, 기본 8. 화면은 전체화면이 기본.
    public const int DefaultVolume = 8;
    public static int MusicVolume { get; private set; } = DefaultVolume;
    public static int SfxVolume { get; private set; } = DefaultVolume;
    public static bool Fullscreen { get; private set; } = true;

    // 볼륨이 바뀔 때 알린다. AudioSettingsApplier가 믹서에 반영한다.
    public static event System.Action AudioChanged;

    public static void SetMusicVolume(int value)
    {
        MusicVolume = Mathf.Clamp(value, 0, 10);
        AudioChanged?.Invoke();
    }

    public static void SetSfxVolume(int value)
    {
        SfxVolume = Mathf.Clamp(value, 0, 10);
        AudioChanged?.Invoke();
    }

    // 웹(WebGL): 브라우저가 화면 크기와 전체화면을 맡고, Application.Quit()은 아무 일도 하지 않는다.
    public static bool IsWeb => Application.platform == RuntimePlatform.WebGLPlayer;
    public static bool CanQuit => !IsWeb;

    public static void SetFullscreen(bool value)
    {
        Fullscreen = value;
        ApplyScreen();
    }

    // 전체화면은 모니터 해상도, 창은 1440x810(기준 해상도 480x270의 3배라 도트가 정수배로 유지된다).
    // 에디터에서는 화면 모드가 바뀌지 않으므로 빌드에서 확인한다.
    public static void ApplyScreen()
    {
        if (Application.isEditor || IsWeb) return;
        if (Fullscreen)
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        else
            Screen.SetResolution(1440, 810, FullScreenMode.Windowed);
    }

    // 저장 파일에서 불러온 난이도를 넣는다 (SaveSystem 전용).
    public static void SetLevel(DifficultyLevel level)
    {
        Level = level;
    }

    // 화면에 보여 줄 난이도 이름 (요약 줄, 확인 창, 난이도 선택이 함께 쓴다).
    public static string DisplayName(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Easy: return "쉬움";
            case DifficultyLevel.Hard: return "어려움";
            default: return "보통";
        }
    }

    // 벨트 속도에 곱한다. EASY가 기본 속도이고 난이도가 오를수록 시작 속도부터 빨라진다.
    public static float SpeedMultiplier
    {
        get
        {
            switch (Level)
            {
                case DifficultyLevel.Normal: return 1.15f;
                case DifficultyLevel.Hard: return 1.3f;
                default: return 1f;
            }
        }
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

    // 이벤트 사이 간격에 곱한다. Easy는 드물게, Hard는 더 자주 나온다.
    public static float InterruptionIntervalMultiplier
    {
        get
        {
            switch (Level)
            {
                case DifficultyLevel.Easy: return 1.8f;
                case DifficultyLevel.Hard: return 0.7f;
                default: return 1f;
            }
        }
    }

    // 이벤트 해제에 필요한 횟수에 곱한다. Easy는 더 쉽게 풀린다.
    public static float ReleaseCountMultiplier => Level == DifficultyLevel.Easy ? 0.7f : 1f;

    // 타이밍 판정 창에 곱한다. Easy는 넓게, Hard는 조금만 좁게 (속도가 이미 빨라서 크게 좁히지 않는다).
    public static float JudgeWindowMultiplier
    {
        get
        {
            switch (Level)
            {
                case DifficultyLevel.Easy: return 1.25f;
                case DifficultyLevel.Hard: return 0.9f;
                default: return 1f;
            }
        }
    }

    // --- 추가 콘텐츠 수치 (docs/spec-sub-content.md). 각 스크립트의 기본값은 NORMAL 값이고 여기 배율을 곱한다. ---

    // 불량 확률에 곱한다. 8% / 12% / 15% (NORMAL 12% 기준)
    public static float DefectChanceMultiplier
    {
        get
        {
            switch (Level)
            {
                case DifficultyLevel.Easy: return 8f / 12f;
                case DifficultyLevel.Hard: return 15f / 12f;
                default: return 1f;
            }
        }
    }

    // 급한 주문 확률에 곱한다. 8% / 10% / 12% (NORMAL 10% 기준)
    public static float RushChanceMultiplier
    {
        get
        {
            switch (Level)
            {
                case DifficultyLevel.Easy: return 0.8f;
                case DifficultyLevel.Hard: return 1.2f;
                default: return 1f;
            }
        }
    }

    // 부품 끼임 사이 간격에 곱한다. Easy는 드물게, Hard는 자주.
    public static float BeltBreakIntervalMultiplier
    {
        get
        {
            switch (Level)
            {
                case DifficultyLevel.Easy: return 1.3f;
                case DifficultyLevel.Hard: return 0.8f;
                default: return 1f;
            }
        }
    }

    // 점수 회복 기준에 곱한다 (첫 기준 6,000 → 4,800 / 6,000 / 9,600, 회복할 때마다 간격이 25%씩 늘어남 - ScoreExtend). 점수 자체는 바꾸지 않는다.
    // Hard는 부품이 많아 점수가 저절로 높게 나오므로 배율을 더 크게 준다.
    public static float ExtendThresholdMultiplier
    {
        get
        {
            switch (Level)
            {
                case DifficultyLevel.Easy: return 0.8f;
                case DifficultyLevel.Hard: return 1.6f;
                default: return 1f;
            }
        }
    }

    // 수리 기한에 곱한다. 10초 / 8초 / 6초 (NORMAL 8초 기준)
    public static float RepairDeadlineMultiplier
    {
        get
        {
            switch (Level)
            {
                case DifficultyLevel.Easy: return 1.25f;
                case DifficultyLevel.Hard: return 0.75f;
                default: return 1f;
            }
        }
    }
}
