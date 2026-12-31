using UnityEngine;
using UnityEngine.UI;

/// Announces wave transitions within the existing combat and shop countdowns.
public sealed class WaveBanner : MonoBehaviour
{
    private const float Duration = 1.15f;
    private RectTransform panel;
    private CanvasGroup group;
    private Text label;
    private float start;

    /// Builds a hidden, click-through plaque using the wave counter's font.
    public static WaveBanner Create(Transform hud, Font font)
    {
        var root = new GameObject("Wave banner", typeof(RectTransform), typeof(CanvasGroup));
        root.SetActive(false);
        var banner = root.AddComponent<WaveBanner>();
        var panel = banner.panel = (RectTransform)root.transform;
        panel.SetParent(hud, false);
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, 1);
        panel.sizeDelta = new Vector2(560, 82);
        banner.group = root.GetComponent<CanvasGroup>();
        banner.group.blocksRaycasts = false;

        HudStyle.Frame(panel);
        for (int side = -1; side <= 1; side += 2)
            HudStyle.Block(panel, "Stud", 12, 12, 0, HudStyle.Gold, side * 247).localRotation = Quaternion.Euler(0, 0, 45);

        banner.label = HudStyle.Label(panel, font, "Announcement", 44, 0, HudStyle.Cream, 460, 68);
        return banner;
    }

    /// Announces the wave about to enter combat.
    public void Incoming(int wave) => Show($"Wave {wave} incoming");

    /// Celebrates the completed wave before the shop opens.
    public void Cleared(int wave) => Show($"Wave {wave} cleared");

    /// Immediately cancels either announcement.
    public void Hide() => gameObject.SetActive(false);

    private void Show(string message)
    {
        label.text = message;
        start = Time.time;
        Animate(0);
        gameObject.SetActive(true);
    }

    private void Update() => Animate(Time.time - start);

    private void Animate(float elapsed)
    {
        if (elapsed >= Duration)
        {
            Hide();
            return;
        }

        float enter = Mathf.SmoothStep(0, 1, elapsed / .2f);
        float exit = Mathf.SmoothStep(0, 1, (Duration - elapsed) / .22f);
        group.alpha = enter * exit;
        panel.anchoredPosition = new Vector2(0, -210 + 10 * (exit - enter));
    }
}
