using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class OptionsScript : MonoBehaviour
{
    [Header ("Audio Settings")]
    [Space]
    [SerializeField]
    private Toggle soundEnabledToggle;

    [SerializeField]
    private Slider[] soundSliders;

    [Space]
    [SerializeField]
    private Slider musicSlider;
    [SerializeField]
    private Slider sFXSlider;

    [Space]
    [SerializeField]
    private Text graphicsQualityText;

    private int currentQualityIndex;

    private void Awake()
    {
        currentQualityIndex = QualitySettings.GetQualityLevel();
    }

    private void OnEnable()
    {
        SyncAudioUi();
    }

    private void OnDisable()
    {
        if (AudioManagerScript.instance) AudioManagerScript.instance.SavePreferences();
    }

    private void Start()
    {
        UpdateQualitySettingsButtonText();
    }

    private void SyncAudioUi()
    {
        var audio = AudioManagerScript.instance;
        if (!audio) return;
        soundEnabledToggle.SetIsOnWithoutNotify(audio.GetAudioState());
        musicSlider.SetValueWithoutNotify(audio.GetMusicVolume());
        sFXSlider.SetValueWithoutNotify(audio.GetSfxVolume());
        UpdateSliderAvailability();
    }

    private void UpdateSliderAvailability()
    {
        foreach (var slider in soundSliders) slider.interactable = soundEnabledToggle.isOn;
    }

    public void UpdateSoundToggle()
    {
        UpdateSliderAvailability();
        AudioManagerScript.instance.DisableSound(!soundEnabledToggle.isOn);
    }

    public void ChangeQualitySettingsLevel()
    {
        if (currentQualityIndex >= QualitySettings.names.Length - 1)
        {
            currentQualityIndex = 0;
            QualitySettings.SetQualityLevel(currentQualityIndex);
        }
        else
        {
            QualitySettings.SetQualityLevel(++currentQualityIndex);
        }

        graphicsQualityText.text = QualitySettings.names[currentQualityIndex].ToString();
    }
    
    private void UpdateQualitySettingsButtonText()
    {
        graphicsQualityText.text = QualitySettings.names[currentQualityIndex].ToString();
    }

    public void UpdateSfxVolume()
    {
        AudioManagerScript.instance.UpdateSfxVolume(sFXSlider.value);
    }

    public void UpdateMusicVolume()
    {
        AudioManagerScript.instance.UpdateMusicVolume(musicSlider.value);
    }
}
