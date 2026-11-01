using TMPro;
using UnityEngine;

// 시작 화면의 최고 기록 표시 (PRD 3.1). 시작 화면일 때만 값을 갱신한다.
public class StartScreen : MonoBehaviour
{
    [SerializeField] private GameRoot gameRoot;
    [SerializeField] private TMP_Text bestText;

    private void Update()
    {
        if (gameRoot.State != GameRoot.GameState.Ready) return;

        bestText.text = $"BEST {HighScore.Best}";
    }
}
