using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LevelManagerScript : MonoBehaviour
{
    [Header("General")]
    [Space]
    [SerializeField]
    private float buildTimer = 30f;

    [Space]
    [SerializeField]
    private int startingMoney = 0;

    [Space]
    [SerializeField]
    private string levelName;
    [Space]
    [SerializeField]
    private GameObject winScreen;
    [SerializeField]
    private GameObject loseScreen;

    [HideInInspector]
    public int currentMoney = 0;

    [HideInInspector]
    public bool isPaused;

    [HideInInspector]
    public bool buildMode = true;
    private float baseTimer;
    private bool opening, waitForPlayer;
    private bool firstShopVisited;
    private bool IsTutorial => levelName == "Level1";
    public CampaignScore Score { get; } = new CampaignScore();

    private UIManagerScript uIManager;
    private WaveManagerScript waveManager;

    private void Awake()
    {
        GameObject gameController = GameObject.FindGameObjectWithTag("GameController");
        waveManager = gameController.GetComponentInChildren<WaveManagerScript>();
        uIManager = gameController.GetComponentInChildren<UIManagerScript>();
    }

    private void Start()
    {
        UpdateMoney(startingMoney);
        opening = IsTutorial;
        ToggleBuildMode(true);
    }

    private void FixedUpdate()
    {
        if (buildMode && !waitForPlayer)
        {
            if (Time.time > baseTimer) ToggleBuildMode(false);
            else uIManager.UpdateBuildModeTimer(Mathf.CeilToInt(baseTimer - Time.time), opening);
        }
    }

    public void ToggleBuildMode(bool toggle)
    {
        if (!toggle && (!buildMode || isPaused)) return;
        buildMode = toggle;
        waitForPlayer = toggle && IsTutorial && !opening && !firstShopVisited;
        if (waitForPlayer)
        {
            firstShopVisited = true;
            UpdateMoney(250);
        }
        uIManager.ToggleBuildModeUI(toggle && !opening, waitForPlayer);

        if (buildMode)
        {
            baseTimer = Time.time + (opening ? 3f : buildTimer);
            if (!waitForPlayer) uIManager.UpdateBuildModeTimer(Mathf.CeilToInt(baseTimer - Time.time), opening);
        }
        else
        {
            if (opening) uIManager.TeachShot();
            opening = false;
            uIManager.CollapseTrapMenu();
            waveManager.StartWave();
        }
    }

    public void TogglePause(bool toggle)
    {
        isPaused = toggle;
        Time.timeScale = isPaused ? 0f : 1f;
    }

    public void UpdateMoney(int money)
    {
        currentMoney += money;

        if (currentMoney < 0) currentMoney = 0;
        uIManager.UpdateMoneyText(currentMoney, money);
    }

    public void GameOver()
    {
        TogglePause(true);
        loseScreen.SetActive(true);
        uIManager.ShowResults(loseScreen, false);

        AudioManagerScript.instance.StopAllSounds();
    }
    public void GameWin()
    {
        TogglePause(true);
        winScreen.SetActive(true);
        Score.SaveWin(levelName, uIManager.HealthPercent);
        uIManager.ShowResults(winScreen, true);

        AudioManagerScript.instance.StopAllSounds();
    }
}
