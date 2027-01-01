using UnityEngine;
using UnityEngine.UI;

/// Draws the bolt guide and impacts, restoring camera kick before player input.
[DefaultExecutionOrder(-100)]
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
    private readonly Popup[] numbers = new Popup[6];
    private Popup combo;
    private int nextNumber;
    private Vector3 restingPosition;
    private bool displaced;
    private float kickUntil, kickStrength;
    private const float KickDuration = .12f;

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
        var font = hud.GetComponentInChildren<Text>(true).font;
        for (int i = 0; i < view.numbers.Length; i++)
            view.numbers[i] = new Popup(view.transform, font, "Bolt damage");
        view.combo = new Popup(view.transform, font, "Bolt combo");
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

    /// Shows the shot's damage and updates the callout on consecutive kills by this bolt.
    public void Hit(Vector2 point, bool full, float damage = 0, int kills = 0, bool giantKill = false)
    {
        hitPoint = point;
        hitTime = Time.time;
        heavyHit = full;
        if (damage > 0)
        {
            var center = Project(point);
            numbers[nextNumber].Show(Mathf.RoundToInt(damage).ToString(), center + Vector2.up * 50,
                full ? Gold : Color.white, full ? 44 : 34, .55f);
            nextNumber = (nextNumber + 1) % numbers.Length;
            if (kills >= 2)
                combo.Show(kills == 2 ? "Double kill!" : "Triple kill!", center + Vector2.up * 108,
                    Gold, 32, .8f);
        }
        if (full || giantKill)
        {
            kickUntil = Time.unscaledTime + KickDuration;
            kickStrength = giantKill ? .065f : .032f;
        }
    }

    private void Update() => RestoreCamera();

    private void RestoreCamera()
    {
        if (displaced && worldCamera) worldCamera.transform.localPosition = restingPosition;
        displaced = false;
    }

    protected override void OnDisable()
    {
        RestoreCamera();
        kickUntil = 0;
        base.OnDisable();
    }

    private void LateUpdate()
    {
        if (combo == null) return;
        foreach (var number in numbers) number.Tick();
        combo.Tick();

        float remaining = (kickUntil - Time.unscaledTime) / KickDuration;
        if (remaining > 0 && Time.timeScale > 0)
        {
            restingPosition = worldCamera.transform.localPosition;
            float offset = kickStrength * remaining * Mathf.Cos(remaining * Mathf.PI * 2);
            worldCamera.transform.localPosition = restingPosition + Vector3.up * offset;
            displaced = true;
        }
        if (hitTime < 0) return;
        if (Time.time - hitTime >= SparkLifetime) hitTime = -1;
        SetVerticesDirty();
    }

    private sealed class Popup
    {
        private readonly Text label;
        private Vector2 origin;
        private float start, duration;

        public Popup(Transform parent, Font font, string name)
        {
            label = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.sizeDelta = new Vector2(320, 80);
            label.font = font;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            var outline = label.GetComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(2, -2);
            label.enabled = false;
        }

        public void Show(string message, Vector2 position, Color color, int size, float lifetime)
        {
            origin = position;
            start = Time.unscaledTime;
            duration = lifetime;
            label.text = message;
            label.color = color;
            label.fontSize = size;
            label.enabled = true;
            Tick();
        }

        public void Tick()
        {
            if (!label.enabled) return;
            float progress = (Time.unscaledTime - start) / duration;
            label.rectTransform.anchoredPosition = origin + Vector2.up * (progress * 54);
            label.canvasRenderer.SetAlpha(Mathf.Clamp01((1 - progress) * 3));
            if (progress >= 1) label.enabled = false;
        }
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
