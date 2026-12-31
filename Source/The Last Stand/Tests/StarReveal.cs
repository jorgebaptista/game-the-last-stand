using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Fresh Level2 shop in Play Mode: unity command script run --file Tests/StarReveal.cs --entry StarReveal.Run
public static class StarReveal
{
    private static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    // Each star has two eleven-vertex fans. Sample the outline tip and the fill center.
    private static int Inspect(StarRating row, bool settled)
    {
        var mesh = row.canvasRenderer.GetMesh();
        Check(mesh && mesh.vertexCount == 66 && !row.raycastTarget, "Missing or interactive rating");
        var colors = mesh.colors32;
        var vertices = mesh.vertices;
        float radius = row.rectTransform.rect.width / 6;
        int lit = 0;
        for (int i = 0; i < 3; i++)
        {
            Color32 fill = colors[22 * i + 11];
            bool hollow = fill.Equals(new Color32(143, 125, 99, 255));
            if (!hollow)
            {
                Check(i == lit && fill.r == 255, "Stars lit out of order or wrong fill");
                lit++;
            }
            if (settled || hollow)
            {
                Check(Mathf.Approximately(vertices[22 * i + 1].y, radius), "Unexpected star scale");
                Check(hollow || fill.Equals(new Color32(255, 206, 68, 255)), "Glint persisted");
            }
        }
        return lit;
    }

    public static async Task<string> Run()
    {
        var level = Object.FindFirstObjectByType<LevelManagerScript>();
        Check(SceneManager.GetActiveScene().name == "Level2" && level && level.buildMode, "Start in fresh Level2 shop");
        var hud = GameObject.Find("Skip Button").GetComponentInParent<Canvas>().rootCanvas;
        var host = new GameObject("Temporary ratings", typeof(RectTransform));
        float speed = Time.timeScale;
        try
        {
            Time.timeScale = 0;
            host.transform.SetParent(hud.transform, false);
            StarRating.Create(host.transform, 2, 184, -100);
            StarRating.Create(host.transform, 2, 270, 0, animate: true);
            StarRating.Create(host.transform, 3, 270, 100, animate: true);
            var rows = host.GetComponentsInChildren<StarRating>();
            float start = Time.unscaledTime;
            int previous = -1;
            bool popped = false;
            while (true)
            {
                Canvas.ForceUpdateCanvases();
                Check(Time.timeScale == 0, "Gameplay resumed");
                Check(Inspect(rows[0], true) == 2, "Map rating changed or delayed");
                bool done = Time.unscaledTime - start >= 1.15f;
                int count = Inspect(rows[2], done);
                Check(count == previous || count == previous + 1, $"Unexpected reveal {previous} to {count}");
                Check(Inspect(rows[1], done) == Math.Min(count, 2), "Partial victory rating mismatch");
                previous = count;
                var mesh = rows[2].canvasRenderer.GetMesh();
                popped |= mesh.vertices[1].y > 46 && mesh.colors32[11].g > 206;
                if (done) break;
                await Awaitable.NextFrameAsync();
            }
            Check(previous == 3 && popped, "Missing final star or pop and glint");
            return "PASS paused sequential stars, glint, hollow slot and static map rating";
        }
        finally
        {
            Object.Destroy(host);
            Time.timeScale = speed;
        }
    }
}
