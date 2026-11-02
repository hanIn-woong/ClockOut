using System;
using System.Collections.Generic;
using UnityEngine;

// 키 순서 패턴 종류 (PRD 2.7)
// Random 무작위 / Repeat 같은 키 반복 / Cycle A→S→D 순서대로 / Alternate 두 키 번갈아
public enum KeyPattern { Random, Repeat, Cycle, Alternate }

// 부품 생성 패턴 데이터 (PRD 2.7). 코드를 고치지 않고 에셋에서 패턴을 추가·조정하려고 분리했다.
[CreateAssetMenu(fileName = "SpawnPatterns", menuName = "ClockOut/Spawn Pattern Set")]
public class SpawnPatternSet : ScriptableObject
{
    // 박자 패턴: gaps의 각 숫자는 "그 부품에서 다음 부품까지의 간격(박)"
    [Serializable]
    public class BeatPattern
    {
        public string name;
        public float[] gaps;
        public int unlockStep; // 이 단계부터 나옴
    }

    [Serializable]
    public class KeyPatternEntry
    {
        public KeyPattern type;
        public int unlockStep;
    }

    public List<BeatPattern> beatPatterns = new List<BeatPattern>();
    public List<KeyPatternEntry> keyPatterns = new List<KeyPatternEntry>();
}
