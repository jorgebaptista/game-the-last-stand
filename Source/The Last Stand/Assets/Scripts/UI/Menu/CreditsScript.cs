using UnityEngine;

using UnityEngine.UI;

public class CreditsScript : MonoBehaviour
{
    public bool winGame;

    private void Awake()
    {
        var scroll = GetComponentInChildren<Animator>(true);
        scroll.updateMode = AnimatorUpdateMode.UnscaledTime;
        var oldBack = transform.Find("Back Button");
        if (oldBack) oldBack.gameObject.SetActive(false);
        if (winGame && !GetComponent<GraphicRaycaster>()) gameObject.AddComponent<GraphicRaycaster>();
        var font = scroll.GetComponentInChildren<Text>(true).font;
        var rect = HudStyle.Block(transform, "Skip credits", 244, 72, 0, HudStyle.Ink);
        rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-152, -66);
        var image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(Finish);
        HudStyle.Block(rect, "Trim", 234, 62, 0, HudStyle.Gold);
        HudStyle.Block(rect, "Wood", 228, 56, 0, new Color32(103, 53, 26, 255));
        HudStyle.Label(rect, font, "Hint", 32, 0, HudStyle.Cream, 222).text = "Skip (Esc)";
    }

    private void Update()
    {
        // The menu handles Escape itself when opening credits through Extras.
        if (winGame && Input.GetButtonDown("Cancel")) Finish();
    }

    public void Finish()
    {
        if (!winGame) transform.parent.GetChild(0).gameObject.SetActive(true);
        gameObject.SetActive(false);
    }
}
