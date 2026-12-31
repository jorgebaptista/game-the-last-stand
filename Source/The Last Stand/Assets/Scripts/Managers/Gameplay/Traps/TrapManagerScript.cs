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
        if (!level.buildMode || level.currentMoney < GetPrice(trapType)) return;
        foreach (GameObject trapSpot in trapSpots)
        {
            TrapSpotScript trapSpotScript = trapSpot.GetComponent<TrapSpotScript>();

            //can be optimized
            TrapMode trapMode;
            if (trapType == TrapType.Palisade) trapMode = TrapMode.Defense;
            else trapMode = TrapMode.Offense;

            if (trapSpotScript.trapMode == trapMode && trapSpotScript.isEmpty)
            {
                foreach (TrapList trap in trapList)
                {
                    if (trap.trapType == trapType)
                    {
                        trapSpotScript.HighLight(trapType, trap.hotspotSprite, trap.prefab, trap.price, trap.isCraftable);
                        break;
                    }
                }
            }
            else if (!trapSpotScript.isEmpty && trapSpotScript.isCraftable)
            {
                foreach (CraftList craft in craftList)
                {
                    if (trapSpotScript.trapType == craft.trapType && trapType == craft.trapType2 || 
                        trapSpotScript.trapType == craft.trapType2 && trapType == craft.trapType)
                    {
                        foreach (TrapList trap in trapList)
                        {
                            if (trap.trapType == trapType)
                            {
                                trapSpotScript.HighLight(trapType, craft.hotspotSprite, craft.prefab, trap.price, false);
                                break;
                            }
                        }
                    }
                }
            }
        }
    }

    public void HideTrapSpots()
    {
        foreach (GameObject trapSpot in trapSpots)
        {
            trapSpot.GetComponent<TrapSpotScript>().HideSpotLight();
        }
    }

    public int GetPrice(TrapType trapType)
    {
        int price = 0;

        foreach (TrapList trap in trapList)
        {
            if (trapType == trap.trapType)
            {
                price = trap.price;
                break;
            }
        }
        return price;
    }
}
