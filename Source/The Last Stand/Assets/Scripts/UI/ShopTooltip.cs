using UnityEngine;
using UnityEngine.UI;

/// One non-interactive card shared by the three shop icons and the tower repair button.
public sealed class ShopTooltip
{
    private readonly RectTransform panel;
    private readonly Text title, price, effect, action;
    private readonly LevelManagerScript level;
    private readonly TrapManagerScript traps;
    private readonly BallistaScript tower;
    private HoverTooltipScript owner;

    public ShopTooltip(Transform parent, Font font, LevelManagerScript level, TrapManagerScript traps, BallistaScript tower)
    {
        this.level = level;
        this.traps = traps;
        this.tower = tower;
        panel = new GameObject("Shop tooltip", typeof(RectTransform)).GetComponent<RectTransform>();
        panel.SetParent(parent, false);
        panel.sizeDelta = new Vector2(504, 224);
        HudStyle.Frame(panel);
        HudStyle.Block(panel, "Divider", 444, 2, 40, HudStyle.Gold);
        title = HudStyle.Label(panel, font, "Item", 39, 72, HudStyle.Cream, 254, 54, -95);
        title.alignment = TextAnchor.MiddleLeft;
        price = HudStyle.Label(panel, font, "Price", 32, 72, HudStyle.Gold, 190, 54, 127);
        price.alignment = TextAnchor.MiddleRight;
        effect = HudStyle.Label(panel, font, "Effect", 30, -5, HudStyle.Cream, 464, 86);
        action = HudStyle.Label(panel, font, "Action", 30, -73, HudStyle.Gold, 460, 54);
        panel.gameObject.SetActive(false);
    }

    public void Show(HoverTooltipScript source)
    {
        if (level.isPaused || !level.buildMode) return;
        owner = source;
        panel.gameObject.SetActive(true);
        Refresh();
    }

    public void Hide(HoverTooltipScript source)
    {
        if (panel && source == owner)
        {
            panel.gameObject.SetActive(false);
            owner = null;
        }
    }

    public void Refresh()
    {
        if (!owner) return;
        bool trap = owner.TryGetComponent(out TrapButtonScript button);
        int cost = trap ? traps.GetPrice(button.Type) : tower.repairPrice;
        title.text = trap ? button.Type.ToString() : "Repair";
        price.text = cost + " gold";
        effect.text = trap ? traps.Describe(button.Type)
            : $"Restores {tower.RepairAmount:0.#} HP\nTower health: {tower.HealthPercent}%";
        int missing = cost - level.currentMoney;
        action.text = missing > 0 ? $"Need {missing} more gold" : trap ? "Click to choose a spot" : "Click to repair";
        action.color = missing > 0 ? HudStyle.Shortfall : HudStyle.Gold;
        float offset = Mathf.Min(510, ((RectTransform)panel.parent).rect.width * .5f - 260);
        panel.anchoredPosition = new Vector2(trap && button.Type == TrapType.Tar ? -offset : offset, trap ? 93 : -170);
    }
}
