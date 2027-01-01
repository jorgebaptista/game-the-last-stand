using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Run from a fresh Level2 build phase. Observe the actual scheduled spawner before each arrival.
public static class Approach
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    private static async Task Until(Func<bool> ready)
    {
        float deadline = Time.realtimeSinceStartup + 6;
        while (!ready())
        {
            Check(Time.realtimeSinceStartup < deadline, "Missing approach pulse or spawn");
            await Task.Yield();
        }
    }

    public static async Task<string> Run()
    {
        var cue = Object.FindFirstObjectByType<ApproachCue>(FindObjectsInactive.Include);
        Check(cue && !cue.gameObject.activeSelf && !cue.raycastTarget, "Unexpected shop cue or click target");
        GameObject.Find("Skip Button").GetComponent<Button>().onClick.Invoke();
        float speed = Time.timeScale;
        try
        {
            Time.timeScale = 2;
            for (int i = 0; i < 7; i++)
            {
                await Until(() => cue.gameObject.activeSelf && cue.canvasRenderer.GetAlpha() > .5f);
                bool left = cue.rectTransform.anchorMin.x == 0;
                Check(left == (cue.rectTransform.localScale.x > 0), "Warning faces out of view");
                if (i == 0)
                {
                    var position = cue.rectTransform.anchoredPosition;
                    Time.timeScale = 0;
                    await Awaitable.NextFrameAsync();
                    await Awaitable.NextFrameAsync();
                    Check(cue.rectTransform.anchoredPosition == position, "Pulse moved during pause");
                    Time.timeScale = 2;
                }
                EnemyScript spawned = null;
                await Until(() =>
                {
                    foreach (var e in Object.FindObjectsByType<EnemyScript>(FindObjectsSortMode.None))
                        if (e.HasHealth) { spawned = e; return true; }
                    return false;
                });
                Check(left == (spawned.transform.position.x < 0), "Spawned on wrong side");
                spawned.TakeDamage(10000);
            }
            await Until(() => Object.FindFirstObjectByType<LevelManagerScript>().buildMode);
            Check(!cue.gameObject.activeSelf, "Cue persisted in shop");
            return "PASS seven warnings matched seven actual spawns, pause and shop clear";
        }
        finally { Time.timeScale = speed; }
    }
}
