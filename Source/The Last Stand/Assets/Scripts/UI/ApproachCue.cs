using UnityEngine;
using UnityEngine.UI;

/// A brief inward pulse at the edge an enemy will enter. Giants get a third, red chevron.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ApproachCue : Graphic
{
    private float arrival, duration;
    private bool giant;
    private static readonly Color32 Ink = new Color32(56, 27, 12, 245);

    /// Create once for this level. The wave manager schedules one spawn at a time.
    public static ApproachCue Create(Transform hud)
    {
        var cue = new GameObject("Approach cue", typeof(RectTransform), typeof(ApproachCue))
            .GetComponent<ApproachCue>();
        cue.rectTransform.SetParent(hud, false);
        cue.rectTransform.sizeDelta = new Vector2(124, 76);
        cue.raycastTarget = false;
        cue.gameObject.SetActive(false);
        return cue;
    }

    /// Use the existing spawn delay so a warning never changes wave length.
    public void Schedule(bool left, bool isGiant, float delay)
    {
        giant = isGiant;
        duration = Mathf.Min(.85f, delay);
        arrival = Time.time + delay;
        rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(left ? 0 : 1, .31f);
        rectTransform.anchoredPosition = new Vector2(left ? 85 : -85, 0);
        rectTransform.localScale = new Vector3(left ? 1 : -1, 1, 1);
        gameObject.SetActive(true);
        canvasRenderer.SetAlpha(0);
        SetVerticesDirty();
    }

    private void Update()
    {
        float remaining = arrival - Time.time;
        if (remaining <= 0)
        {
            gameObject.SetActive(false);
            return;
        }
        float t = Mathf.Clamp01(1 - remaining / duration);
        canvasRenderer.SetAlpha(Mathf.Clamp01(5 * Mathf.Min(t, 1 - t)));
        float distance = 72 + 22 * t;
        rectTransform.anchoredPosition = new Vector2(rectTransform.localScale.x * distance, 0);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        int count = giant ? 3 : 2;
        Color32 fill = giant ? new Color32(255, 95, 55, 255) : new Color32(255, 205, 72, 255);
        for (int i = 0; i < count; i++)
        {
            float x = 33 * (i - (count - 1) * .5f);
            Chevron(mesh, x, 30, 20, Ink);
            Chevron(mesh, x, 24, 11, fill);
        }
    }

    private static void Chevron(VertexHelper mesh, float x, float height, float width, Color32 tint)
    {
        int n = mesh.currentVertCount;
        for (int i = -1; i <= 1; i++)
        {
            float center = x + (i == 0 ? 11 : 11 - height * .78f);
            mesh.AddVert(new Vector2(center - width * .5f, i * height), tint, Vector2.zero);
            mesh.AddVert(new Vector2(center + width * .5f, i * height), tint, Vector2.zero);
            if (i == -1) continue;
            mesh.AddTriangle(n, n + 2, n + 1);
            mesh.AddTriangle(n + 1, n + 2, n + 3);
            n += 2;
        }
    }
}
