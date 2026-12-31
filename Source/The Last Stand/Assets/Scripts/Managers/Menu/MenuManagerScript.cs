using UnityEngine;

using UnityEngine.UI;

public enum LevelSelectMode {Campaign, Survival}

public class MenuManagerScript : MonoBehaviour
{
    [Header("Settings")]
    [Space]
    [SerializeField]
    private float logoPullDelay = .05f;
    [SerializeField]
    private Animator logoAnimator;

    [Space]
    [SerializeField]
    private GameObject blurImage;

    [Space]
    private string menuMusic = "Menu_Music";

    [Header("Level Select Settings")]
    [Space]
    [SerializeField]
    private GameObject campaignLevelSelect;
    [SerializeField]
    private GameObject survivalLevelSelect;

    [Space]
    [SerializeField]
    private GameObject buttonsCampaign;
    [SerializeField]
    private GameObject levelRegionCampaign;
    [Space]
    [SerializeField]
    private GameObject buttonsSurvival;
    [SerializeField]
    private GameObject levelRegionSurvival;

    [Header("Collapse Menus")]
    [Space]
    [SerializeField]
    private GameObject mainMenu;
    [SerializeField]
    private GameObject[] linkedMainMenus;

    [Space]
    [SerializeField]
    private GameObject extrasMenu;
    [SerializeField]
    private GameObject[] linkedExtrasMenus;

    private bool logoPulled;
    private const string GuideSeen = "Midgard.guideSeen";
    private HowToPlay guide;
    private bool startingMidgard;
    private LevelSelectMode levelSelectMode;

    private void Update()
    {
        if (!logoPulled && Time.timeSinceLevelLoad > logoPullDelay)
        {
            logoAnimator.SetTrigger("Pull");
            logoPulled = true;
        }

        if (Input.GetButtonDown("Cancel"))
        {
            if (guide.gameObject.activeSelf) CloseGuide();
            else if (IsMenuActive(linkedExtrasMenus)) CollapseMenus(extrasMenu, linkedExtrasMenus, mainMenu);
            else CollapseMenus(mainMenu, linkedMainMenus);
        }
    }

    private void Start()
    {
        HudStyle.StyleButtons(mainMenu.transform.root.gameObject);
        var help = System.Array.Find(linkedExtrasMenus, item => item && item.name == "*How to Play");
        var panel = help.transform.Find("Panel");
        panel.gameObject.SetActive(false);
        help.transform.SetParent(mainMenu.GetComponentInParent<Canvas>(true).transform, false);
        guide = HowToPlay.Create(help, panel.GetComponent<Image>(), panel.Find("Back").GetComponent<Button>(),
            CloseGuide, StartMidgard);
        foreach (Transform button in buttonsCampaign.transform)
        {
            if (!button.name.StartsWith("Level")) continue;
            int best = CampaignScore.Best(button.name);
            if (best > 0) StarRating.Create(button, best, 184, -48);
        }
        if (!AudioManagerScript.instance.CheckMusicPlaying()) AudioManagerScript.instance.PlaySound(menuMusic, name);
    }

    public void OpenMenu(bool intro = false)
    {
        mainMenu.SetActive(true);
        if (!intro)
        {
            blurImage.SetActive(true);
            logoAnimator.SetTrigger("PushIn");
        }
    }

    public void OpenLevelSelect(LevelSelectMode mode)
    {
        if (mode == LevelSelectMode.Campaign) campaignLevelSelect.SetActive(true);
        else survivalLevelSelect.SetActive(true);
    }

    public void FocusLevel(bool focus, LevelSelectMode mode)
    {
        if (mode == LevelSelectMode.Campaign)
        {
            if (focus) levelRegionCampaign.SetActive(true);
            else buttonsCampaign.SetActive(true);
        }
        else
        {
            if (focus) levelRegionSurvival.SetActive(true);
            else buttonsSurvival.SetActive(true);
        }
    }

    #region Collapse Menus
    private bool IsMenuActive(GameObject[] linkedMenus)
    {
        for (int i = 0; i < linkedMenus.Length; ++i)
        {
            if (linkedMenus[i].activeInHierarchy) return true;
        }
        return false;
    }

    private void CollapseMenus(GameObject targetMenu, GameObject[] linkedMenus, GameObject root = null)
    {
        for (int i = 0; i < linkedMenus.Length; ++i)
        {
            if (linkedMenus[i].activeInHierarchy)
            {
                linkedMenus[i].SetActive(false);
                targetMenu.SetActive(true);
                return;
            }
        }
        if (root != null)
        {
            targetMenu.SetActive(false);
            root.SetActive(true);
        }
    }
    #endregion

    #region SceneManager
    public void LoadLevel(string sceneName)
    {
        if (sceneName == "Level1" && !PlayerPrefs.HasKey(GuideSeen) && CampaignScore.Best(sceneName) == 0)
        {
            startingMidgard = true;
            guide.ShowFirstPlay();
            return;
        }
        SceneManagerScript.instance.LoadScene(sceneName);
    }

    private void CloseGuide()
    {
        guide.gameObject.SetActive(false);
        if (!startingMidgard) extrasMenu.SetActive(true);
        startingMidgard = false;
    }

    private void StartMidgard()
    {
        if (!startingMidgard) return;
        CloseGuide();
        PlayerPrefs.SetInt(GuideSeen, 1);
        PlayerPrefs.Save();
        SceneManagerScript.instance.LoadScene("Level1");
    }
    public void Quit()
    {
        SceneManagerScript.instance.QuitGame();
    }
    #endregion
}
