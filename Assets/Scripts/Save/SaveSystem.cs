using System;
using System.IO;
using UnityEngine;

// 저장 파일 읽기·검사·쓰기. 실행 상태(static 클래스)와 저장 DTO 사이의 변환만 맡는다.
// 흐름: 파일 → JSON → DTO → 칸별 검사 → 통과한 칸만 실행 상태에 적용 (Load)
//       실행 상태 → DTO → JSON → 임시 파일 → 교체 (Save)
public static class SaveSystem
{
    // 한 주의 요일 수. WeekData의 요일 개수와 같아야 한다 (WeekRunner.Awake가 확인한다).
    public const int DaysPerWeek = 5;
    private const int Version = 1;
    private static string FilePath => Path.Combine(Application.persistentDataPath, "clockout_save.json");

    // 웹(WebGL 빌드)에서는 파일을 쓰지 않고 같은 JSON을 PlayerPrefs에 둔다.
    // 웹의 파일은 메모리에만 써져서 새로고침하면 사라지지만, PlayerPrefs는 브라우저 저장소(IndexedDB)에 남는다.
    private const string WebKey = "clockout_save";

    // Play Mode 도메인 리로드가 꺼져 있어도 매번 파일 값으로 다시 시작하도록 BeforeSceneLoad에서 부른다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Load()
    {
        ClockOutSaveData dto = Read();
        bool imported = false;
        if (dto == null)
        {
            dto = new ClockOutSaveData();
            // 파일이 아예 없을 때만 예전 PlayerPrefs 최고 기록을 한 번 가져온다.
            if (!HasSave()) imported = ImportPlayerPrefs(dto.records);
        }
        TryApply(dto);
        if (imported) Save();
    }

    // 시작 화면으로 들어올 때 주간 진행만 파일에서 다시 읽는다. 파일이 없거나 week 칸이 틀리면 새 주.
    // (다른 난이도로 새 주를 시작했다가 TITLE로 돌아오면 메모리와 파일이 달라지므로, 파일을 기준으로 맞춘다.)
    public static void ReloadWeek()
    {
        ApplyWeek(Read()?.week);
    }

    // 실행 상태를 파일에 쓴다. 실패해도 게임은 계속한다.
    public static void Save()
    {
        Write(Capture());
    }

    // 설정 화면용: 파일에 있는 난이도·기록·주간 진행은 그대로 두고 볼륨·화면 모드만 바꿔 쓴다.
    // 새 주를 막 시작한 메모리 상태(첫 퇴근 전)가 저장 파일의 원래 주를 덮어쓰지 않게 하려는 것이다.
    public static void SaveSettings()
    {
        ClockOutSaveData dto = Read() ?? new ClockOutSaveData();
        dto.settings.musicVolume = GameSettings.MusicVolume;
        dto.settings.sfxVolume = GameSettings.SfxVolume;
        dto.settings.fullscreen = GameSettings.Fullscreen;
        Write(dto);
    }

