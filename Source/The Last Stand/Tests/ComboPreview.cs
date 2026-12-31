using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Fresh Level2 shop in Play Mode: unity command script run --file Tests/ComboPreview.cs --entry ComboPreview.Run
public static class ComboPreview
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    private static void CheckPreview(int? price = null)
    {
        var label = GameObject.Find("Combo preview")?.GetComponent<Text>();
        string visible = label && label.isActiveAndEnabled ? label.text : "";
        string expected = price.HasValue ? $"Spikes + Tar   {price} gold   15 damage and 60% slower movement" : "";
        Check(visible == expected && label.preferredWidth <= label.rectTransform.rect.width, $"Expected '{expected}', got '{visible}'");
    }

    public static async Task<string> Run()
    {
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        var price = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .First(t => t.name == "Price" && t.parent.name == "Back Button").gameObject;
        var manager = Object.FindFirstObjectByType<TrapManagerScript>();
        var spots = Object.FindObjectsByType<TrapSpotScript>(FindObjectsSortMode.None)
            .Where(s => s.trapMode == TrapMode.Offense).ToArray();
        var spot = spots[0];
        var ghost = spot.GetComponent<SpriteRenderer>();
        var empty = spots[1].GetComponent<SpriteRenderer>();
        Check(level.buildMode && !manager.CanUndo && level.currentMoney == 0, "Start in fresh Level2 shop");
        int spikes = manager.GetPrice(TrapType.Spikes);
        int tar = manager.GetPrice(TrapType.Tar);
        level.UpdateMoney(spikes + tar);
        manager.HighlightSpots(TrapType.Spikes);
        CheckPreview();
        spot.BuildTrap();
        var original = spot.GetComponentInChildren<SpikesScript>();
        manager.HighlightSpots(TrapType.Tar);
        CheckPreview(tar);
        Check(!price.activeSelf, "Duplicate price during combo preview");
        var tint = ghost.color;
        var combo = ghost.sprite;
        var marker = spot.transform.Find("Canvas/Upgrade");
        Check(marker && marker.gameObject.activeInHierarchy && marker.GetComponentsInChildren<Graphic>()
            .All(g => !g.raycastTarget), "Missing marker or blocked click");
        foreach (var s in spots)
        {
            float x = Camera.main.WorldToViewportPoint(s.transform.position).x;
            Check(x > 0 && x < 1, "Off-screen trap spot");
        }
        Check(combo && combo != empty.sprite && tint != empty.color && original, "Missing upgrade highlight");
        spot.OnHover(true);
        Check(ghost.color == Color.white && ghost.sprite == combo && !original.gameObject.activeSelf, "Hover failed");
        spot.OnHover(false);
        Check(ghost.color == tint && original.gameObject.activeSelf, "Hover exit failed");
        manager.HighlightSpots(TrapType.Spikes);
        CheckPreview();
        Check(!marker.gameObject.activeInHierarchy, "Stale upgrade marker");
        Check(price.activeSelf, "Normal placement price did not return");
        manager.HighlightSpots(TrapType.Tar);
        spot.OnHover(true);
        manager.HideTrapSpots();
        CheckPreview();
        Check(!ghost.sprite && original.gameObject.activeSelf, "Cancel failed");
        manager.HighlightSpots(TrapType.Tar);
        spot.BuildTrap();
        CheckPreview();
        Check(level.currentMoney == 0 && spot.GetComponentInChildren<SpikeTarScript>(), "Incorrect upgrade charge");
        manager.UndoLast();
        Check(original.gameObject.activeSelf && level.currentMoney == tar, "Upgrade refund failed");
        manager.UndoLast();
        await Awaitable.NextFrameAsync();
        manager.HighlightSpots(TrapType.Tar);
        CheckPreview();
        spot.BuildTrap();
        manager.HighlightSpots(TrapType.Spikes);
        CheckPreview(spikes);
        manager.CommitBuild();
        CheckPreview();
        Check(!ghost.sprite && spot.GetComponentInChildren<TarScript>() && !manager.CanUndo, "Commit failed");
        return "PASS: both combo previews, hover, switch, cancel, purchase, undo and commit";
    }
}
