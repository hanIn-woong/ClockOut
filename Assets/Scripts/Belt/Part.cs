using UnityEngine;

// 벨트 위 부품 하나. 종류 정보만 가진다.
// 이동은 Conveyor가 모든 부품을 한꺼번에 처리한다 (부품마다 Update를 두지 않음).
public class Part : MonoBehaviour
{
    [SerializeField] private PartType type;

    public PartType Type => type;
}
