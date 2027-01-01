using UnityEngine;
using UnityEngine.UI;

/// Displays the final giant's arrival and health in the combat HUD.
public sealed class BossBanner : MonoBehaviour
{
    private RectTransform panel, fill;
    private Text arrival;
    private float maximum, start, offset;

    /// Builds a hidden, click-through banner using the wave counter's font.
    public static BossBanner Create(Transform hud, Font font)
    {
        var panel = new GameObject("Boss banner", typeof(RectTransform)).GetComponent<RectTransform>();
        panel.SetParent(hud, false);
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, 1);
        panel.sizeDelta = new Vector2(560, 104);
        var banner = panel.gameObject.AddComponent<BossBanner>();
        banner.panel = panel;
        banner.Hide();

        HudStyle.Frame(panel);
        HudStyle.Block(panel, "Inset", 530, 34, -22, HudStyle.Ink);
        banner.fill = HudStyle.Block(panel, "Health", 520, 24, -22, new Color32(193, 37, 34, 255));
        banner.fill.pivot = new Vector2(0, .5f);
        banner.fill.anchoredPosition = new Vector2(-260, -22);
        var sheen = HudStyle.Block(panel, "Sheen", 520, 5, 0, new Color32(255, 209, 137, 85));
        sheen.SetParent(banner.fill, false);
        sheen.anchoredPosition = new Vector2(0, 9.5f);
        for (int side = -1; side <= 1; side += 2)
        {
            HudStyle.Block(panel, "Inlay", 100, 2, 20, HudStyle.Gold, side * 197);
            HudStyle.Block(panel, "Stud", 12, 12, 20, HudStyle.Gold, side * 247).localRotation = Quaternion.Euler(0, 0, 45);
        }
        HudStyle.Label(panel, font, "Title", 40, 20, HudStyle.Gold, 560).text = "Jottun King";
        banner.arrival = HudStyle.Label(panel, font, "Arrival", 34, -88, HudStyle.Cream, 560);
        return banner;
    }

    /// Starts a fresh entrance from the spawn side with a full bar.
    public void Show(bool fromLeft, float maxHealth)
    {
        maximum = Mathf.Max(.001f, maxHealth);
        SetHealth(maximum);
        offset = fromLeft ? -90 : 90;
        arrival.text = fromLeft ? "Approaching from the left" : "Approaching from the right";
        arrival.enabled = enabled = true;
        start = Time.time;
        gameObject.SetActive(true);
        Animate(0);
    }

    /// Reflects damage immediately, clamping overkill and excess healing.
    public void SetHealth(float current)
    {
        fill.localScale = new Vector3(Mathf.Clamp01(current / maximum), 1, 1);
    }

    /// Cancels the entrance and removes the entire banner from view.
    public void Hide() => gameObject.SetActive(false);

    private void Update() => Animate(Time.time - start);

    private void Animate(float elapsed)
    {
        float remaining = 1 - Mathf.Clamp01(elapsed / .4f);
        panel.anchoredPosition = new Vector2(offset * remaining * remaining * remaining, -268);
        arrival.canvasRenderer.SetAlpha(1 - Mathf.InverseLerp(1.8f, 2.2f, elapsed));
        if (elapsed >= 2.2f) arrival.enabled = enabled = false;
    }
}
