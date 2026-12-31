using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Handle Space before the default UI module can submit a previously selected trap.
[DefaultExecutionOrder(-50)]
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
    private Text waveDetail;
    private Text comboPreview;
    private GameObject placementPrice;
    private BossBanner bossBanner;
    private EnemyScript boss;
    private float displayedHealth;
    private ApproachCue approach;
    private Camera gameCamera;
    private float baseSize, lastAspect;
    private Button undo;
    private string preview;
    public int HealthPercent => ballistaScript.HealthPercent;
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
        gameCamera = Camera.main;
        baseSize = gameCamera.orthographicSize;
        FitBattlefield();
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
        waveDetail = Instantiate(hint, hud);
        waveDetail.name = "Incoming enemies";
        waveDetail.fontSize = 34;
        comboPreview = Instantiate(waveDetail, hud);
        comboPreview.name = "Combo preview";
        placementPrice = trapBackButton.transform.Find("Price").gameObject;
        comboPreview.rectTransform.anchoredPosition = new Vector2(0, -332);
        comboPreview.color = new Color32(162, 255, 247, 255);
        approach = ApproachCue.Create(hud);
        bossBanner = BossBanner.Create(hud, waveText.font);
        waveText.fontSize = 50;
        undo = CreateUndoButton();
        foreach (var trap in trapButtonScripts)
        {
            var key = Instantiate(hint, trap.transform);
            key.name = "Shortcut";
            key.rectTransform.sizeDelta = new Vector2(48, 48);
            key.rectTransform.anchoredPosition = new Vector2(-42, -8);
            key.fontSize = 33;
            key.text = ((int)trap.Type + 1).ToString();
        }
    }

    private Button CreateUndoButton()
    {
        var button = new GameObject("Undo purchase", typeof(RectTransform), typeof(Image), typeof(Button))
            .GetComponent<Button>();
        var rect = (RectTransform)button.transform;
        rect.SetParent(skipButton.parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
        rect.pivot = skipButton.pivot;
        rect.sizeDelta = new Vector2(190, 64);
        var image = button.GetComponent<Image>();
        image.sprite = skipButton.GetComponent<Image>().sprite;
        image.color = skipButton.GetComponent<Image>().color;
        button.targetGraphic = image;
        button.colors = skipButton.GetComponent<Button>().colors;
        button.onClick.AddListener(UndoPurchase);
        var label = Instantiate(skipLabel, rect);
        label.text = "Undo (Z)";
        label.fontSize = 31;
        button.gameObject.SetActive(false);
        return button;
    }

    private void UndoPurchase()
    {
        if (!levelManager.isPaused) trapManager.UndoLast();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && levelManager && !levelManager.isPaused && !pauseCanvas.activeSelf)
            TogglePauseScreen();
    }

    /// Show the upgrade price only while a compatible placement is selected.
    public void ShowComboPreview(string text)
    {
        comboPreview.text = text ?? "";
        placementPrice.SetActive(string.IsNullOrEmpty(text));
    }

    /// Preview the actual side selected by the wave manager.
    public void WarnApproach(bool fromLeft, bool giant, float delay)
    {
        approach.Schedule(fromLeft, giant, delay);
    }

    /// Follow the single marked enemy from its initial spawn through its last hit.
    public void TrackBoss(EnemyScript actor, bool fromLeft)
    {
        boss = actor;
        displayedHealth = actor.CurrentHealth;
        bossBanner.Show(fromLeft, displayedHealth);
    }

    private void LateUpdate()
    {
        if (!boss) return;
        if (!boss.isActiveAndEnabled || !boss.HasHealth)
        {
            bossBanner.Hide();
            boss = null;
        }
        else if (boss.CurrentHealth != displayedHealth)
        {
            displayedHealth = boss.CurrentHealth;
            bossBanner.SetHealth(displayedHealth);
        }
    }

    // Keep the outside trap sockets in view in narrower windows without moving any actors.
    private void FitBattlefield()
    {
        float aspect = gameCamera.aspect;
        if (aspect <= 0 || lastAspect == aspect) return;
        lastAspect = aspect;
        gameCamera.orthographicSize = baseSize * Mathf.Max(1f, (16f / 9f) / aspect);
        gameCamera.backgroundColor = new Color32(27, 18, 14, 255);
    }

    private void Update()
    {
        FitBattlefield();
        if (Input.GetButtonDown("Cancel"))
        {
            if (trapBackButton.activeInHierarchy) CollapseTrapMenu();
            else TogglePauseScreen();
        }
        hint.enabled = !levelManager.isPaused && !trapBackButton.activeInHierarchy && comboPreview.text.Length == 0;
        if (!buildModeCanvas.activeInHierarchy || levelManager.isPaused) return;
        undo.gameObject.SetActive(trapManager.CanUndo);
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            levelManager.ToggleBuildMode(false);
        }
        else if (Input.GetKeyDown(KeyCode.Z)) UndoPurchase();
        else if (Input.GetKeyDown(KeyCode.Alpha1)) SelectTrap(TrapType.Palisade);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectTrap(TrapType.Spikes);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectTrap(TrapType.Tar);
    }

    private void SelectTrap(TrapType type)
    {
        foreach (var button in trapButtonScripts)
            if (button.Type == type) button.HighlightTraps();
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

    public void UpdateWaveText(int wave, int total, WaveScript.EnemyList[] enemies)
    {
        waveText.text = wave + "/" + total;
        preview = "";
        foreach (var enemy in enemies)
        {
            if (enemy.amount <= 0) continue;
            if (preview.Length > 0) preview += "    ";
            string type = enemy.enemyType == EnemyType.DarkElf
                ? (enemy.amount == 1 ? "Dark Elf" : "Dark Elves") : enemy.enemyType.ToString();
            preview += enemy.amount + " " + type;
        }
    }

    public void ShowRemaining(int count)
    {
        waveDetail.rectTransform.anchoredPosition = new Vector2(0, -170);
        waveDetail.text = count > 0 ? count + " left" : "Wave cleared!";
    }
    #endregion

    #region Build Mode UI
    public void ToggleBuildModeUI(bool toggle, bool untimed)
    {
        firstShop = untimed;
        hint.text = "";
        hint.rectTransform.anchoredPosition = new Vector2(0, untimed ? -331 : -229);
        skipLabel.text = untimed ? "Start" : "Skip";
        skipButton.anchoredPosition = untimed ? new Vector2(0, timedPosition.y) : timedPosition;
        ((RectTransform)undo.transform).anchoredPosition = new Vector2(untimed ? 185 : 233, timedPosition.y);
        undo.gameObject.SetActive(false);
        waveDetail.rectTransform.anchoredPosition = new Vector2(0, -271);
        waveDetail.text = toggle ? preview : "";
        if (toggle) ballistaScript.Restock();
        else trapManager.CommitBuild();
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
            ? "Choose spikes or tar, or save your gold" : "Start the wave with Space";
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
    /// Keep the scene's existing navigation buttons and artwork on every results panel.
    public void ShowResults(GameObject screen, bool won)
    {
        approach.gameObject.SetActive(false);
        bossBanner.Hide();
        boss = null;
        var panel = (RectTransform)screen.transform.Find("Popup/Panel");
        panel.sizeDelta = new Vector2(900, 600);
        var prompt = panel.Find("Text").GetComponent<Text>();
        var buttons = (RectTransform)panel.Find("Buttons");
        buttons.anchoredPosition = new Vector2(0, -117);
        bool last = won && buttons.childCount == 1;
        var score = levelManager.Score;
        if (won) StarRating.Create(panel, score.Stars(HealthPercent), 270, 125);
        prompt.rectTransform.anchoredPosition = new Vector2(0, 0);
        prompt.rectTransform.sizeDelta = new Vector2(770, 480);
        prompt.color = new Color32(255, 248, 225, 255);
        prompt.supportRichText = true;
        prompt.fontSize = 35;
        prompt.alignment = TextAnchor.MiddleCenter;
        string title = last ? "Campaign complete!" : won ? "World defended!" : "The tower fell";
        string accuracy = score.Shots > 0 ? score.Accuracy + "%" : "No shots";
        string next = last ? "Thank you for playing!" : won ? "Play the next level?" : "Try again?";
        prompt.text = "<size=48><color=#FFD784>" + title + "</color></size>\n\n\n" +
            "Kills  " + score.Kills + "     Trap kills  " + score.TrapKills + "\n" +
            "Accuracy  " + accuracy + "     Health  " + HealthPercent + "%\n" +
            "<size=28>Bonus stars for " + CampaignScore.HealthGoal + "% health and " + CampaignScore.AccuracyGoal +
            "% accuracy</size>\n\n" + next + "\n\n";
    }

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
