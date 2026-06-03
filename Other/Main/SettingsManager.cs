using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour, IInitializable
{
    [Header("Audio")]
    public AudioMixer audioMixer;   // MasterMixer
    public Slider bgmSlider;        // 0.0001 → 1
    public Slider sfxSlider;        // 0.0001 → 1

    public GameObject On;
    public GameObject Off;

    private const string KEY_BGM = "BGMVolume";   // thống nhất BGM, không “BMG”
    private const string KEY_SFX = "SFXVolume";
    private const string PARAM_BGM = "BGMVolume"; // phải đúng tên Exposed Parameter
    private const string PARAM_SFX = "SFXVolume";

    private const float MIXER_MIN_DB = -80f;      // “mute”
    private const float EPS = 0.0001f;            // tránh log(0)

    // nhớ lại giá trị trước khi mute để unmute
    private float _lastBgm = 0.75f;
    private float _lastSfx = 0.75f;
    private bool _isMuted = false;

    public void Init()
    {
        // đặt min của slider > 0 để không bao giờ phát sinh log(0)
        if (bgmSlider != null) bgmSlider.minValue = EPS;
        if (sfxSlider != null) sfxSlider.minValue = EPS;

        float bgm = PlayerPrefs.GetFloat(KEY_BGM, 0.75f);
        float sfx = PlayerPrefs.GetFloat(KEY_SFX, 0.75f);
        _lastBgm = Mathf.Max(bgm, EPS);
        _lastSfx = Mathf.Max(sfx, EPS);

        bgmSlider.value = _lastBgm;
        sfxSlider.value = _lastSfx;

        ApplyBGM(_lastBgm);
        ApplySFX(_lastSfx);

        bgmSlider.onValueChanged.AddListener(SetBGMVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);
    }

    private static float LinearToDb(float v)
    {
        // v ∈ (0..1]  →  dB ∈ [-80..0]
        return Mathf.Log10(Mathf.Max(v, EPS)) * 20f;
    }

    public void SetBGMVolume(float value)
    {
        _lastBgm = Mathf.Max(value, EPS);
        ApplyBGM(_lastBgm);
        PlayerPrefs.SetFloat(KEY_BGM, _lastBgm);
    }

    public void SetSFXVolume(float value)
    {
        _lastSfx = Mathf.Max(value, EPS);
        ApplySFX(_lastSfx);
        PlayerPrefs.SetFloat(KEY_SFX, _lastSfx);
    }

    private void ApplyBGM(float v)
    {
        audioMixer.SetFloat(PARAM_BGM, v <= EPS ? MIXER_MIN_DB : LinearToDb(v));
    }

    private void ApplySFX(float v)
    {
        audioMixer.SetFloat(PARAM_SFX, v <= EPS ? MIXER_MIN_DB : LinearToDb(v));
    }

    // Nút bật/tắt tổng (mute/unmute) tùy bạn muốn áp cho cả 2 hay chỉ BGM
    public void OnChangeButton()
    {
        _isMuted = !_isMuted;
        On.SetActive(!_isMuted);
        Off.SetActive(_isMuted);

        if (_isMuted)
        {
            audioMixer.SetFloat(PARAM_BGM, MIXER_MIN_DB);
            audioMixer.SetFloat(PARAM_SFX, MIXER_MIN_DB);
        }
        else
        {
            ApplyBGM(_lastBgm);
            ApplySFX(_lastSfx);
        }
    }
}
