using System;
using System.IO;
using UnityEngine;

// 저장 파일 읽기·검사·쓰기. 실행 상태(static 클래스)와 저장 DTO 사이의 변환만 맡는다.
// 흐름: 파일 → JSON → DTO → 칸별 검사 → 통과한 칸만 실행 상태에 적용 (Load)
//       실행 상태 → DTO → JSON → 임시 파일 → 교체 (Save)
public static class SaveSystem
{
    private const int Version = 1;
    private static string FilePath => Path.Combine(Application.persistentDataPath, "clockout_save.json");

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
            if (!File.Exists(FilePath)) imported = ImportPlayerPrefs(dto.records);
        }
        TryApply(dto);
        if (imported) Save();
    }

    // 실행 상태를 파일에 쓴다. 실패해도 게임은 계속한다.
    public static void Save()
    {
        string tmp = FilePath + ".tmp";
        try
        {
            File.WriteAllText(tmp, JsonUtility.ToJson(Capture(), true));
            // 임시 파일에 다 쓴 뒤 바꿔서, 쓰는 도중 꺼져도 이전 저장 파일이 깨지지 않는다.
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
            else File.Move(tmp, FilePath);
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
            settings = { difficulty = GameSettings.Level.ToString() },
            records =
            {
                bestEasy = HighScore.GetBest(DifficultyLevel.Easy),
                bestNormal = HighScore.GetBest(DifficultyLevel.Normal),
                bestHard = HighScore.GetBest(DifficultyLevel.Hard),
            },
        };
    }

    // 1단계: 읽기·역직렬화. 파일이 없거나 쓸 수 없으면 null (호출한 쪽이 기본값으로 시작).
    private static ClockOutSaveData Read()
    {
        if (!File.Exists(FilePath)) return null;

        try
        {
            ClockOutSaveData dto = JsonUtility.FromJson<ClockOutSaveData>(File.ReadAllText(FilePath));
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
        try { File.Copy(FilePath, Path.Combine(Application.persistentDataPath, "clockout_save.corrupt.json"), true); }
        catch (Exception e) { Debug.LogWarning($"[Save] 손상 파일 복사 실패: {e.Message}"); }
    }

    // 2·3단계: 칸별로 검사하고, 모두 끝낸 뒤에 실행 상태를 바꾼다. 한 칸이 틀려도 다른 칸은 살린다.
    private static void TryApply(ClockOutSaveData dto)
    {
        DifficultyLevel level = DifficultyLevel.Normal;
        if (dto.settings != null && TryParseLevel(dto.settings.difficulty, out DifficultyLevel parsed)) level = parsed;
        else Debug.LogWarning("[Save] settings 칸이 올바르지 않아 NORMAL로 시작합니다.");

        RecordsSave r = dto.records;
        bool recordsOk = r != null && r.bestEasy >= 0 && r.bestNormal >= 0 && r.bestHard >= 0;
        if (!recordsOk) Debug.LogWarning("[Save] records 칸이 올바르지 않아 기록을 0으로 둡니다.");

        GameSettings.SetLevel(level);
        if (recordsOk) HighScore.SetAll(r.bestEasy, r.bestNormal, r.bestHard);
        else HighScore.SetAll(0, 0, 0);
        WeekProgress.Reset(); // 주간 진행은 SAVE-2에서 파일 값으로 복원한다

        Debug.Log($"[Save] 불러옴: 난이도 {level}, 기록 {(recordsOk ? "반영" : "버림")}");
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
