using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Run from an active level in a disposable Play Mode session using Unity Pipeline.
public static class Campaign
{
    static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    public static string Shop()
    {
        var weapon = Object.FindFirstObjectByType<BallistaScript>();
        var ammo = typeof(BallistaScript).GetField("currentAmmo", BindingFlags.NonPublic | BindingFlags.Instance);
        ammo.SetValue(weapon, 1);
        var ui = Object.FindFirstObjectByType<UIManagerScript>();
        ui.ToggleBuildModeUI(true, false);
        Check((int)ammo.GetValue(weapon) == 4, "Build phase left a partial magazine");
        Check(GameObject.Find("Wave/Text").GetComponent<Text>().text.Contains("/5"), "Wave total missing");
        Check(GameObject.Find("Incoming enemies").GetComponent<Text>().text.Contains("Draugr"), "No wave preview");
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        ui.SendMessage("OnApplicationFocus", false);
        Check(level.isPaused && Time.timeScale == 0, "Focus loss ignored");
        ui.SendMessage("OnApplicationFocus", true);
        Check(level.isPaused, "Unexpected automatic resume");
        ui.TogglePauseScreen();
        Check(!level.isPaused && Time.timeScale == 1, "Resume failed");
        return "PASS reload, wave count, preview, focus pause and resume";
    }

    public static string Results()
    {
        var key = "ScoreTest-" + Guid.NewGuid();
        try
        {
            Check(CampaignScore.Best(key) == 0, "New level already rated");
            PlayerPrefs.SetString(key, "done");
            Check(CampaignScore.Best(key) == 1, "Legacy completion ignored");
            var score = new CampaignScore();
            Check(score.Stars(49) == 1 && score.Stars(50) == 2, "Health boundary");
            for (int i = 0; i < 20; i++) score.Fired();
            for (int i = 0; i < 12; i++) score.Hit();
            Check(score.Stars(50) == 2, "Accuracy goal too low");
            score.Hit();
            Check(score.Accuracy == 65 && score.Stars(50) == 3 && score.Stars(49) == 2, "Accuracy boundary");
            score.Killed(true);
            score.Killed(false);
            Check(score.TrapKills == 1 && score.Kills == 2, "Trap attribution");
            score.SaveWin(key, 50);
            new CampaignScore().SaveWin(key, 1);
            Check(CampaignScore.Best(key) == 3, "Replay erased personal best");
            return "PASS legacy save, goals, trap kills, best retained";
        }
        finally
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(CampaignScore.Key(key));
            PlayerPrefs.Save();
        }
    }
}
