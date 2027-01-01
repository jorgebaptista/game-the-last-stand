using System.Collections;
using UnityEngine;

public class HoverTooltipScript : MonoBehaviour
{
    [Header("Settings")]
    [Space]
    [SerializeField]
    private GameObject tooltip;
    [SerializeField]
    private float tooltipTimer = 0.5f;
    public ShopTooltip Card { private get; set; }

    private void OnEnable()
    {
        tooltip.SetActive(false);
    }

    private void OnDisable() => ToggleTooltip(false);

    public void ToggleTooltip(bool toggle)
    {
        CancelInvoke(nameof(ShowTooltip));
        if (toggle && isActiveAndEnabled) Invoke(nameof(ShowTooltip), tooltipTimer);
        else Card?.Hide(this);
    }

    private void ShowTooltip()
    {
        Card?.Show(this);
    }
}
