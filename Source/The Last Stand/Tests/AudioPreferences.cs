using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Play-Mode pipeline entry. Use a fresh disposable profile. Run from Menu, restart the Editor, then run AfterRestart from Menu.
public static class AudioPreferencesTest
{
    private const string MutedKey = "Audio.muted";
    private const string MusicVolumeKey = "Audio.musicVolume";
    private const string EffectsVolumeKey = "Audio.effectsVolume";


    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    private static async Task WaitForScene(string name)
    {
        float deadline = Time.realtimeSinceStartup + 15;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline)
            await Awaitable.NextFrameAsync();
        Check(SceneManager.GetActiveScene().name == name, "Could not load " + name);
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
    }

    private static void CheckPreferences()
    {
        var audio = AudioManagerScript.instance;
        Check(!audio.GetAudioState() && PlayerPrefs.GetInt(MutedKey, 0) == 1, "Mute was lost");
        Check(Mathf.Approximately(audio.GetMusicVolume(), .31f) &&
              Mathf.Approximately(PlayerPrefs.GetFloat(MusicVolumeKey), .31f), "Music level changed");
        Check(Mathf.Approximately(audio.GetSfxVolume(), .42f) &&
              Mathf.Approximately(PlayerPrefs.GetFloat(EffectsVolumeKey), .42f), "Effects level changed");
    }

    private static async Task<OptionsScript> OpenOptions(string path)
    {
        GameObject.Find(path).GetComponent<Button>().onClick.Invoke();
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
        var options = Object.FindFirstObjectByType<OptionsScript>();
        Check(options, "Options missing");
        return options;
    }

    private static void CheckMutedPanel(OptionsScript options)
    {
        CheckPreferences();
        Check(!options.GetComponentInChildren<Toggle>().isOn, "Mute toggle out of sync");
        var sliders = options.GetComponentsInChildren<Slider>();
        Check(sliders.Length == 2, "Expected music and effects controls");
        foreach (var slider in sliders)
        {
            Check(!slider.interactable, "Muted slider still active");
            Check(Mathf.Approximately(slider.value, slider.transform.parent.name == "Music" ? .31f : .42f),
                "Volume slider out of sync");
        }
    }

    public static async Task<string> Run()
    {
        Check(!PlayerPrefs.HasKey(MutedKey) && !PlayerPrefs.HasKey(MusicVolumeKey) &&
              !PlayerPrefs.HasKey(EffectsVolumeKey), "Use a fresh disposable profile");
        var options = await OpenOptions("Main Menu/Buttons/Options");
        Check(!PlayerPrefs.HasKey(EffectsVolumeKey), "Opening Options wrote settings");
        foreach (var slider in options.GetComponentsInChildren<Slider>())
            slider.value = slider.transform.parent.name == "Music" ? .31f : .42f;
        options.GetComponentInChildren<Toggle>().isOn = false;
        CheckMutedPanel(options);

        SceneManagerScript.instance.LoadScene("Level1");
        await WaitForScene("Level1");
        Object.FindFirstObjectByType<UIManagerScript>().TogglePauseScreen();
        await Awaitable.NextFrameAsync();
        CheckMutedPanel(await OpenOptions("Pause Menu/OptionsButton"));
        return "PASS Menu to Pause Options. Restart the Editor and run AfterRestart.";
    }

    public static async Task<string> AfterRestart()
    {
        CheckPreferences();
        var options = await OpenOptions("Main Menu/Buttons/Options");
        CheckMutedPanel(options);
        options.GetComponentInChildren<Toggle>().isOn = true;
        Check(AudioManagerScript.instance.GetAudioState(), "Unmute failed");
        foreach (var slider in options.GetComponentsInChildren<Slider>())
            Check(slider.interactable, "Unmute did not restore sliders");
        return "PASS mute and both levels survived restart. Unmute restored controls.";
    }
}
