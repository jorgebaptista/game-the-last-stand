using UnityEngine;
using UnityEngine.UI;

/// Three outlined stars drawn in canvas coordinates, independent of the legacy font's glyph set.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class StarRating : Graphic
{
    private int earned;

    public static void Create(Transform parent, int stars, float width, float y)
    {
        var row = new GameObject("Star rating", typeof(RectTransform), typeof(StarRating)).GetComponent<StarRating>();
        row.raycastTarget = false;
        row.earned = stars;
        row.rectTransform.SetParent(parent, false);
        row.rectTransform.sizeDelta = new Vector2(width, width / 3);
        row.rectTransform.anchoredPosition = new Vector2(0, y);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float step = rectTransform.rect.width / 3;
        for (int i = 0; i < 3; i++)
        {
            Vector2 center = new Vector2((i - 1) * step, 0);
            Star(mesh, center, step * .50f, new Color32(55, 32, 13, 255));
            Star(mesh, center, step * .39f, i < earned
                ? new Color32(255, 206, 68, 255) : new Color32(143, 125, 99, 255));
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
