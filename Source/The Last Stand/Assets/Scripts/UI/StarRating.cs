using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// Three outlined stars drawn in canvas coordinates, independent of the legacy font's glyph set.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class StarRating : Graphic
{
    private const float LeadIn = .09f;
    private const float Interval = .29f;
    private const float PopDuration = .30f;
    private int earned;
    private float elapsed = float.PositiveInfinity;

    /// Draw a static rating by default, or reveal earned stars during a paused victory screen.
    public static void Create(Transform parent, int stars, float width, float y, bool animate = false)
    {
        var row = new GameObject("Star rating", typeof(RectTransform), typeof(StarRating)).GetComponent<StarRating>();
        row.raycastTarget = false;
        row.earned = Mathf.Clamp(stars, 0, 3);
        row.rectTransform.SetParent(parent, false);
        row.rectTransform.sizeDelta = new Vector2(width, width / 3);
        row.rectTransform.anchoredPosition = new Vector2(0, y);
        if (animate && row.earned > 0) row.StartCoroutine(row.Reveal());
    }

    private IEnumerator Reveal()
    {
        float start = Time.unscaledTime;
        float end = LeadIn + (earned - 1) * Interval + PopDuration;
        do
        {
            elapsed = Time.unscaledTime - start;
            SetVerticesDirty();
            yield return null;
        } while (elapsed < end);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float step = rectTransform.rect.width / 3;
        for (int i = 0; i < 3; i++)
        {
            Vector2 center = new Vector2((i - 1) * step, 0);
            float progress = (elapsed - LeadIn - i * Interval) / PopDuration;
            bool lit = i < earned && progress >= 0;
            float pulse = lit && progress < 1 ? Mathf.Sin(progress * Mathf.PI) : 0;
            float size = step * (1 + .11f * pulse);
            Color32 fill = lit ? new Color32(255, 206, 68, 255) : new Color32(143, 125, 99, 255);
            if (pulse > 0) fill = Color32.Lerp(fill, new Color32(255, 249, 198, 255), pulse * pulse);
            Star(mesh, center, size * .50f, new Color32(55, 32, 13, 255));
            Star(mesh, center, size * .39f, fill);
        }
    }

    private static void Star(VertexHelper mesh, Vector2 center, float radius, Color32 fill)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(center, fill, Vector2.zero);
        for (int i = 0; i < 10; i++)
        {
            float angle = i * Mathf.PI / 5;
            float size = (i % 2 == 0 ? 1f : .48f) * radius;
            mesh.AddVert(center + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * size, fill, Vector2.zero);
        }
        for (int i = 0; i < 10; i++) mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % 10);
    }
}