    private static void Write(ClockOutSaveData dto)
    {
        string tmp = FilePath + ".tmp";
        try
        {
            string json = JsonUtility.ToJson(dto, true);
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString(WebKey, json);
            PlayerPrefs.Save(); // 브라우저 저장소로 내보낸다
#else
            File.WriteAllText(tmp, json);
            // 임시 파일에 다 쓴 뒤 바꿔서, 쓰는 도중 꺼져도 이전 저장 파일이 깨지지 않는다.
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
            else File.Move(tmp, FilePath);
#endif
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Save] 저장 실패: {e.Message}");
        }
    }

    // 실행 상태에서 DTO를 만든다. 실행 상태는 바꾸지 않는다.
    private static ClockOutSaveData Capture()
    {
        return new ClockOutSaveData
        {
            version = Version,
            settings =
            {
                difficulty = GameSettings.Level.ToString(),
                musicVolume = GameSettings.MusicVolume,
                sfxVolume = GameSettings.SfxVolume,
                fullscreen = GameSettings.Fullscreen,
            },
            records =
            {
                bestEasy = HighScore.GetBest(DifficultyLevel.Easy),
                bestNormal = HighScore.GetBest(DifficultyLevel.Normal),
                bestHard = HighScore.GetBest(DifficultyLevel.Hard),
            },
            week = CaptureWeek(),
        };
    }

    // 주가 끝났거나(금요일 퇴근 뒤) 시작 전이면 빈 칸을 저장한다. 다음 실행은 월요일부터 시작한다.
    private static WeekSave CaptureWeek()
    {
        var week = new WeekSave { difficulty = WeekProgress.Level.ToString() };
        if (WeekProgress.DayIndex < 1 || WeekProgress.DayIndex >= DaysPerWeek) return week;

        week.dayScores = WeekProgress.DayScores.ToArray();
        week.dayGoals = WeekProgress.DayGoals.ToArray();
        week.mistakeTotal = WeekProgress.MistakeTotal;
        week.clearedTotal = WeekProgress.ClearedTotal;
        week.droppedTotal = WeekProgress.DroppedTotal;
        return week;
    }

    // 저장된 것이 있는지, 저장된 글자를 읽기. 웹은 PlayerPrefs, 그 밖은 파일.
    private static bool HasSave()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return PlayerPrefs.HasKey(WebKey);
#else
        return File.Exists(FilePath);
#endif
    }

    private static string ReadText()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return PlayerPrefs.GetString(WebKey);
#else
        return File.ReadAllText(FilePath);
