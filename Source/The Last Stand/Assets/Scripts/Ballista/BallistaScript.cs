using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BallistaScript : MonoBehaviour, IDamageable
{
    #region Variables
    [Header("Settings")]
    [Space]
    [SerializeField]
    private float life = 100f;
    [SerializeField]
    private float maxDamage = 100f;
    [SerializeField]
    private float minDamage = 20f;

    [Space]
    [SerializeField]
    private int ammo = 4;
    [SerializeField]
    private float fireRate = 0.25f;
    [SerializeField]
    private float reloadTimer = 2f;
    [SerializeField]
    private float maxShootForce = 1200f;
    [SerializeField]
    private float minShootForce = 500f;

    [Space]
    [SerializeField]
    private bool instantRotation = false;
    [SerializeField]
    private float rotationSpeed = 100f;

    [Header("Attack Settings")]
    [Space]
    [SerializeField]
    private Transform shootPoint;
    [SerializeField]
    private GameObject boltPrefab;

    [Header("Repair Settings")]
    [Space]
    [SerializeField]
    [Range(0, 1)]
    private float repairPercent = .25f;
    public int repairPrice = 200;

    [Space]
    [SerializeField]
    private GameObject repairCanvas;
    [SerializeField]
    private RepairButtonScript repairButton;

    [Header("Reload Bar")]
    [Space]
    [SerializeField]
    private Image reloadBarImage;
    [SerializeField]
    private GameObject reloadBarCanvas;

    [Header("Sounds")]
    [Space]
    [SerializeField]
    private string attackSound = "Ballista_Attack";
    [SerializeField]
    private string reloadSound = "Ballista_Reload";

    [Header("References")]
    [Space]
    [SerializeField]
    private Transform ballistaHead;

    private int currentAmmo, boltPoolID;

    private float currentLife;
    private float currentDamage;
    private float currentShootForce;

    private float pivotOffset = 0.31f;

    private bool isAlive, canShoot, isReloading, isCharging;
    private bool isFacingRight = true;
    private Rigidbody2D boltBody;
    private bool fullyCharged;
    public int HealthPercent => Mathf.FloorToInt(100 * currentLife / life);
    public float RepairAmount => Mathf.Min(life - currentLife, life * repairPercent);
    public const int HeavyPrice = 1000;
    public const int HeavyCount = 4;
    public const int HeavyBonus = 50;
    public int HeavyShots { get; private set; }
    public bool CanUseForge => isAlive && !levelManager.isPaused && waveManager.FinalWave &&
        (levelManager.buildMode || waveManager.waveActive);

    public void BuyHeavyBolts()
    {
        if (!CanUseForge || HeavyShots > 0 || levelManager.currentMoney < HeavyPrice) return;
        HeavyShots = HeavyCount;
        levelManager.UpdateMoney(-HeavyPrice);
        uIManager.UpdateAmmoImages(currentAmmo);
        if (levelManager.buildMode)
        {
            uIManager.UpdateTrapMenu();
            if (repairButton.isActiveAndEnabled) repairButton.UpdateButton();
        }
    }

    private SpriteRenderer mySpriteRenderer;
    private Animator myAnimator;

    private LevelManagerScript levelManager;
    private UIManagerScript uIManager;
    private PoolManagerScript poolManager;
    private WaveManagerScript waveManager;
    #endregion

    private void Awake()
    {
        GameObject gameController = GameObject.FindGameObjectWithTag("GameController");
        levelManager = gameController.GetComponentInChildren<LevelManagerScript>();
        uIManager = gameController.GetComponentInChildren<UIManagerScript>();
        poolManager = gameController.GetComponentInChildren<PoolManagerScript>();
        waveManager = gameController.GetComponentInChildren<WaveManagerScript>();

        mySpriteRenderer = ballistaHead.GetComponent<SpriteRenderer>();
        myAnimator = ballistaHead.GetComponent<Animator>();

        isAlive = true;

        currentLife = life;
        currentAmmo = ammo;
        boltPoolID = poolManager.PreCache(boltPrefab, 2);
        boltBody = boltPrefab.GetComponent<Rigidbody2D>();

        canShoot = true;
        
        UpdateUI();
    }

    private void Update()
    {
        if (isAlive && !levelManager.buildMode && !levelManager.isPaused && waveManager.waveActive)
        {
            if (canShoot && !isReloading)
            {
                if (Input.GetButton("Shoot") && !uIManager.ForgeClick)
                {
                    myAnimator.SetBool("Is Charging", true);
                    isCharging = true;
                }
                else if (isCharging)
                {
                    myAnimator.SetBool("Is Charging", false);
                    isCharging = false;
                }

                if (Input.GetButtonDown("Reload") && currentAmmo < ammo && !isCharging) StartCoroutine(Reload());
            }

            #region Rotation
            Vector3 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition) - ballistaHead.position;

            float angle = Mathf.Atan2(mousePosition.y - pivotOffset, mousePosition.x) * Mathf.Rad2Deg;
            Quaternion targetRotation = Quaternion.AngleAxis(angle, Vector3.forward);

            ballistaHead.rotation = !instantRotation ? Quaternion.Slerp(ballistaHead.rotation, targetRotation, rotationSpeed * Time.deltaTime) : targetRotation;

            if ((Input.mousePosition.x < Camera.main.WorldToScreenPoint(transform.position).x && isFacingRight)
                || Input.mousePosition.x > Camera.main.WorldToScreenPoint(transform.position).x && !isFacingRight)
            {
                Flip();
            }
            #endregion
        }
        else
        {
            uIManager.Feedback.HideAim();
            if (!waveManager.waveActive && isCharging)
            {
                isCharging = false;
                myAnimator.SetBool("Is Charging", false);
            }
        }
    }

    private void Flip()
    {
        isFacingRight = !isFacingRight;
        mySpriteRenderer.flipY = !mySpriteRenderer.flipY;

        Vector2 shootPointPosition = shootPoint.localPosition;
        shootPointPosition.y *= -1;
        shootPoint.localPosition = shootPointPosition;
    }

    #region Attack
    private float ForceAt(float draw) => Mathf.Max(minShootForce, maxShootForce * draw);

    public void PreviewShot(float draw)
    {
        if (!levelManager.isPaused && waveManager.waveActive)
            uIManager.Feedback.Aim(shootPoint, boltBody, ForceAt(draw), draw);
    }

    public void SetShootStats(float chargePercent)
    {
        uIManager.Feedback.HideAim();
        fullyCharged = chargePercent >= 1f;
        currentDamage = Mathf.Max(minDamage, maxDamage * chargePercent);
        currentShootForce = ForceAt(chargePercent);
    }

    public void Shoot()
    {
        if (!waveManager.waveActive || !isAlive)
        {
            myAnimator.SetTrigger("Ready");
            return;
        }
        canShoot = false;

        GameObject bolt = poolManager.GetCachedPrefab(boltPoolID);

        bool heavy = HeavyShots > 0;
        float damage = heavy ? currentDamage * (1f + HeavyBonus / 100f) : currentDamage;
        bolt.GetComponent<BallistaBoltScript>().Prepare(damage, uIManager.Feedback, fullyCharged, levelManager.Score);
        bolt.GetComponent<SpriteRenderer>().color = heavy ? HudStyle.Ember : Color.white;
        if (heavy) HeavyShots--;
        if (fullyCharged) uIManager.ChargedShotFired();
        bolt.transform.position = shootPoint.position;
        bolt.transform.rotation = shootPoint.rotation;
        bolt.SetActive(true);
        bolt.GetComponent<Rigidbody2D>().AddForce(shootPoint.right * currentShootForce);

        AudioManagerScript.instance.PlaySound(attackSound, name, fullyCharged ? .88f : 1f);

        levelManager.Score.Fired();
        --currentAmmo;

        if (currentAmmo == 0) StartCoroutine(Reload());
        else Invoke("ToggleCanShoot", fireRate);

        UpdateUI();
    }

    private void ToggleCanShoot()
    {
        canShoot = true;
        myAnimator.SetTrigger("Ready");
    }

    /// Refill between waves even when the last shot started a timed reload.
    public void Restock()
    {
        if (currentAmmo == ammo && !isReloading) return;
        if (isReloading) StopAllCoroutines();
        CancelInvoke(nameof(ToggleCanShoot));
        reloadBarCanvas.SetActive(false);
        isReloading = false;
        currentAmmo = ammo;
        ToggleCanShoot();
        UpdateUI();
    }

    private IEnumerator Reload()
    {
        isReloading = true;
        float timeToReload = reloadTimer - (reloadTimer * ((float)currentAmmo / ammo));
        float timer = Time.time + timeToReload;
        reloadBarCanvas.SetActive(true);

        while (timer > Time.time)
        {
            reloadBarImage.fillAmount = Mathf.Clamp01((timer - Time.time) / timeToReload);
            yield return null;
        }

        AudioManagerScript.instance.PlaySound(reloadSound, name);

        reloadBarCanvas.SetActive(false);
        currentAmmo = ammo;
        UpdateUI();
        isReloading = false;
        canShoot = true;
        myAnimator.SetTrigger("Ready");
    }
    #endregion

    #region Life
    public void TakeDamage(float damage)
    {
        if (isAlive == true)
        {
            currentLife -= damage;
            if (currentLife <= 0)
            {
                currentLife = 0;
                Die();
            }

            UpdateUI();
        }
    }

    private void Die()
    {
        isAlive = false;
        levelManager.GameOver();
    }

    private void UpdateUI()
    {
        uIManager.UpdateLifeBar(currentLife / life);
        uIManager.UpdateAmmoImages(currentAmmo);
    }
    #endregion

    #region Repair
    public void ShowRepairCanvas(bool show = true)
    {
        if (show && currentLife < life) repairCanvas.SetActive(true);
        else repairCanvas.SetActive(false);
    }

    public void Repair()
    {
        if (currentLife < life && levelManager.currentMoney >= repairPrice)
        {
            currentLife += RepairAmount;
            levelManager.UpdateMoney(-repairPrice);
            repairButton.UpdateButton();
            UpdateUI();
            ShowRepairCanvas();
            uIManager.UpdateTrapMenu();
        }
    }
    #endregion
}
