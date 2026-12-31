using UnityEngine;
using UnityEngine.UI;

/// Displays the final giant's arrival and health in the combat HUD.
public sealed class BossBanner : MonoBehaviour
{
    private static readonly Color Ink = new Color32(39, 20, 13, 255);
    private static readonly Color Gold = new Color32(255, 202, 82, 255);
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

        RectTransform Block(string name, float width, float height, float y, Color color, float x = 0)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(panel, false);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.rectTransform.anchoredPosition = new Vector2(x, y);
            image.color = color;
            image.raycastTarget = false;
            return image.rectTransform;
        }

        Text Label(string name, int size, float y, Color color)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
            label.rectTransform.SetParent(panel, false);
            label.rectTransform.sizeDelta = new Vector2(560, 64);
            label.rectTransform.anchoredPosition = new Vector2(0, y);
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            var outline = label.GetComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(2, -2);
            return label;
        }

        Block("Frame", 560, 104, 0, Ink);
        Block("Gilt edge", 552, 96, 0, Gold);
        Block("Oak", 546, 90, 0, new Color32(103, 53, 26, 255));
        Block("Inset", 530, 34, -22, Ink);
        banner.fill = Block("Health", 520, 24, -22, new Color32(193, 37, 34, 255));
        banner.fill.pivot = new Vector2(0, .5f);
        banner.fill.anchoredPosition = new Vector2(-260, -22);
        var sheen = Block("Sheen", 520, 5, 0, new Color32(255, 209, 137, 85));
        sheen.SetParent(banner.fill, false);
        sheen.anchoredPosition = new Vector2(0, 9.5f);
        for (int side = -1; side <= 1; side += 2)
        {
            Block("Inlay", 100, 2, 20, Gold, side * 197);
            Block("Stud", 12, 12, 20, Gold, side * 247).localRotation = Quaternion.Euler(0, 0, 45);
        }
        Label("Title", 40, 20, Gold).text = "Jottun King";
        banner.arrival = Label("Arrival", 34, -88, new Color32(255, 249, 218, 255));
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
