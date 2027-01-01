using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Enter Level1 through Splash and Menu in Play Mode. Run once before shooting, then exit Play Mode.
// unity command script run --file Tests/Pierce.cs --entry Pierce.Run
public static class Pierce
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    // Run in a fresh Level1 before wave one. Use the actual trigger shapes and gravity.
    public static async Task<string> Flight()
    {
        var pool = Object.FindFirstObjectByType<PoolManagerScript>();
        var bolt = pool.GetComponentsInChildren<BallistaBoltScript>(true).First();
        var targets = pool.GetComponentsInChildren<DraugrScript>(true).Take(3).ToArray();
        var view = Object.FindFirstObjectByType<VolleyFeedback>();
        var score = new CampaignScore();
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        try
        {
            for (int i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                target.UpdateStats(.5f, 1, 1, 0);
                target.transform.position = new Vector3(4 + i * 2, 0);
                target.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeAll;
                target.gameObject.SetActive(true);
            }
            score.Fired();
            bolt.Prepare(100, view, true, score);
            bolt.transform.SetPositionAndRotation(new Vector3(2, 0), Quaternion.identity);
            bolt.gameObject.SetActive(true);
            bolt.GetComponent<Rigidbody2D>().linearVelocity = Vector2.right * 26;
            float deadline = Time.realtimeSinceStartup + 2;
            while (score.Hits < 1 || targets.Any(t => t.HasHealth))
            {
                Check(Time.realtimeSinceStartup < deadline, "Flight stopped short");
                await Task.Yield();
            }
            Check(level.Score.Kills == 3 && score.Hits == 1, "Flight miscounted");
            return "PASS real physics, one shot and three kills";
        }
        finally
        {
            bolt.gameObject.SetActive(false);
            foreach (var target in targets) target.gameObject.SetActive(false);
        }
    }

    // Deliver contacts in a known order within one frame, before Draugr finish their delayed deaths.
    public static async Task<string> Run()
    {
        Check(Application.isPlaying && SceneManager.GetActiveScene().name == "Level1", "Expected Level1");
        var pool = Object.FindFirstObjectByType<PoolManagerScript>();
        var bolt = pool.GetComponentsInChildren<BallistaBoltScript>(true).First(b => !b.gameObject.activeSelf);
        var targets = pool.GetComponentsInChildren<DraugrScript>(true)
            .Where(e => !e.gameObject.activeSelf).Take(4).ToArray();
        Check(targets.Length == 4, "Need four free Draugr in a fresh Level1");
        var view = Object.FindFirstObjectByType<VolleyFeedback>();
        var score = new CampaignScore();
        var camera = Camera.main.transform;
        var initial = camera.localPosition;
        var body = bolt.GetComponent<Rigidbody2D>();
        var collider = bolt.GetComponent<Collider2D>();
        var wall = new GameObject("Test wall").AddComponent<BoxCollider2D>();
        Text Label(string message) => view.GetComponentsInChildren<Text>()
            .First(t => t.enabled && t.text == message);

        void Fire(bool charged)
        {
            bolt.gameObject.SetActive(false);
            score.Fired();
            bolt.Prepare(100, view, charged, score);
            bolt.gameObject.SetActive(true);
            Check(body.linearVelocity == Vector2.zero && collider.enabled, "Stale pooled bolt state");
            body.linearVelocity = Vector2.right * 20;
        }

        void Hit(int index) => bolt.SendMessage("OnTriggerEnter2D", targets[index].GetComponent<Collider2D>());

        try
        {
            foreach (var target in targets)
            {
                target.UpdateStats(.5f, 1, 1, 1);
                target.gameObject.SetActive(true);
            }
            Fire(true);
            Hit(0);
            Check(!targets[0].HasHealth && collider.enabled && body.linearVelocity.x == 20, "First pass");
            var charged = Label("100");
            view.SendMessage("LateUpdate");
            Check(!initial.Equals(camera.localPosition), "No charged kick");
            view.enabled = false;
            Check(initial.Equals(camera.localPosition), "Camera drift on disable");
            view.enabled = true;
            // Even a reactivated target is the same enemy to this bolt.
            targets[0].UpdateStats(.5f, 1, 1, 1);
            Hit(0);
            Check(targets[0].HasHealth, "Duplicate hit");
            Hit(1);
            Check(!targets[1].HasHealth && collider.enabled && Label("80") && Label("Double kill!"), "Second pass");
            Hit(2);
            Hit(3);
            Check(!targets[2].HasHealth && !collider.enabled && targets[3].HasHealth &&
                Label("64") && Label("Triple kill!"), "Third hit or cap");

            Fire(false);
            Hit(0);
            Hit(3);
            Check(!targets[0].HasHealth && !collider.enabled && targets[3].HasHealth, "Normal shot or reuse");
            Check(view.GetComponentsInChildren<Text>().Any(t => t.enabled && t.text == "100" &&
                t.color != charged.color && t.fontSize < charged.fontSize), "Normal damage style");

            Fire(true);
            bolt.SendMessage("OnTriggerEnter2D", wall);
            Hit(3);
            Check(!collider.enabled && targets[3].HasHealth, "Passed scenery");
            Fire(true);
            targets[3].UpdateStats(2, 1, 1, 1);
            Hit(3);
            Check(targets[3].HasHealth && !collider.enabled, "Passed a survivor");
            Check(score.Shots == 4 && score.Hits == 3 && score.Accuracy == 75, "Overcounted piercing hits");
        }
        finally
        {
            bolt.gameObject.SetActive(false);
            foreach (var target in targets) target.gameObject.SetActive(false);
            Object.Destroy(wall.gameObject);
        }

        float deadline = Time.realtimeSinceStartup + 1;
        while (Time.realtimeSinceStartup < deadline) await Task.Yield();
        Check(initial.Equals(camera.localPosition), "Camera drift");
        Check(!view.GetComponentsInChildren<Text>().Any(t => t.enabled), "Impact text lingered");
        return "PASS: piercing, duplicate, cap, pooling, scenery, survivor, labels and camera reset";
    }
}
