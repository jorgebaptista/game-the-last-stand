using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Events;

/// The same field guide opens from Extras, first play and the pause menu.
public sealed class HowToPlay : MonoBehaviour
{
    private Button back, play;
    private GameObject previous;
    private RectTransform panel;

    public static HowToPlay Create(GameObject root, Image board, Button template, UnityAction close, UnityAction start = null)
    {
        var guide = root.AddComponent<HowToPlay>();
        var shade = root.AddComponent<Image>();
        shade.color = new Color32(15, 8, 4, 176);
        var rect = shade.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var wood = HudStyle.Block(rect, "Guide", 1400, 900, 0, board.color);
        wood.GetComponent<Image>().sprite = board.sprite;
        guide.panel = wood;
        Font font = template.GetComponentInChildren<Text>(true).font;
        void Heading(string text, int size, int y, int x = 0)
        {
            HudStyle.Label(wood, font, text, size, y, HudStyle.Gold, x == 0 ? 1100 : 550, 80, x).text = text;
        }

        Heading("How to Play", 60, 328);
        HudStyle.Label(wood, font, "Goal", 36, 253, HudStyle.Cream, 1160).text =
            "Defend the tower for five waves. Watch both sides!";
        Heading("Fire the ballista", 43, 157, -297);
        Heading("Between waves", 43, 157, 297);
        HudStyle.Block(wood, "Divider", 2, 414, -47, HudStyle.Gold);

        void Row(int column, int row, string keys, string action)
        {
            float x = column * 297, y = 70 - row * 96;
            var parts = keys.Split('/');
            float step = 168f / parts.Length;
            for (int i = 0; i < parts.Length; ++i)
            {
                float center = x - 272 + step * (i + .5f);
                float width = parts.Length > 1 ? 50 : parts[i].Length == 1 ? 72 : 160;
                var key = HudStyle.Block(wood, "Key " + parts[i], width, 64, y, Color.white, center);
                key.GetComponent<Image>().sprite = template.image.sprite;
                var cap = HudStyle.Label(key, font, "Keycap", 30, 0, HudStyle.Ink, width, 58);
                cap.GetComponent<Outline>().enabled = false;
                cap.text = parts[i];
            }
            var label = HudStyle.Label(wood, font, "Action", 32, y, HudStyle.Cream, 362, 90, x + 88);
            label.alignment = TextAnchor.MiddleLeft;
            label.text = action;
        }

        Row(-1, 0, "Mouse", "Aim left or right.");
        Row(-1, 1, "Left click", "Hold to charge. Release\nwhen dots turn gold.");
        Row(-1, 2, "R", "Reload early.");
        Row(-1, 3, "Esc", "Pause and see controls.");
        Row(1, 0, "1/2/3", "Choose a palisade,\nspikes or tar.");
        Row(1, 1, "Left click", "Place on a lit spot.\nStack spikes and tar.");
        Row(1, 2, "Z", "Undo the last trap.");
        Row(1, 3, "Space", "Start the next wave.");

        guide.back = MakeButton(wood, template, "Back", 0, -326, close);
        if (start != null)
        {
            guide.play = MakeButton(wood, template, "Play Midgard", 158, -326, start);
            guide.play.gameObject.SetActive(false);
            guide.play.image.color = HudStyle.Gold;
        }
        HudStyle.StyleButtons(wood.gameObject);
        return guide;
    }

    public static Button MakeButton(Transform parent, Button template, string title, float x, float y, UnityAction click)
    {
        var rect = HudStyle.Block(parent, title, 280, 86, y, template.image.color, x);
        var image = rect.GetComponent<Image>();
        image.sprite = template.image.sprite;
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(click);
        var label = HudStyle.Label(rect, template.GetComponentInChildren<Text>(true).font, "Caption", 37, 0, HudStyle.Ink, 260);
        label.GetComponent<Outline>().enabled = false;
        label.text = title;
        return button;
    }

    public void ShowFirstPlay()
    {
        play.gameObject.SetActive(true);
        ((RectTransform)back.transform).anchoredPosition = new Vector2(-158, -326);
        gameObject.SetActive(true);
    }

    private void OnEnable()
    {
        transform.SetAsLastSibling();
        Fit();
        var primary = play && play.gameObject.activeSelf ? play : back;
        // Limit keyboard navigation to this modal, including over the campaign map.
        back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = primary };
        if (play) play.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = back };
        if (EventSystem.current)
        {
            previous = EventSystem.current.currentSelectedGameObject;
            primary.Select();
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        if (panel && isActiveAndEnabled) Fit();
    }

    private void Fit()
    {
        var size = ((RectTransform)transform).rect.size;
        panel.localScale = Vector3.one * Mathf.Min(1, size.x / 1440f, size.y / 940f);
    }

    private void OnDisable()
    {
        if (play) play.gameObject.SetActive(false);
        if (back) ((RectTransform)back.transform).anchoredPosition = new Vector2(0, -326);
        if (previous && previous.activeInHierarchy && EventSystem.current) EventSystem.current.SetSelectedGameObject(previous);
    }
}
