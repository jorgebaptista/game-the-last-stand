using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Run from a fresh Level2 shop with the pointer away from the buttons.
public static class ShopCard
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    private static async Task Hover(HoverTooltipScript icon)
    {
        icon.ToggleTooltip(true);
        await Awaitable.WaitForSecondsAsync(1.1f);
        var card = GameObject.Find("Shop tooltip");
        Check(card && card.GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget), "Missing or interactive card");
        foreach (var label in card.GetComponentsInChildren<Text>())
            Check(label.preferredWidth <= label.rectTransform.rect.width &&
                label.preferredHeight <= label.rectTransform.rect.height, "Text clipped: " + label.text);
    }

    private static string Read(string label) => GameObject.Find("Shop tooltip").transform.Find(label).GetComponent<Text>().text;

    public static async Task<string> Run()
    {
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        var tower = Object.FindFirstObjectByType<BallistaScript>();
        var traps = Object.FindFirstObjectByType<TrapManagerScript>();
        var buttons = Object.FindObjectsByType<TrapButtonScript>(FindObjectsSortMode.None);
        Check(buttons.Length == 3 && level.buildMode && level.currentMoney == 0, "Start in fresh Level2");
        foreach (var button in buttons)
        {
            var icon = button.GetComponent<HoverTooltipScript>();
            await Hover(icon);
            Check(Read("Effect") == traps.Describe(button.Type) &&
                Read("Action") == $"Need {traps.GetPrice(button.Type)} more gold", "Wrong price or effect");
            icon.ToggleTooltip(false);
            Check(!GameObject.Find("Shop tooltip"), "Card stayed on exit");
        }
        tower.TakeDamage(30);
        tower.ShowRepairCanvas();
        level.UpdateMoney(tower.repairPrice * 2);
        await Hover(tower.GetComponentInChildren<HoverTooltipScript>());
        Check(Read("Effect").StartsWith("Restores 25 HP"), "Wrong repair preview");
        tower.Repair();
        Check(Read("Effect").StartsWith("Restores 5 HP"), "Repair preview ignored health cap");
        tower.Repair();
        Check(!GameObject.Find("Shop tooltip") && tower.HealthPercent == 100 && level.currentMoney == 0, "Repair did not close");
        await Hover(buttons[0].GetComponent<HoverTooltipScript>());
        level.ToggleBuildMode(false);
        Check(!GameObject.Find("Shop tooltip") && Object.FindFirstObjectByType<WaveBanner>(), "Shop failed to yield to wave");
        return "PASS: three trap cards, affordability, capped repairs, text fit and wave start";
    }
}
