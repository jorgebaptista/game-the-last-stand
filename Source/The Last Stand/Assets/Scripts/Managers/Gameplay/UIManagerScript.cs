using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class UIManagerScript : MonoBehaviour
{
    #region Variables
    [Header("HUD")]
    [Space]
    [SerializeField]
    private float lifeBarSpeed = 5f;
    [SerializeField]
    private Image lifeBarImage;

    [Space]
    [SerializeField]
    private Image[] ammoImages;

    [Space]
    [SerializeField]
    private Text moneyText;
    [Space]
    [SerializeField]
    private MoneyAnimation moneyAnimation;

    [System.Serializable]
    private struct MoneyAnimation
    {
        public GameObject gameObject;
        public Text symbol;
        public Text text;
    }

    private int moneyGathered;

    [Space]
    [SerializeField]
    private Text waveText;

    [Header("Build Mode")]
    [Space]
    [SerializeField]
    private GameObject buildModeCanvas;

    [SerializeField]
    private Text timerText;

    [Space]
    [SerializeField]
    private GameObject trapButtons;
    [SerializeField]
    private GameObject[] trapTooltips;
    [SerializeField]
    private GameObject trapBackButton;

    [Header("Pause Menu")]
    [Space]
    [SerializeField]
    private GameObject pauseCanvas;
    [SerializeField]
    private GameObject pauseMenu;
    [SerializeField]
    private GameObject[] pauseExtraMenus;

    private LevelManagerScript levelManager;
    private TrapManagerScript trapManager;
    private BallistaScript ballistaScript;
    private TrapButtonScript[] trapButtonScripts;
    private Text hint, skipLabel;
    private RectTransform skipButton;
    private Vector2 timedPosition;
    private int shownSeconds = -1;
    private bool teachShot, firstShop;
    public VolleyFeedback Feedback { get; private set; }
    #endregion

    private void Awake()
    {
        levelManager = GameObject.FindGameObjectWithTag("GameController").GetComponentInChildren<LevelManagerScript>();
        trapManager = GameObject.FindGameObjectWithTag("GameController").GetComponentInChildren<TrapManagerScript>();
        ballistaScript = GameObject.FindGameObjectWithTag("Player").GetComponent<BallistaScript>();
        trapButtonScripts = buildModeCanvas.GetComponentsInChildren<TrapButtonScript>(true);
        skipButton = timerText.transform.parent.GetComponentInChildren<Button>(true).GetComponent<RectTransform>();
        timedPosition = skipButton.anchoredPosition;
        skipLabel = skipButton.GetComponentInChildren<Text>(true);
        Transform hud = waveText.transform.parent.parent;
        Feedback = VolleyFeedback.Create(hud);
        hint = new GameObject("Volley hint", typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
        hint.rectTransform.SetParent(hud, false);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(.5f, 1f);
        hint.rectTransform.sizeDelta = new Vector2(1080, 78);
        hint.font = waveText.font;
        hint.fontSize = 42;
        hint.alignment = TextAnchor.MiddleCenter;
        hint.raycastTarget = false;
        hint.color = new Color32(255, 249, 218, 255);
        var outline = hint.GetComponent<Outline>();
        outline.effectColor = new Color32(35, 21, 12, 245);
        outline.effectDistance = new Vector2(2.5f, -2.5f);
    }

    private void Update()
    {
        if (Input.GetButtonDown("Cancel"))
        {
            if (trapBackButton.activeInHierarchy) CollapseTrapMenu();
            else TogglePauseScreen();
        }
        hint.enabled = !levelManager.isPaused && !trapBackButton.activeInHierarchy;
    }

    #region (HUD) - Heads Up Display
    public void UpdateLifeBar(float lifePointsPercentage)
    {
        StopCoroutine("UpdateLifeBarImage");
        StartCoroutine("UpdateLifeBarImage", lifePointsPercentage);
    }

    private IEnumerator UpdateLifeBarImage(float lifePointsPercentage)
    {
        while(lifePointsPercentage != lifeBarImage.fillAmount)
        {
            lifeBarImage.fillAmount = Mathf.MoveTowards(lifeBarImage.fillAmount, lifePointsPercentage, Time.deltaTime * lifeBarSpeed);
            yield return null;
        }
    }

    public void UpdateAmmoImages(int currentAmmo)
    {
        for (int i = 0; i < ammoImages.Length; i++) ammoImages[i].gameObject.SetActive(i < currentAmmo);
    }

    public void UpdateMoneyText(int money, int moneyGained)
    {
        moneyText.text = money.ToString();
        if (firstShop) ShowShopHint();
        if (moneyGained == 0) return;
        if (moneyAnimation.gameObject.activeInHierarchy && (moneyGained > 0) == (moneyGathered > 0))
            moneyGathered += moneyGained;
        else moneyGathered = moneyGained;

        if (moneyGained > 0)
        {
            moneyAnimation.symbol.text = "+";
            moneyAnimation.symbol.color = Color.green;
        }
        else
        {
            moneyAnimation.symbol.text = "-";
            moneyAnimation.symbol.color = Color.red;
        }

        moneyAnimation.text.text = Mathf.Abs(moneyGathered).ToString();
        moneyAnimation.gameObject.SetActive(true);
    }

    public void UpdateWaveText(int wave)
    {
        waveText.text = wave.ToString();
    }
    #endregion

    #region Build Mode UI
    public void ToggleBuildModeUI(bool toggle, bool untimed)
    {
        firstShop = untimed;
        hint.text = "";
        hint.rectTransform.anchoredPosition = new Vector2(0, untimed ? -305 : -194);
        skipLabel.text = untimed ? "Start" : "Skip";
        skipButton.anchoredPosition = untimed ? new Vector2(0, timedPosition.y) : timedPosition;
        timerText.enabled = !untimed;
        shownSeconds = -1;
        buildModeCanvas.SetActive(toggle);
        ballistaScript.ShowRepairCanvas(toggle);
        if (firstShop) ShowShopHint();
        if (!toggle && teachShot) TeachShot();
    }

    private void ShowShopHint()
    {
        hint.text = levelManager.currentMoney >= trapManager.GetPrice(TrapType.Spikes)
            ? "Choose spikes or tar, or save your gold" : "Press Start when ready";
    }

    public void UpdateBuildModeTimer(int time, bool opening)
    {
        if (time == shownSeconds) return;
        shownSeconds = time;
        if (opening) hint.text = "Get ready   " + Mathf.Max(1, time);
        else timerText.text = time.ToString();
    }

    public void TeachShot()
    {
        teachShot = true;
        hint.text = "Hold left mouse to charge. Release to fire.";
    }

    public void ChargedShotFired()
    {
        if (!teachShot) return;
        teachShot = false;
        hint.text = "";
    }

    public void CollapseTrapMenu(bool enabled = true)
    {
        trapBackButton.SetActive(!enabled);
        trapButtons.SetActive(enabled);

        if (enabled)
        {
            foreach (GameObject tooltip in trapTooltips) tooltip.SetActive(false);
            trapManager.HideTrapSpots();
            ballistaScript.ShowRepairCanvas(levelManager.buildMode);
        }
    }

    public void UpdateTrapMenu()
    {
        foreach (TrapButtonScript trapButtonScript in trapButtonScripts)
        {
            trapButtonScript.UpdateButton();
        }
    }
    #endregion

    #region Pause
    public void TogglePauseScreen()
    {
        if (!levelManager.isPaused) pauseCanvas.SetActive(true);
        else CollapsePauseScreens();
    }

    private void CollapsePauseScreens()
    {
        for (int i = 0; i < pauseExtraMenus.Length; ++i)
        {
            if (pauseExtraMenus[i].activeInHierarchy)
            {
                pauseExtraMenus[i].SetActive(false);
                pauseMenu.SetActive(true);
                return;
            }
        }
        pauseCanvas.SetActive(false);
    }
    #endregion

    #region Scene Manager Calls
    public void LoadScene(string scene)
    {
        SceneManagerScript.instance.LoadScene(scene);
    }

    public void RestartScene()
    {
        SceneManagerScript.instance.RestartScene();
    }

    public void WinGame()
    {
        SceneManagerScript.instance.LoadMenuAndCredits();
    }
    #endregion
}
