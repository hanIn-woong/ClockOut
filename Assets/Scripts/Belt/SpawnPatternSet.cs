using System;
using System.Collections.Generic;
using UnityEngine;

// 부품 생성 데이터 (PRD 2.9, 2.10). 코드를 고치지 않고 에셋에서 패턴과 부품 비율을 조정하려고 분리했다.
// 박자 패턴(부품 사이 간격)과 단계별 부품 종류 비율을 가진다. 키 순서는 부품마다 무작위라서 여기 없다 (PartData, Part).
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

    // 단계별 부품 종류 비율. 숫자는 가중치라서 합이 100일 필요는 없다.
    // step 이상인 단계에서 다음 행이 나오기 전까지 이 비율을 쓴다.
    [Serializable]
    public class PartRatio
    {
        public int step;
        public float bolt;
        public float gear;
        public float spring;
    }

    public List<BeatPattern> beatPatterns = new List<BeatPattern>();
    public List<PartRatio> partRatios = new List<PartRatio>();

    // 현재 단계의 비율로 부품 종류를 하나 고른다.
    public PartType PickPartType(int step)
    {
        PartRatio ratio = FindRatio(step);
        float total = ratio.bolt + ratio.gear + ratio.spring;
        float roll = UnityEngine.Random.Range(0f, total);

        if (roll < ratio.bolt) return PartType.Bolt;
        if (roll < ratio.bolt + ratio.gear) return PartType.Gear;
        return PartType.Spring;
    }

    // step보다 크지 않은 행 중 step이 가장 큰 행. 비어 있거나 맞는 행이 없으면 나사만 나오는 비율을 쓴다.
    public PartRatio FindRatio(int step)
    {
        PartRatio best = null;
        foreach (PartRatio ratio in partRatios)
        {
            if (ratio.step <= step && (best == null || ratio.step > best.step)) best = ratio;
        }

        if (best == null || best.bolt + best.gear + best.spring <= 0f)
        {
            return new PartRatio { step = 0, bolt = 1f };
        }
        return best;
    }
}
