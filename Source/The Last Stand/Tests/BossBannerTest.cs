using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Fresh Level3 Play Mode: unity command script run --file Tests/BossBannerTest.cs --entry BossBannerTest.Run
public static class BossBannerTest
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    public static async Task<string> Run()
    {
        Check(SceneManager.GetActiveScene().name == "Level3", "Start in Level3");
        var banner = Object.FindFirstObjectByType<BossBanner>(FindObjectsInactive.Include);
        Check(banner && !banner.gameObject.activeSelf, "Expected a hidden banner at level start");
        var panel = (RectTransform)banner.transform;
        var fill = panel.Find("Health");
        var arrival = panel.Find("Arrival").GetComponent<Text>();
        var title = panel.Find("Title").GetComponent<Text>();
        float speed = Time.timeScale;
        try
        {
            Time.timeScale = 0;
            banner.Show(true, 400);
            Check(banner.gameObject.activeInHierarchy && title.text == "Jottun King", "Missing boss title");
            Check(banner.GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget), "HUD intercepts clicks");
            float x = panel.anchoredPosition.x;
            Check(x < 0 && arrival.text.Contains("left") && fill.localScale.x == 1, "Left entrance");
            banner.SetHealth(100);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Check(panel.anchoredPosition.x == x && Time.timeScale == 0, "Entrance advanced while paused");
            Check(fill.localScale.x == .25f, "Damage during entrance");
            banner.Hide();
            Check(!banner.gameObject.activeSelf, "Early death");
            banner.Show(false, 200);
            Check(panel.anchoredPosition.x > 0 && arrival.text.Contains("right") && fill.localScale.x == 1,
                "Right entrance did not reset");
            Check(title.preferredWidth < 286 && arrival.preferredWidth <= arrival.rectTransform.rect.width,
                "Title touches inlays or direction wraps");
            Time.timeScale = 1;
            float deadline = Time.realtimeSinceStartup + 6;
            while (arrival.enabled && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
            Check(!arrival.enabled && panel.anchoredPosition == new Vector2(0, -268) && title.isActiveAndEnabled,
                "Banner did not settle");
            banner.SetHealth(100);
            Check(fill.localScale.x == .5f, "Wrong maximum after reuse");
            banner.SetHealth(300);
            Check(fill.localScale.x == 1, "Overflow");
            banner.SetHealth(-5);
            Check(fill.localScale.x == 0, "Overkill");
            return "Boss banner passed both entrances, pause, click-through and live health checks";
        }
        finally
        {
            banner.Hide();
            Time.timeScale = speed;
        }
    }
}
