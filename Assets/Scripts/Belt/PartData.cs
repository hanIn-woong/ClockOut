using UnityEngine;

// 부품 종류별 데이터 (PRD 2.3). 지금은 키 개수만 있다.
// 코드에 숫자를 박지 않고 에셋으로 두어, 플레이 테스트 후 값을 바꾸거나 4키 부품을 추가하기 쉽게 한다.
[CreateAssetMenu(fileName = "PartData", menuName = "ClockOut/Part Data")]
public class PartData : ScriptableObject
{
    [SerializeField, Min(1)] private int keyCount = 1;

    public int KeyCount => keyCount;
}
