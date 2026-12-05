using UnityEngine;
using UnityEngine.Audio;

// 설정의 음악·효과음 볼륨(0~10)을 AudioMixer에 넣는다. 각 스크립트의 기존 볼륨 위에 곱해지는 사용자 볼륨이다.
// 믹서 값은 Awake가 아니라 Start에서 넣는다 (Awake에서 SetFloat가 무시되는 경우가 있다).
public class AudioSettingsApplier : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;

    private bool started;

    private void OnEnable()
    {
        GameSettings.AudioChanged += Apply;
        if (started) Apply();
    }

    private void OnDisable()
    {
        GameSettings.AudioChanged -= Apply;
    }

    private void Start()
    {
        started = true;
        Apply();
    }

    private void Apply()
    {
        mixer.SetFloat("MusicVolume", ToDecibel(GameSettings.MusicVolume));
        mixer.SetFloat("SfxVolume", ToDecibel(GameSettings.SfxVolume));
    }

    // 10 = 0dB(원래 크기), 5 = 약 -6dB, 0 = 완전히 끔(-80dB)
    private static float ToDecibel(int value)
    {
        return value <= 0 ? -80f : 20f * Mathf.Log10(value / 10f);
    }
}
