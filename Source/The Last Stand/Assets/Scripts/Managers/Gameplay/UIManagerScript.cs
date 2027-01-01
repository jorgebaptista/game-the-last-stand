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
    private ShopTooltip card;
    private HowToPlay guide;
    public WaveBanner Waves { get; private set; }
    private EnemyScript boss;
    private float displayedHealth;
    private ApproachCue approach;
    private Camera gameCamera;
    private float baseSize, lastAspect;
    private Button undo;
    private RectTransform forge;
    private Text forgeTitle, forgeDetail;
    private int shownHeavy = -1;
    public bool ForgeClick { get; private set; }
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
        hint = HudStyle.Label(hud, waveText.font, "Volley hint", 42, 0, HudStyle.Cream, 1080, 78);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(.5f, 1f);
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
        Waves = WaveBanner.Create(hud, waveText.font);
        forge = new GameObject("Heavy bolts", typeof(RectTransform)).GetComponent<RectTransform>();
        forge.SetParent(hud, false);
        forge.anchorMin = forge.anchorMax = new Vector2(0, 1);
        forge.sizeDelta = new Vector2(400, 104);
        forge.anchoredPosition = new Vector2(230, -230);
        HudStyle.Frame(forge);
        forgeTitle = HudStyle.Label(forge, waveText.font, "Purchase", 31, 20, HudStyle.Gold, 384, 44);
        forgeDetail = HudStyle.Label(forge, waveText.font, "Effect", 28, -20, HudStyle.Cream, 384, 44);
        forge.gameObject.SetActive(false);
        card = new ShopTooltip(buildModeCanvas.transform, waveText.font, levelManager, trapManager, ballistaScript);
        foreach (var hover in buildModeCanvas.GetComponentsInChildren<HoverTooltipScript>(true)) hover.Card = card;
        ballistaScript.GetComponentInChildren<HoverTooltipScript>(true).Card = card;
        HudStyle.StyleButtons(buildModeCanvas);
        SetupPauseGuide();
        HudStyle.StyleButtons(pauseCanvas);
        waveText.fontSize = 50;
        undo = CreateUndoButton();
        foreach (var trap in trapButtonScripts)
        {
            ((RectTransform)trap.transform).anchoredPosition = new Vector2(((int)trap.Type - 1) * 144, 105);
            var key = Instantiate(hint, trap.transform);
            key.name = "Shortcut";
            key.rectTransform.sizeDelta = new Vector2(48, 48);
            key.rectTransform.anchoredPosition = new Vector2(-48, -10);
            key.fontSize = 33;
            key.text = ((int)trap.Type + 1).ToString();
            trap.CostLabel = HudStyle.Label(trap.transform, waveText.font, "Cost", 28, -73, HudStyle.Gold, 142, 42);
            trap.CostLabel.text = trapManager.GetPrice(trap.Type) + " gold";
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
        actor.HideOverheadHealth();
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
        UpdateForge();
        if (Input.GetButtonDown("Cancel"))
        {
            if (!levelManager.isPaused && trapBackButton.activeInHierarchy) CollapseTrapMenu();
            else TogglePauseScreen();
        }
        waveDetail.enabled = !levelManager.isPaused && !Waves.gameObject.activeSelf;
        hint.enabled = waveDetail.enabled && !trapBackButton.activeInHierarchy && comboPreview.text.Length == 0;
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

    // Handle a forge click before the ballista polls the same mouse button.
    private void UpdateForge()
    {
        if (!Input.GetMouseButton(0)) ForgeClick = false;
        bool visible = ballistaScript.CanUseForge && !trapBackButton.activeInHierarchy &&
            (ballistaScript.HeavyShots > 0 || levelManager.currentMoney >= BallistaScript.HeavyPrice);
        if (forge.gameObject.activeSelf != visible) forge.gameObject.SetActive(visible);
        if (!visible) return;
        if (ballistaScript.HeavyShots == 0)
        {
            if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(forge, Input.mousePosition))
                ForgeClick = true;
            if (ForgeClick || Input.GetKeyDown(KeyCode.F)) ballistaScript.BuyHeavyBolts();
        }
        int left = ballistaScript.HeavyShots;
        if (left == shownHeavy) return;
        shownHeavy = left;
        forgeTitle.text = left > 0 ? "Heavy bolts loaded" : $"[F] Heavy bolts   {BallistaScript.HeavyPrice} gold";
        int count = left > 0 ? left : BallistaScript.HeavyCount;
        forgeDetail.text = $"{count} {(count == 1 ? "shot" : "shots")}   +{BallistaScript.HeavyBonus}% damage";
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
        for (int i = 0; i < ammoImages.Length; i++)
        {
            ammoImages[i].gameObject.SetActive(i < currentAmmo);
            ammoImages[i].color = i >= currentAmmo - ballistaScript.HeavyShots ? HudStyle.Ember : Color.white;
        }
    }

    public void UpdateMoneyText(int money, int moneyGained)
    {
        moneyText.text = money.ToString();
        card.Refresh();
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
            preview += enemy.isBoss ? "Jottun King" : enemy.amount + " " + type;
        }
    }

    public void ShowRemaining(int count)
    {
        waveDetail.rectTransform.anchoredPosition = new Vector2(0, -170);
        waveDetail.text = count > 0 ? count + " left" : "";
    }
    #endregion

    #region Build Mode UI
    public void ToggleBuildModeUI(bool toggle, bool untimed)
    {
        Waves.Hide();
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
    private void SetupPauseGuide()
    {
        var menu = pauseMenu.transform;
        var board = menu.Find("Panel").GetComponent<Image>();
        var resume = menu.Find("ResumeButton").GetComponent<Button>();
        var root = new GameObject("How to Play", typeof(RectTransform));
        root.SetActive(false);
        root.transform.SetParent(pauseCanvas.transform, false);
        guide = HowToPlay.Create(root, board, resume, CloseGuide);
        board.rectTransform.anchorMin = board.rectTransform.anchorMax = new Vector2(.5f, .5f);
        board.rectTransform.sizeDelta = new Vector2(492, 652);
        board.rectTransform.anchoredPosition = Vector2.zero;
        HowToPlay.MakeButton(menu, resume, "How to Play", 0, 100, () =>
        {
            pauseMenu.SetActive(false);
            guide.gameObject.SetActive(true);
        });
        string[] names = { "ResumeButton", "How to Play", "RestartButton", "OptionsButton", "ExitButton" };
        for (int i = 0; i < names.Length; i++)
        {
            var button = (RectTransform)menu.Find(names[i]);
            button.anchoredPosition = new Vector2(0, 200 - i * 100);
            button.sizeDelta = new Vector2(280, 86);
        }
    }

    private void CloseGuide()
    {
        guide.gameObject.SetActive(false);
        pauseMenu.SetActive(true);
    }

    /// Keep the scene's existing navigation buttons and artwork on every results panel.
    public void ShowResults(GameObject screen, bool won)
    {
        Waves.Hide();
        approach.gameObject.SetActive(false);
        bossBanner.Hide();
        boss = null;
        var panel = (RectTransform)screen.transform.Find("Popup/Panel");
        panel.sizeDelta = new Vector2(900, 600);
        var prompt = panel.Find("Text").GetComponent<Text>();
        var buttons = (RectTransform)panel.Find("Buttons");
        buttons.anchoredPosition = new Vector2(0, -125);
        bool last = won && buttons.childCount == 1;
        var score = levelManager.Score;
        HudStyle.StyleButtons(screen);
        prompt.gameObject.SetActive(false);
        void Line(string name, string text, float y, int size, Color color, float width = 750, float x = 0)
        {
            var label = HudStyle.Label(panel, prompt.font, name, size, y, color, width, 64, x);
            label.text = text;
        }

        string title = last ? "Campaign complete!" : won ? "World defended!" : "The tower fell";
        Line("Title", title, won ? 205 : 170, 48, HudStyle.Gold);
        if (won) StarRating.Create(panel, score.Stars(HealthPercent), 270, 125, animate: true);

        void Stat(string label, string value, float x)
        {
            Line(label, label, won ? 40 : 72, 30, HudStyle.Cream, 178, x);
            Line(label + " value", value, won ? -7 : 20, 40, HudStyle.Gold, 178, x);
        }

        Stat("Kills", score.Kills.ToString(), -267);
        Stat("Trap kills", score.TrapKills.ToString(), -89);
        Stat("Accuracy", score.Shots > 0 ? score.Accuracy + "%" : "N/A", 89);
        Stat("Health", HealthPercent + "%", 267);
        HudStyle.Block(panel, "Divider", 684, 2, won ? -44 : -28, HudStyle.Gold);
        Line("Star goals", $"Bonus stars for {CampaignScore.HealthGoal}% health and {CampaignScore.AccuracyGoal}% accuracy",
            won ? -76 : -62, 28, HudStyle.Cream);
        string next = last ? "Thank you for playing!" : won ? "Play the next level?" : "Try again?";
        Line("Next", next, -127, 34, HudStyle.Cream);
    }

    public void TogglePauseScreen()
    {
        if (guide.gameObject.activeInHierarchy) CloseGuide();
        else if (!levelManager.isPaused) pauseCanvas.SetActive(true);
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
