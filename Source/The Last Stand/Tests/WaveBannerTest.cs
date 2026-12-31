using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Fresh Level2 Play Mode: unity command script run --file Tests/WaveBannerTest.cs --entry WaveBannerTest.Run
public static class WaveBannerTest
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    public static async Task<string> Run()
    {
        Check(SceneManager.GetActiveScene().name == "Level2" &&
            Object.FindFirstObjectByType<LevelManagerScript>().buildMode, "Start in the Level2 shop");
        var banner = Object.FindFirstObjectByType<WaveBanner>(FindObjectsInactive.Include);
        Check(banner && !banner.gameObject.activeSelf, "Expected a hidden wave banner");
        var panel = (RectTransform)banner.transform;
        var group = banner.GetComponent<CanvasGroup>();
        var label = banner.GetComponentInChildren<Text>(true);
        float speed = Time.timeScale;
        try
        {
            Time.timeScale = 0;
            banner.Incoming(3);
            Check(banner.gameObject.activeInHierarchy && label.text == "Wave 3 incoming", "Missing announcement");
            Check(!group.blocksRaycasts && banner.GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget),
                "Announcement intercepts clicks");
            Vector2 initial = panel.anchoredPosition;
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Check(panel.anchoredPosition == initial && group.alpha == 0 && Time.timeScale == 0,
                "Entrance advanced while paused");
            Time.timeScale = 1;
            float deadline = Time.realtimeSinceStartup + 6;
            while (group.alpha < 1 && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
            Check(group.alpha == 1 && panel.anchoredPosition == new Vector2(0, -210) &&
                panel.anchoredPosition != initial, "Announcement did not settle");
            Check(label.preferredWidth <= label.rectTransform.rect.width, "Incoming text wraps");
            banner.Hide();
            Check(!banner.gameObject.activeSelf, "Hide did not interrupt the banner");
            banner.Cleared(3);
            Check(banner.gameObject.activeInHierarchy && label.text == "Wave 3 cleared" &&
                group.alpha == 0 && panel.anchoredPosition == initial, "Clear entrance did not reset");
            float start = Time.time;
            while (banner.gameObject.activeSelf && Time.realtimeSinceStartup < deadline)
                await Awaitable.NextFrameAsync();
            Check(!banner.gameObject.activeSelf && Time.time - start >= 1.1f && Time.time - start < 1.5f &&
                Time.timeScale == 1, "Clear announcement missed the shop countdown or changed game speed");
            return "Wave banner passed pause, click-through, placement, reuse and timing checks";
        }
        finally
        {
            banner.Hide();
            Time.timeScale = speed;
        }
    }
}
