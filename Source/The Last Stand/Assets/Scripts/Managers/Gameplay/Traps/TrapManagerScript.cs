using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum TrapType
{
    Palisade,
    Spikes,
    Tar
}

public enum TrapMode
{
    Defense,
    Offense
}

public class TrapManagerScript : MonoBehaviour
{
    [Header("Trap Settings")]
    [Space]
    [SerializeField]
    private TrapList[] trapList;
    [Space]
    [SerializeField]
    private CraftList[] craftList;

    [System.Serializable]
    private struct TrapList
    {
        public TrapType trapType;

        [Space]
        public Sprite hotspotSprite;
        public GameObject prefab;

        [Space]
        public int price;
        public bool isCraftable;
    }

    [System.Serializable]
    private struct CraftList
    {
        public TrapType trapType;
        public TrapType trapType2;

        [Space]
        public Sprite hotspotSprite;
        public GameObject prefab;
    }

    private GameObject[] trapSpots;
    private LevelManagerScript level;
    private UIManagerScript ui;
    private readonly Stack<(TrapSpotScript spot, GameObject placed, GameObject previous,
        TrapType previousType, int price)> purchases = new();

    private void Awake()
    {
        trapSpots = GameObject.FindGameObjectsWithTag("Trap");
        var controller = GameObject.FindGameObjectWithTag("GameController");
        level = controller.GetComponentInChildren<LevelManagerScript>();
        ui = controller.GetComponentInChildren<UIManagerScript>();
    }

    internal void RecordPurchase(TrapSpotScript spot, GameObject placed, GameObject previous,
        TrapType previousType, int price)
    {
        purchases.Push((spot, placed, previous, previousType, price));
        level.UpdateMoney(-price);
        RefreshShop();
    }

    private void RefreshShop()
    {
        ui.CollapseTrapMenu();
        ui.UpdateTrapMenu();
    }

    /// <summary>Whether the current shop has a surviving purchase to refund.</summary>
    public bool CanUndo
    {
        get
        {
            if (!level || !level.buildMode) return false;
            foreach (var purchase in purchases)
                if (purchase.spot && purchase.spot.ContainsTrap(purchase.placed)) return true;
            return false;
        }
    }

    /// <summary>Refund the latest surviving purchase and restore any trap it upgraded.</summary>
    public void UndoLast()
    {
        if (!CanUndo) return;
        while (purchases.Count > 0)
        {
            var purchase = purchases.Pop();
            if (!purchase.spot || !purchase.spot.ContainsTrap(purchase.placed)) continue;
            purchase.spot.RestoreTrap(purchase.previous, purchase.previousType);
            level.UpdateMoney(purchase.price);
            RefreshShop();
            return;
        }
    }

    /// <summary>Finalize upgrades and close the refund window before starting combat.</summary>
    public void CommitBuild()
    {
        HideTrapSpots();
        foreach (var purchase in purchases)
            if (purchase.previous) Destroy(purchase.previous);
        purchases.Clear();
    }

    public void HighlightSpots(TrapType trapType)
    {
        HideTrapSpots();
        if (!level.buildMode || !TryGetTrap(trapType, out var trap) || level.currentMoney < trap.price) return;
        var trapMode = trapType == TrapType.Palisade ? TrapMode.Defense : TrapMode.Offense;
        bool hasCombo = false;
        foreach (GameObject trapSpot in trapSpots)
        {
            TrapSpotScript trapSpotScript = trapSpot.GetComponent<TrapSpotScript>();

            if (trapSpotScript.trapMode == trapMode && trapSpotScript.isEmpty)
            {
                trapSpotScript.HighLight(trapType, trap.hotspotSprite, trap.prefab, trap.price, trap.isCraftable);
            }
            else if (trapSpotScript.CanUpgrade)
            {
                foreach (CraftList craft in craftList)
                {
                    if (trapSpotScript.trapType == craft.trapType && trapType == craft.trapType2 || 
                        trapSpotScript.trapType == craft.trapType2 && trapType == craft.trapType)
                    {
                        trapSpotScript.HighLight(trapType, craft.hotspotSprite, craft.prefab, trap.price, false);
                        hasCombo = true;
                        break;
                    }
                }
            }
        }
        if (hasCombo) ui.ShowComboPreview($"Spikes + Tar   {trap.price} gold   Slow and damage");
    }

    public void HideTrapSpots()
    {
        ui.ShowComboPreview(null);
        foreach (GameObject trapSpot in trapSpots)
        {
            trapSpot.GetComponent<TrapSpotScript>().HideSpotLight();
        }
    }

    public int GetPrice(TrapType trapType) => TryGetTrap(trapType, out var trap) ? trap.price : 0;

    private bool TryGetTrap(TrapType trapType, out TrapList result)
    {
        foreach (var trap in trapList)
        {
            if (trapType != trap.trapType) continue;
            result = trap;
            return true;
        }
        result = default;
        return false;
    }
}
