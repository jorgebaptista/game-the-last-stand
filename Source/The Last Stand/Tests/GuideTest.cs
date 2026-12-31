using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Run from Menu in a fresh, isolated Editor copy with its own PlayerPrefs.
public static class GuideTest
{
    private const string Seen = "Midgard.guideSeen";

    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    private static Button Midgard() => GameObject.Find("Canvas").transform
        .Find("Level Select/Campaign/Level Region/Level1/Board/Play Button").GetComponent<Button>();

    private static async Task WaitForScene(string name)
    {
        float deadline = Time.realtimeSinceStartup + 10;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline)
            await Awaitable.NextFrameAsync();
        Check(SceneManager.GetActiveScene().name == name, "Could not load " + name);
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
    }

    private static HowToPlay Verify(bool first)
    {
        var guide = Object.FindFirstObjectByType<HowToPlay>();
        Check(guide && guide.isActiveAndEnabled, "Guide did not open");
        Canvas.ForceUpdateCanvases();
        var buttons = guide.GetComponentsInChildren<Button>();
        Check(buttons.Length == (first ? 2 : 1), "Wrong actions for guide context");
        Check(EventSystem.current.currentSelectedGameObject.name == (first ? "Play Midgard" : "Back"), "Wrong default action");
        foreach (var t in guide.GetComponentsInChildren<Text>())
            Check(t.preferredWidth <= t.rectTransform.rect.width && t.preferredHeight <= t.rectTransform.rect.height,
                "Clipped guide text: " + t.text);
        return guide;
    }

    public static async Task<string> Run()
    {
        Check(SceneManager.GetActiveScene().name == "Menu" && !PlayerPrefs.HasKey(Seen)
            && CampaignScore.Best("Level1") == 0, "Start with a fresh test profile");
        var extras = GameObject.Find("Main Menu/Buttons/Extras").GetComponent<Button>();
        extras.onClick.Invoke();
        var help = GameObject.Find("Extras Menu/Buttons/How to Play").GetComponent<Button>();
        help.onClick.Invoke();
        Verify(false).transform.Find("Guide/Back").GetComponent<Button>().onClick.Invoke();
        Check(help.isActiveAndEnabled, "Back did not restore Extras");

        Midgard().onClick.Invoke();
        var guide = Verify(true);
        guide.transform.Find("Guide/Back").GetComponent<Button>().onClick.Invoke();
        Check(!PlayerPrefs.HasKey(Seen) && !guide.isActiveAndEnabled, "Back marked the guide as read");
        Midgard().onClick.Invoke();
        try
        {
            Verify(true).transform.Find("Guide/Play Midgard").GetComponent<Button>().onClick.Invoke();
            await WaitForScene("Level1");
            Check(PlayerPrefs.HasKey(Seen), "Start did not save guide state");
            var ui = Object.FindFirstObjectByType<UIManagerScript>();
            ui.TogglePauseScreen();
            var pauseHelp = GameObject.Find("Pause Menu/How to Play").GetComponent<Button>();
            pauseHelp.onClick.Invoke();
            Verify(false);
            ui.TogglePauseScreen();
            Check(pauseHelp.isActiveAndEnabled && Time.timeScale == 0, "Guide exit unpaused combat");
            ui.TogglePauseScreen();
            Check(Time.timeScale == 1, "Could not resume");
            SceneManagerScript.instance.LoadScene("Menu");
            await WaitForScene("Menu");
            Midgard().onClick.Invoke();
            Check(!Object.FindFirstObjectByType<HowToPlay>(), "Guide repeated");
            await WaitForScene("Level1");
            return "PASS: Extras, first play, back, focus, text fit, pause, resume and repeat visit";
        }
        finally
        {
            PlayerPrefs.DeleteKey(Seen);
            PlayerPrefs.Save();
        }
    }
}
