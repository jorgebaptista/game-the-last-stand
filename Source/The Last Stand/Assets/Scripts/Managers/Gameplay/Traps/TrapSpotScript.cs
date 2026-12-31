using UnityEngine;

using UnityEngine.UI;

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

    internal bool CanUpgrade => !isEmpty && isCraftable && currentTrap;
    private Color previewColor;
    private GameObject upgradeMarker;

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
        previewColor = CanUpgrade ? new Color(0.35f, 1f, 1f) : new Color(1, 1, 1, hoverTransparency);
        mySpriteRenderer.color = previewColor;
        if (CanUpgrade && !upgradeMarker) upgradeMarker = CreateMarker();
        if (upgradeMarker) upgradeMarker.SetActive(CanUpgrade);

        currentTrapPrefab = prefab;

        currentPrice = price;
        isCurrentCraftable = craftable;
    }

    // Attach the plus to the socket's world-space canvas so it stays aligned on resize.
    private GameObject CreateMarker()
    {
        RectTransform Block(Transform parent, Vector2 size, Color32 color, float angle)
        {
            var image = new GameObject("Upgrade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = size;
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            return image.rectTransform;
        }

        var cyan = new Color32(148, 255, 246, 255);
        var rim = Block(canvas.transform, Vector2.one * .72f, cyan, 45);
        rim.anchoredPosition = new Vector2(0, .85f);
        var face = Block(rim, Vector2.one * .61f, new Color32(46, 28, 16, 255), 0);
        Block(face, new Vector2(.51f, .11f), cyan, 45);
        Block(face, new Vector2(.51f, .11f), cyan, -45);
        return rim.gameObject;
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
        mySpriteRenderer.color = hovering ? Color.white : previewColor;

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
