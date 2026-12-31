using UnityEngine;
using UnityEngine.UI;

/// Shared lettering and gilt trim for the in-game panels.
public static class HudStyle
{
    public static readonly Color Ink = new Color32(39, 20, 13, 255);
    public static readonly Color Gold = new Color32(255, 202, 82, 255);
    public static readonly Color Ember = new Color32(255, 119, 68, 255);
    public static readonly Color Cream = new Color32(255, 249, 218, 255);
    public static readonly Color Shortfall = new Color32(255, 151, 114, 255);

    public static RectTransform Block(Transform parent, string name, float width, float height, float y, Color color, float x = 0)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.sizeDelta = new Vector2(width, height);
        image.rectTransform.anchoredPosition = new Vector2(x, y);
        image.color = color;
        image.raycastTarget = false;
        return image.rectTransform;
    }

    public static void Frame(RectTransform panel)
    {
        float w = panel.sizeDelta.x, h = panel.sizeDelta.y;
        Block(panel, "Frame", w, h, 0, Ink);
        Block(panel, "Gilt edge", w - 8, h - 8, 0, Gold);
        Block(panel, "Oak", w - 14, h - 14, 0, new Color32(103, 53, 26, 255));
    }

    public static Text Label(Transform parent, Font font, string name, int size, float y, Color color,
        float width, float height = 64, float x = 0)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.sizeDelta = new Vector2(width, height);
        label.rectTransform.anchoredPosition = new Vector2(x, y);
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

    public static void StyleButtons(GameObject root)
    {
        foreach (var button in root.GetComponentsInChildren<Button>(true))
        {
            if (button.transition != Selectable.Transition.ColorTint || !button.GetComponentInChildren<Text>(true)) continue;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, .88f, .64f);
            colors.pressedColor = new Color(.78f, .62f, .46f);
            colors.disabledColor = new Color(.68f, .64f, .6f, .7f);
            colors.fadeDuration = .08f;
            button.colors = colors;
        }
    }
}
