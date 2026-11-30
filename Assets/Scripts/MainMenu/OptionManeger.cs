using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Audio;


public class OptionManeger : MonoBehaviour
{
    public TMP_Dropdown graphicsDropdown;
    public Slider masterVol, musicVol, sfxVol;
    public AudioMixer mainAudioMixer;


    private const string QualityPreference = "Outpost7.GraphicsQuality";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RestoreGraphicsQuality()
    {
        int level = Array.IndexOf(QualitySettings.names, PlayerPrefs.GetString(QualityPreference));
        if (level >= 0 && QualitySettings.GetQualityLevel() != level)
            QualitySettings.SetQualityLevel(level, true);
    }

    private void OnEnable()
    {
        if (mainAudioMixer.GetFloat("Master", out float master)) masterVol.SetValueWithoutNotify(master);
        if (mainAudioMixer.GetFloat("Music", out float music)) musicVol.SetValueWithoutNotify(music);
        if (mainAudioMixer.GetFloat("SFX", out float sfx)) sfxVol.SetValueWithoutNotify(sfx);
        graphicsDropdown.ClearOptions();
        graphicsDropdown.AddOptions(new List<string>(QualitySettings.names));
        graphicsDropdown.SetValueWithoutNotify(QualitySettings.GetQualityLevel());
        graphicsDropdown.RefreshShownValue();
    }

    public void ChangeGraphicsQuality()
    {
        int level = graphicsDropdown.value;
        QualitySettings.SetQualityLevel(level, true);
        PlayerPrefs.SetString(QualityPreference, QualitySettings.names[level]);
        PlayerPrefs.Save();
    }

    public void ChangeMasterVolume()
    {
        mainAudioMixer.SetFloat("Master", masterVol.value);
    }

    public void ChangeMusicVolume()
    {
        mainAudioMixer.SetFloat("Music", musicVol.value);
    }

    public void ChangeSFXVolume()
    {
        mainAudioMixer.SetFloat("SFX", sfxVol.value);
    }
}