#endif
    }

    // 1단계: 읽기·역직렬화. 파일이 없거나 쓸 수 없으면 null (호출한 쪽이 기본값으로 시작).
    private static ClockOutSaveData Read()
    {
        if (!HasSave()) return null;

        try
        {
            ClockOutSaveData dto = JsonUtility.FromJson<ClockOutSaveData>(ReadText());
            if (dto != null && dto.version == Version) return dto;
            Debug.LogWarning($"[Save] 지원하지 않는 저장 파일(version {dto?.version}). 기본값으로 시작합니다.");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Save] 저장 파일을 읽지 못했습니다: {e.Message}. 기본값으로 시작합니다.");
        }
        KeepCorruptCopy();
        return null;
    }

    // 원인을 확인할 수 있게 못 읽은 파일을 복사해 둔다. 다음 Save가 원래 파일을 덮어쓴다.
    private static void KeepCorruptCopy()
    {
        try
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString(WebKey + ".corrupt", PlayerPrefs.GetString(WebKey));
            PlayerPrefs.Save();
#else
            File.Copy(FilePath, Path.Combine(Application.persistentDataPath, "clockout_save.corrupt.json"), true);
#endif
        }
        catch (Exception e) { Debug.LogWarning($"[Save] 손상 파일 복사 실패: {e.Message}"); }
    }

    // 2·3단계: 칸별로 검사하고, 모두 끝낸 뒤에 실행 상태를 바꾼다. 한 칸이 틀려도 다른 칸은 살린다.
    private static void TryApply(ClockOutSaveData dto)
    {
        // settings 칸은 값마다 따로 검사한다. 볼륨 하나가 이상하다고 난이도까지 되돌릴 이유가 없다.
        DifficultyLevel level = DifficultyLevel.Normal;
        int music = GameSettings.DefaultVolume, sfx = GameSettings.DefaultVolume;
        bool fullscreen = true;
        if (dto.settings == null)
        {
            Debug.LogWarning("[Save] settings 칸이 없어 기본값으로 시작합니다.");
        }
        else
        {
            if (TryParseLevel(dto.settings.difficulty, out DifficultyLevel parsed)) level = parsed;
            else Debug.LogWarning("[Save] difficulty가 올바르지 않아 NORMAL로 시작합니다.");
            music = ValidVolume(dto.settings.musicVolume, "musicVolume");
            sfx = ValidVolume(dto.settings.sfxVolume, "sfxVolume");
            fullscreen = dto.settings.fullscreen;
        }

        RecordsSave r = dto.records;
        bool recordsOk = r != null && r.bestEasy >= 0 && r.bestNormal >= 0 && r.bestHard >= 0;
        if (!recordsOk) Debug.LogWarning("[Save] records 칸이 올바르지 않아 기록을 0으로 둡니다.");

        GameSettings.SetLevel(level);
        GameSettings.SetMusicVolume(music);
        GameSettings.SetSfxVolume(sfx);
        GameSettings.SetFullscreen(fullscreen); // 화면 모드를 바로 적용한다
        if (recordsOk) HighScore.SetAll(r.bestEasy, r.bestNormal, r.bestHard);
        else HighScore.SetAll(0, 0, 0);
        ApplyWeek(dto.week);

        Debug.Log($"[Save] 불러옴: 난이도 {level}, 기록 {(recordsOk ? "반영" : "버림")}");
    }

    // week 칸을 검사해 통과하면 주간 진행을 되살리고, 아니면 새 주로 둔다. 칸 전체를 버리고 일부만 쓰지 않는다.
    private static void ApplyWeek(WeekSave w)
    {
        DifficultyLevel level = default;
        bool ok = w != null && TryParseLevel(w.difficulty, out level)
                  && w.dayScores != null && w.dayScores.Length < DaysPerWeek
                  && (w.dayGoals != null && (w.dayGoals.Length == w.dayScores.Length || w.dayGoals.Length == 0)) // 비어 있으면 예전 파일이라 아래에서 채운다
                  && w.mistakeTotal >= 0 && w.clearedTotal >= 0 && w.droppedTotal >= 0
                  && Array.TrueForAll(w.dayScores, s => s >= 0);
        if (!ok)
        {
            if (w != null) Debug.LogWarning("[Save] week 칸이 올바르지 않아 새 주로 시작합니다.");
            WeekProgress.Reset();
            return;
        }

        if (w.dayScores.Length == 0) WeekProgress.Reset();
        else WeekProgress.Restore(level, w.dayScores, w.dayGoals.Length == 0 ? new bool[w.dayScores.Length] : w.dayGoals, w.mistakeTotal, w.clearedTotal, w.droppedTotal); // 예전 파일(dayGoals 없음)은 모두 미달성
    }

    private static int ValidVolume(int value, string name)
    {
        if (value >= 0 && value <= 10) return value;
        Debug.LogWarning($"[Save] {name} 값({value})이 0~10이 아니라 기본값으로 둡니다.");
        return GameSettings.DefaultVolume;
    }

    private static bool TryParseLevel(string name, out DifficultyLevel level)
    {
        return Enum.TryParse(name, out level) && Enum.IsDefined(typeof(DifficultyLevel), level);
    }

    // 예전 PlayerPrefs 기록(BestWeekScore_*)이 있으면 records에 넣는다. 키는 지우지 않는다.
    private static bool ImportPlayerPrefs(RecordsSave records)
    {
        const string prefix = "BestWeekScore_";
        bool found = PlayerPrefs.HasKey(prefix + "Easy") || PlayerPrefs.HasKey(prefix + "Normal") || PlayerPrefs.HasKey(prefix + "Hard");
        if (!found) return false;

        records.bestEasy = Mathf.Max(0, PlayerPrefs.GetInt(prefix + "Easy", 0));
        records.bestNormal = Mathf.Max(0, PlayerPrefs.GetInt(prefix + "Normal", 0));
        records.bestHard = Mathf.Max(0, PlayerPrefs.GetInt(prefix + "Hard", 0));
        Debug.Log("[Save] PlayerPrefs 최고 기록을 저장 파일로 가져옵니다.");
        return true;
    }
}
