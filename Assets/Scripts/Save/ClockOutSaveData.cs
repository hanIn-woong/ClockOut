using System;

// 저장 파일 한 개에 들어가는 값 묶음(DTO). 로직 없이 값만 담는다 (spec-save-perf.md).
// 실행 상태(GameSettings, HighScore, WeekProgress)와 일부러 분리했다. 파일에서 읽은 값은 검사를 통과해야 실행 상태로 들어간다.
[Serializable]
public class ClockOutSaveData
{
    public int version = 1;
    public SettingsSave settings = new SettingsSave();
    public RecordsSave records = new RecordsSave();
    public WeekSave week = new WeekSave();
}

// 난이도는 enum 숫자가 아니라 이름 문자열로 저장한다. enum 순서가 바뀌어도 옛 파일의 뜻이 바뀌지 않는다.
[Serializable]
public class SettingsSave
{
    public string difficulty = "Normal";
    // 필드만 늘리고 version은 그대로다: 예전 파일에는 이 값이 없어 JsonUtility가 아래 기본값을 쓴다 (테스트로 확인).
    public int musicVolume = 8;
    public int sfxVolume = 8;
    public bool fullscreen = true;
}

// JsonUtility는 Dictionary를 저장하지 못해서 난이도별 최고 기록을 필드 3개로 둔다.
[Serializable]
public class RecordsSave
{
    public int bestEasy;
    public int bestNormal;
    public int bestHard;
}

// 퇴근에 성공한 요일들의 기록. 현재 요일과 주간 합계는 여기서 다시 계산하므로 저장하지 않는다.
[Serializable]
public class WeekSave
{
    public string difficulty = "Normal";
    public int[] dayScores = new int[0]; // 길이 = 다음에 근무할 요일
    // 요일별 오늘의 목표 달성 여부. 필드만 늘리고 version은 그대로다 (비어 있고 dayScores가 있으면 이 필드가 생기기 전의 파일).
    public bool[] dayGoals = new bool[0];
    public int mistakeTotal;
    public int clearedTotal;
    public int droppedTotal;
}
