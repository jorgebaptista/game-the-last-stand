using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// In a Unity Pipeline test copy, enter Play Mode from Splash. Run each entry in order with
// unity command script run --file Tests/FirstVolley.cs --entry FirstVolley.<entry>
// Draw, Release, Run, LaterLevels, Finale. Draw freezes the frame until Release. Exit after testing.
public static class FirstVolley
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    private static async Task Until(Func<bool> ready, string reason)
    {
        float deadline = Time.realtimeSinceStartup + 12;
        while (!ready())
        {
            Check(Time.realtimeSinceStartup < deadline, reason);
            await Task.Yield();
        }
    }

    private static async Task Advance(float seconds)
    {
        float end = Time.time + seconds;
        await Until(() => Time.time >= end, "Game clock stopped");
    }

    private static async Task LoadFirstLevel()
    {
        Check(Application.isPlaying, "Enter Play Mode from Splash first");
        if (SceneManager.GetActiveScene().name == "Splash")
        {
            await Until(() => SceneManagerScript.instance.GetAsyncSceneState(), "Preload stalled");
            SceneManagerScript.instance.ActivateAsyncScene();
            await Until(() => SceneManager.GetActiveScene().name == "Menu", "Menu never loaded");
        }
        var old = Object.FindFirstObjectByType<LevelManagerScript>();
        SceneManagerScript.instance.LoadScene("Level1");
        await Until(() => old == null && SceneManager.GetActiveScene().name == "Level1", "Level 1 never loaded");
        await Advance(.25f);
    }

    // Let the real Animator drive charge and release. Disable only mouse polling for repeatable aim.
    // Draw and Release are separate to allow inspection of the guide between them.
    public static async Task<string> Draw()
    {
        await LoadFirstLevel();
        await Until(() => Object.FindFirstObjectByType<EnemyScript>() != null, "Missing first enemy");
        var enemy = Object.FindFirstObjectByType<EnemyScript>();
        Time.timeScale = 3;
        try { await Until(() => Mathf.Abs(enemy.transform.position.x) < 11, "Enemy never reached range"); }
        finally { Time.timeScale = 1; }
        var ballista = Object.FindFirstObjectByType<BallistaScript>();
        var head = ballista.GetComponentInChildren<Animator>();
        ballista.enabled = false;
        head.SetBool("Is Charging", true);
        await Advance(.7f);
        // Aim after drawing so the enemy is still far enough away for at least three samples.
        var target = enemy.GetComponent<Collider2D>().bounds.center;
        var tip = GameObject.Find("Shoot Point").transform;
        float offset = Mathf.Sign(target.x) * tip.localPosition.y * head.transform.lossyScale.y;
        head.transform.right = (Vector2)(target - head.transform.position) + Vector2.up * (.2f - offset);
        await Advance(.03f);
        Time.timeScale = 0;
        return "Full draw";
    }

    public static async Task<string> Release()
    {
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        var head = GameObject.FindGameObjectWithTag("Player").GetComponentInChildren<Animator>();
        var view = Object.FindFirstObjectByType<VolleyFeedback>();
        try
        {
            var mesh = view.canvasRenderer.GetMesh();
            Check(mesh && mesh.vertexCount >= 72, "Full draw guide did not render");
            var points = mesh.vertices;
            head.SetBool("Is Charging", false);
            Time.timeScale = .2f;
            await Until(() => Object.FindFirstObjectByType<BallistaBoltScript>() != null, "No bolt released");
            var bolt = Object.FindFirstObjectByType<BallistaBoltScript>();
            var body = bolt.GetComponent<Rigidbody2D>();
            await Until(() => body.linearVelocity.sqrMagnitude > 1, "Bolt failed to move");
            float worst = 0;
            int measured = 0;
            int lastStep = 0;
            float initialY = head.transform.right.y * 26f;
            float deadline = Time.realtimeSinceStartup + 4;
            while (body.linearVelocity.sqrMagnitude > 1 && measured < 9 && Time.realtimeSinceStartup < deadline)
            {
                int step = Mathf.RoundToInt((initialY - body.linearVelocity.y) / (9.81f * Time.fixedDeltaTime));
                if (step > 18) break;
                if (step % 2 == 0 && step > lastStep)
                {
                    int i = 8 * (step / 2 - 1);
                    var center = view.transform.TransformPoint((points[i] + points[i+2]) / 2);
                    var screen = Camera.main.WorldToScreenPoint(bolt.transform.position);
                    worst = Mathf.Max(worst, Vector2.Distance(center, screen));
                    lastStep = step;
                    measured++;
                }
                await Task.Yield();
            }
            Check(measured >= 3 && worst < 4, $"Guide mismatch at {measured} points, max error {worst} px");
            // A jumping Draugr only pays out after landing. The impact can fade before then.
            await Until(() => view.canvasRenderer.GetMesh()?.vertexCount == 32, "Expected eight impact sparks");
            await Until(() => level.currentMoney == 50, "First shot missed the moving Draugr");
            Check(string.IsNullOrEmpty(GameObject.Find("Volley hint").GetComponent<Text>().text), "Hint remained after charged hit");
            return $"PASS: {measured} guide points, max error {worst:F2} px, hit, sparks, gold, hint";
        }
        finally
        {
            Time.timeScale = 1;
            head.GetComponentInParent<BallistaScript>().enabled = true;
        }
    }

    public static async Task<string> LaterLevels()
    {
        foreach (var levelName in new [] { "Level2", "Level3" })
        {
            SceneManagerScript.instance.LoadScene(levelName);
            await Until(() => SceneManager.GetActiveScene().name == levelName, levelName + " failed to load");
            await Advance(.25f);
            var level = Object.FindFirstObjectByType<LevelManagerScript>();
            Check(level.buildMode && level.currentMoney == 0, "Original opening changed in " + levelName);
            var skip = GameObject.Find("Skip Button").GetComponent<Button>();
            Check(skip.GetComponentInChildren<Text>().text == "Skip", "Later levels should allow skipping");
            skip.onClick.Invoke();
            await Advance(.75f);
            Check(Object.FindFirstObjectByType<WaveManagerScript>().waveActive, "Skip failed in " + levelName);
        }
        return "PASS: level 2 and 3 build phases and first waves";
    }

    // Run after LaterLevels. Exercise real spawns, pooling, shop transitions and victory.
    // Damage is scripted, so this checks progression without measuring player difficulty.
    public static async Task<string> Finale()
    {
        var old = Object.FindFirstObjectByType<LevelManagerScript>();
        SceneManagerScript.instance.LoadScene("Level3");
        await Until(() => old == null && SceneManager.GetActiveScene().name == "Level3", "Reload failed");
        await Advance(.25f);
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        var waves = Object.FindFirstObjectByType<WaveManagerScript>();
        var counts = new[] { 25, 25, 53, 70, 75 };
        var settings = waves.GetComponentsInChildren<WaveScript>();
        Check(settings.Length == counts.Length, "Wrong wave count");
        var key = "FinaleTest-" + Guid.NewGuid();
        const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance;
        var banner = Object.FindFirstObjectByType<BossBanner>(FindObjectsInactive.Include);
        bool sawBoss = false;
        typeof(LevelManagerScript).GetField("levelName", fields).SetValue(level, key);
        float speed = Time.timeScale;
        try
        {
            Time.timeScale = 12;
            for (int i = 0; i < counts.Length; i++)
            {
                Check(settings[i].enemyList.Sum(e => e.amount) == counts[i], "Unexpected wave " + (i + 1));
                Check(level.buildMode, "Missing shop");
                GameObject.Find("Skip Button").GetComponent<Button>().onClick.Invoke();
                await Until(() => waves.waveActive, "Wave failed to start");
                int kills = 0;
                await Until(() =>
                {
                    foreach (var e in Object.FindObjectsByType<EnemyScript>(FindObjectsSortMode.None))
                    {
                        // Draugr pay out after landing, sometimes several frames after a hit.
                        if (!e.HasHealth) continue;
                        if (i == 4 && e is JottunScript)
                        {
                            Check(banner.gameObject.activeSelf, "Missing final boss entrance");
                            if (!sawBoss)
                            {
                                sawBoss = true;
                                e.TakeDamage(e.CurrentHealth * .25f, byTrap: true);
                                continue;
                            }
                            Check(Mathf.Approximately(banner.transform.Find("Health").localScale.x, .75f),
                                "Boss bar did not follow trap damage");
                        }
                        if (i < 4) Check(!banner.gameObject.activeSelf, "Ordinary giant triggered boss UI");
                        e.TakeDamage(10000);
                        kills++;
                    }
                    return level.buildMode || level.isPaused;
                }, "Wave stalled");
                Check(kills == counts[i], $"Expected {counts[i]} kills, got {kills}");
            }
            Check(sawBoss && !banner.gameObject.activeSelf, "Boss never spawned or banner stayed on screen");
            Check(level.isPaused && PlayerPrefs.GetString(key) == "done", "Victory did not trigger");
            Check(level.Score.Kills == 248 && CampaignScore.Best(key) == 2, "Incorrect victory results");
            Check(Object.FindFirstObjectByType<StarRating>() != null, "Missing victory stars");
            return "PASS: 248 kills across five waves and final victory";
        }
        finally
        {
            Time.timeScale = speed;
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(CampaignScore.Key(key));
            PlayerPrefs.Save();
        }
    }

    public static async Task<string> Run()
    {
        float originalSpeed = Time.timeScale;
        try
        {
            Time.timeScale = 2;
            await LoadFirstLevel();
            var level = Object.FindFirstObjectByType<LevelManagerScript>();
            var waves = Object.FindFirstObjectByType<WaveManagerScript>();
            Check(level.currentMoney == 0, "Opening balance must reset");
            Check(!GameObject.Find("Trap Buttons"), "Unaffordable shop visible in opening");
            await Advance(4);
            Check(waves.waveActive, "First wave did not start after the short countdown");
            for (int i = 0; i < 5; i++)
            {
                await Until(() => Object.FindFirstObjectByType<EnemyScript>() != null, "Draugr did not spawn");
                var enemy = Object.FindFirstObjectByType<EnemyScript>();
                enemy.TakeDamage(100);
                await Until(() => !enemy.gameObject.activeSelf, "Enemy did not return to pool");
            }
            await Until(() => level.buildMode, "Shop did not open");
            Check(level.currentMoney == 500, "First wave should buy exactly one basic trap");
            Time.timeScale = 5;
            await Advance(16);
            Check(level.buildMode && level.currentMoney == 500, "First shopping break must wait for player");
            var manager = Object.FindFirstObjectByType<TrapManagerScript>();
            manager.HighlightSpots(TrapType.Spikes);
            var spot = Object.FindObjectsByType<TrapSpotScript>(FindObjectsSortMode.None)
                .First(s => s.trapMode == TrapMode.Offense && s.GetComponentInChildren<Canvas>());
            spot.BuildTrap();
            Check(!spot.isEmpty && spot.isCraftable && level.currentMoney == 0, "Trap purchase failed");
            GameObject.Find("Skip Button").GetComponent<Button>().onClick.Invoke();
            await Advance(.75f);
            Check(waves.waveActive && !level.buildMode, "Start button failed");
            for (int i = 0; i < 5; i++)
            {
                await Until(() => Object.FindFirstObjectByType<EnemyScript>() != null, "Wave two spawn failed");
                var enemy = Object.FindFirstObjectByType<EnemyScript>();
                enemy.TakeDamage(100);
                await Until(() => !enemy.gameObject.activeSelf, "Wave two pool reset failed");
            }
            await Until(() => level.buildMode, "Timed shop did not return");
            Check(level.currentMoney == 300, "First wave bonus repeated");
            await Advance(16);
            Check(!level.buildMode && waves.waveActive, "Build timer did not resume");
            return "PASS: countdown, 10 kills, gold, untimed shop, spikes, no duplicate reward and timed wave three";
        }
        finally { Time.timeScale = originalSpeed; }
    }
}
