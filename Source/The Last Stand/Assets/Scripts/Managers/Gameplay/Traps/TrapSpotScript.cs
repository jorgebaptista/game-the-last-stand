using UnityEngine;

public class TrapSpotScript : MonoBehaviour
{
    [Header("Settings")]
    [Space]
    public TrapMode trapMode;
    [Space]
    [SerializeField]
    private float hoverTransparency = 0.5f;

    [Space]
    [SerializeField]
    private Transform trapSpot;

    [Space]
    [SerializeField]
    private string trapPlaceSound = "Trap_Place";

    private int currentPrice;

    [HideInInspector]
    public bool isEmpty, isCraftable;

    private bool isCurrentCraftable;

    [HideInInspector]
    public TrapType trapType;
    private TrapType selectedTrap;

    private Sprite currentHotspotSprite;

    private GameObject canvas;
    private GameObject currentTrapPrefab;

    private SpriteRenderer mySpriteRenderer;

    private LevelManagerScript levelManager;
    private TrapManagerScript trapManager;
    private GameObject currentTrap;

    private void Awake()
    {
        levelManager = GameObject.FindGameObjectWithTag("GameController").GetComponentInChildren<LevelManagerScript>();
        trapManager = GameObject.FindGameObjectWithTag("GameController").GetComponentInChildren<TrapManagerScript>();

        mySpriteRenderer = GetComponent<SpriteRenderer>();
        canvas = GetComponentInChildren<Canvas>().gameObject;

        isEmpty = true;
        isCraftable = false;
    }

    public void HighLight(TrapType trap, Sprite hotspotSprite, GameObject prefab, int price, bool craftable)
    {
        canvas.SetActive(true);

        selectedTrap = trap;
        currentHotspotSprite = hotspotSprite;

        mySpriteRenderer.sprite = currentHotspotSprite;
        mySpriteRenderer.color = new Color(1, 1, 1, hoverTransparency);

        currentTrapPrefab = prefab;

        currentPrice = price;
        isCurrentCraftable = craftable;
    }

    public void HideSpotLight()
    {
        currentTrapPrefab = null;
        if (isCraftable && currentTrap) currentTrap.SetActive(true);
        canvas.SetActive(false);
        mySpriteRenderer.sprite = null;
    }

    public void OnHover(bool hovering)
    {
        mySpriteRenderer.color = hovering ? Color.white : new Color(1, 1, 1, hoverTransparency);

        if (currentTrapPrefab && isCraftable && currentTrap)
        {
            currentTrap.SetActive(!hovering);
        }
    }

    internal bool ContainsTrap(GameObject trap) => !isEmpty && trap && currentTrap == trap;

    internal void RestoreTrap(GameObject previous, TrapType previousType)
    {
        // Destroy runs at frame end. Disable immediately for consecutive actions in this frame.
        currentTrap.SetActive(false);
        Destroy(currentTrap);
        currentTrap = previous;
        trapType = previousType;
        isEmpty = !previous;
        isCraftable = !isEmpty;
        if (previous) previous.SetActive(true);
    }

    public void BuildTrap()
    {
        if (!levelManager.buildMode || !currentTrapPrefab || !canvas.activeInHierarchy ||
            levelManager.currentMoney < currentPrice || (!isEmpty && (!isCraftable || !currentTrap))) return;

        // A dismissed palisade can still exist until frame end, but its spot is already empty.
        var previous = isEmpty ? null : currentTrap;
        var previousType = trapType;
        if (previous) previous.SetActive(false);
        currentTrap = Instantiate(currentTrapPrefab, trapSpot);
        currentTrap.transform.position = transform.position;
        if (isCurrentCraftable && currentTrap.TryGetComponent(out Animator animator))
            animator.keepAnimatorStateOnDisable = true;
        trapType = selectedTrap;
        isEmpty = false;
        isCraftable = isCurrentCraftable;

        trapManager.RecordPurchase(this, currentTrap, previous, previousType, currentPrice);
        AudioManagerScript.instance.PlaySound(trapPlaceSound, name);
    }
}
