using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// Run in a fresh Level2 shop with unity command script run --file Tests/Undo.cs --entry Undo.Run
public static class Undo
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    public static async Task<string> Run()
    {
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        var manager = Object.FindFirstObjectByType<TrapManagerScript>();
        var spots = Object.FindObjectsByType<TrapSpotScript>(FindObjectsSortMode.None);
        var offense = spots.First(s => s.trapMode == TrapMode.Offense);
        var defense = spots.First(s => s.trapMode == TrapMode.Defense);
        Check(level.buildMode && !manager.CanUndo && level.currentMoney == 0, "Start in fresh Level2 shopping mode");
        int spikes = manager.GetPrice(TrapType.Spikes);
        int tar = manager.GetPrice(TrapType.Tar);
        int wall = manager.GetPrice(TrapType.Palisade);
        int budget = spikes + tar + wall;
        manager.HighlightSpots(TrapType.Spikes);
        offense.BuildTrap();
        Check(offense.isEmpty && !manager.CanUndo, "Unaffordable purchase");
        level.UpdateMoney(budget);
        manager.HighlightSpots(TrapType.Palisade);
        offense.BuildTrap();
        Check(offense.isEmpty, "Selection survived switching trap types");
        defense.BuildTrap();
        var originalWall = defense.GetComponentInChildren<PalisadeScript>();
        manager.HighlightSpots(TrapType.Spikes);
        offense.BuildTrap();
        var original = offense.GetComponentInChildren<SpikesScript>();
        manager.HighlightSpots(TrapType.Tar);
        offense.OnHover(true);
        offense.BuildTrap();
        Check(level.currentMoney == 0 && offense.GetComponentInChildren<SpikeTarScript>(), "Combo purchase failed");
        manager.UndoLast();
        Check(original && offense.GetComponentInChildren<SpikesScript>() == original &&
            offense.isCraftable && offense.trapType == TrapType.Spikes && level.currentMoney == tar, "Spikes lost on undo");
        manager.HighlightSpots(TrapType.Tar);
        offense.OnHover(true);
        manager.UndoLast();
        offense.BuildTrap();
        Check(offense.isEmpty && !offense.isCraftable && level.currentMoney == spikes + tar, "Stale click or wrong refund");
        manager.CommitBuild();
        originalWall.TakeDamage(80);
        manager.UndoLast();
        Check(!manager.CanUndo && !defense.isEmpty && level.currentMoney == spikes + tar, "Committed wall refunded");

        manager.HighlightSpots(TrapType.Tar);
        offense.BuildTrap();
        var oldTar = offense.GetComponentInChildren<TarScript>();
        manager.CommitBuild();
        manager.HighlightSpots(TrapType.Spikes);
        offense.OnHover(true);
        manager.HideTrapSpots();
        Check(oldTar && oldTar.gameObject.activeSelf, "Cancelled preview hid tar");
        manager.HighlightSpots(TrapType.Spikes);
        offense.BuildTrap();
        await Awaitable.NextFrameAsync();
        manager.UndoLast();
        Check(oldTar && offense.GetComponentInChildren<TarScript>() == oldTar && offense.isCraftable &&
            offense.trapType == TrapType.Tar && !manager.CanUndo && level.currentMoney == spikes, "Prior wave tar lost");
        manager.HighlightSpots(TrapType.Spikes);
        offense.BuildTrap();
        manager.CommitBuild();
        await Awaitable.NextFrameAsync();
        Check(!oldTar && offense.GetComponentInChildren<SpikeTarScript>() && !manager.CanUndo, "Combo commit failed");
        originalWall.TakeDamage(20);
        Check(defense.isEmpty, "Wall damage was reset");
        level.UpdateMoney(wall);
        manager.HighlightSpots(TrapType.Palisade);
        defense.BuildTrap();
        manager.UndoLast();
        Check(defense.isEmpty && level.currentMoney == wall && !manager.CanUndo, "Replacement wall refund failed");
        await Awaitable.NextFrameAsync();
        manager.HighlightSpots(TrapType.Palisade);
        defense.BuildTrap();
        defense.GetComponentInChildren<PalisadeScript>().TakeDamage(100);
        manager.UndoLast();
        Check(!manager.CanUndo && level.currentMoney == 0, "Destroyed wall refunded");
        return "PASS: stale clicks, multiple refunds, both combos, commit, damaged and replaced palisade";
    }
}
