using UnityEngine;
using UnityEngine.UI;

/// Draws the bolt's first few physics steps and short-lived hit sparks in HUD space.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class VolleyFeedback : Graphic
{
    private const float SparkLifetime = .18f;
    private static readonly Color Ink = new Color32(45, 28, 17, 225);
    private static readonly Color Gold = new Color32(255, 195, 59, 255);
    private Camera worldCamera;
    private Vector2 origin, velocity, gravity, hitPoint;
    private float charge, hitTime = -1;
    private bool aiming, heavyHit;

    public static VolleyFeedback Create(Transform hud)
    {
        var view = new GameObject("Bolt feedback", typeof(RectTransform), typeof(VolleyFeedback))
            .GetComponent<VolleyFeedback>();
        view.raycastTarget = false;
        view.rectTransform.SetParent(hud, false);
        view.rectTransform.anchorMin = Vector2.zero;
        view.rectTransform.anchorMax = Vector2.one;
        view.rectTransform.sizeDelta = Vector2.zero;
        view.transform.SetAsFirstSibling();
        view.worldCamera = Camera.main;
        return view;
    }

    public void Aim(Transform tip, Rigidbody2D bolt, float force, float draw)
    {
        aiming = true;
        charge = draw;
        origin = tip.position;
        velocity = tip.right * (force * Time.fixedDeltaTime / bolt.mass);
        gravity = Physics2D.gravity * bolt.gravityScale;
        SetVerticesDirty();
    }

    public void HideAim()
    {
        if (!aiming) return;
        aiming = false;
        SetVerticesDirty();
    }

    public void Hit(Vector2 point, bool full)
    {
        hitPoint = point;
        hitTime = Time.time;
        heavyHit = full;
    }

    private void LateUpdate()
    {
        if (hitTime < 0) return;
        if (Time.time - hitTime >= SparkLifetime) hitTime = -1;
        SetVerticesDirty();
    }

    private Vector2 Project(Vector2 point)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,
            worldCamera.WorldToScreenPoint(point), canvas.worldCamera, out var local);
        return local;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (aiming)
        {
            // AddForce acts for one fixed step. Gravity is integrated before position.
            int dots = 5 + Mathf.RoundToInt(charge * 4);
            for (int i = 1; i <= dots; i++)
            {
                float t = i * 2 * Time.fixedDeltaTime;
                var p = Project(origin + velocity * t + gravity * (.5f * t * (t + Time.fixedDeltaTime)));
                float size = 8f - .42f * i;
                Diamond(mesh, p, Vector2.up, size + 2, size + 2, Ink);
                Diamond(mesh, p, Vector2.up, size, size, charge >= 1 ? Gold : Color.white);
            }
            if (charge >= 1)
            {
                var tip = Project(origin);
                float glint = 14 + Mathf.Sin(Time.time * 12) * 3;
                Diamond(mesh, tip, Vector2.up, glint, 4, Gold);
                Diamond(mesh, tip, Vector2.right, glint, 3, Color.white);
            }
        }
        if (hitTime < 0) return;
        float progress = Mathf.Clamp01((Time.time - hitTime) / SparkLifetime);
        var center = Project(hitPoint);
        float radius = heavyHit ? 56 : 33;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4 + .25f;
            var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            var point = center + dir * (radius * Mathf.Sqrt(progress));
            Diamond(mesh, point, dir, radius * .55f * (1 - progress), 5 * (1 - progress),
                i % 2 == 0 ? Gold : Color.white);
        }
    }

    private static void Diamond(VertexHelper mesh, Vector2 center, Vector2 axis, float length, float width, Color color)
    {
        int start = mesh.currentVertCount;
        Vector2 side = Vector2.Perpendicular(axis) * width;
        mesh.AddVert(center + axis * length, color, Vector2.zero);
        mesh.AddVert(center - side, color, Vector2.zero);
        mesh.AddVert(center - axis * length, color, Vector2.zero);
        mesh.AddVert(center + side, color, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
