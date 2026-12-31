using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum AudioType
{
    Music,
    Announcement,
    Sfx,
    Ballista,
    Traps
}

[System.Serializable]
public class Sound
{
    public string name;
    public AudioClip soundFile;
    public AudioType type;

    private AudioSource audioSource;

    [Space]
    [Range(0, 1)]
    public float volume = 0.7f;
    public bool randomizeVol;
    [Range(0.4f, 1)]
    public float minVolume = 0.5f;

    [Space]
    [Range(0.5f, 1.5f)]
    public float pitch = 1;
    public bool randomizePitch;
    [Range(0.5f, 1.5f)]
    public float minPitch = 0.5f;

    public void SetAudioSource(AudioSource _audioSource)
    {
        audioSource = _audioSource;
    }

    public void Play(float pitchScale)
    {
        // The original wave announcement slots have no recorded clips.
        if (type == AudioType.Announcement && !soundFile) return;
        float _volume = randomizeVol ? Random.Range(minVolume, volume) : volume;
        audioSource.pitch = (randomizePitch ? Random.Range(minPitch, pitch) : pitch) * pitchScale;

        audioSource.PlayOneShot(soundFile, _volume);
    }

    public void Stop()
    {
        audioSource.Stop();
    }
}

public class AudioManagerScript : MonoBehaviour
{
    private const string MutedKey = "Audio.muted";
    private const string MusicVolumeKey = "Audio.musicVolume";
    private const string EffectsVolumeKey = "Audio.effectsVolume";

    [Header("Audio Source References")]
    [Space]
    [SerializeField]
    private AudioSource musicAudioSource;
    [SerializeField]
    private AudioSource announcementAudioSource, sFXAudioSource, ballistaAudioSource, trapsAudioSource;

    [Header("Sounds")]
    [Space]
    [SerializeField]
    private Sound[] sounds;

    public static AudioManagerScript instance;

    private bool preferencesChanged;

    private void Awake()
    {
        instance = this;
        musicAudioSource.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, musicAudioSource.volume));
        if (PlayerPrefs.HasKey(EffectsVolumeKey)) ApplySfxVolume(PlayerPrefs.GetFloat(EffectsVolumeKey));
        ApplyMute(PlayerPrefs.GetInt(MutedKey, 0) != 0);

        if (instance == this)
        {
            foreach (Sound sound in sounds)
            {
                switch (sound.type)
                {
                    case AudioType.Music:
                        sound.SetAudioSource(musicAudioSource);
                        break;
                    case AudioType.Sfx:
                        sound.SetAudioSource(sFXAudioSource);
                        break;
                    case AudioType.Announcement:
                        sound.SetAudioSource(announcementAudioSource);
                        break;
                    case AudioType.Ballista:
                        sound.SetAudioSource(ballistaAudioSource);
                        break;
                    case AudioType.Traps:
                        sound.SetAudioSource(trapsAudioSource);
                        break;
                    default:
                        Debug.LogError("Type " + sound.type + " not found.");
                        break;
                }
            }
        }
    }

    public void SavePreferences()
    {
        if (!preferencesChanged) return;
        PlayerPrefs.Save();
        preferencesChanged = false;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SavePreferences();
    }

    private void OnApplicationQuit()
    {
        SavePreferences();
    }

    public void PlaySound(string soundName, string requestAuthor, float pitchScale = 1f)
    {
        foreach (Sound sound in sounds)
        {
            if (sound.name == soundName)
            {
                sound.Play(pitchScale);
                return;
            }
        }
        Debug.LogError(soundName + " not found, please name sounds correctly. Source: " + requestAuthor + ".");
    }

    public void StopSound(string soundName)
    {
        foreach (Sound sound in sounds)
        {
            if (sound.name == soundName)
            {
                sound.Stop();
                return;
            }
        }
        Debug.LogError(soundName + " not found, please name sounds correctly.");
    }

    public void StopAllSounds()
    {
        musicAudioSource.Stop();
        announcementAudioSource.Stop();
        sFXAudioSource.Stop();
        ballistaAudioSource.Stop();
        trapsAudioSource.Stop();
    }

    public bool CheckMusicPlaying()
    {
        return musicAudioSource.isPlaying;
    }

    public void DisableSound(bool muted)
    {
        ApplyMute(muted);
        PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
        preferencesChanged = true;
    }

    private void ApplyMute(bool muted)
    {
        musicAudioSource.mute = muted;
        announcementAudioSource.mute = muted;
        sFXAudioSource.mute = muted;
        ballistaAudioSource.mute = muted;
        trapsAudioSource.mute = muted;
    }

    public void UpdateSfxVolume(float newVolume)
    {
        ApplySfxVolume(newVolume);
        PlayerPrefs.SetFloat(EffectsVolumeKey, sFXAudioSource.volume);
        preferencesChanged = true;
    }

    private void ApplySfxVolume(float newVolume)
    {
        float effectsVolume = Mathf.Clamp01(newVolume);
        announcementAudioSource.volume = effectsVolume;
        sFXAudioSource.volume = effectsVolume;
        ballistaAudioSource.volume = effectsVolume;
        trapsAudioSource.volume = effectsVolume;
    }

    public void UpdateMusicVolume(float newVolume)
    {
        musicAudioSource.volume = Mathf.Clamp01(newVolume);
        PlayerPrefs.SetFloat(MusicVolumeKey, musicAudioSource.volume);
        preferencesChanged = true;
    }

    public bool GetAudioState()
    {
        return !musicAudioSource.mute;
    }

    public float GetMusicVolume()
    {
        return musicAudioSource.volume;
    }

    public float GetSfxVolume()
    {
        return sFXAudioSource.volume;
    }
}
