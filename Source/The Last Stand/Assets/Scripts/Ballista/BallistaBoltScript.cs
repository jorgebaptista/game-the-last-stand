using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BallistaBoltScript : ProjectileScript
{
    private VolleyFeedback feedback;
    private CampaignScore score;
    private bool fullCharge;
    private const int MaxHits = 3;
    private readonly List<EnemyScript> victims = new List<EnemyScript>(MaxHits);

    public void Prepare(float damage, VolleyFeedback view, bool charged, CampaignScore attempt)
    {
        ResetStats(damage);
        victims.Clear();
        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        feedback = view;
        score = attempt;
        fullCharge = charged;
    }

    protected override void FixedUpdate()
    {
        Vector3 myCameraPosition = Camera.main.WorldToViewportPoint(transform.position);
        if (myCameraPosition.x < -0.1f || myCameraPosition.x > 1.1f) Dismiss();

        base.FixedUpdate();
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isActive) return;
        if (collision.CompareTag("Enemy") && collision.TryGetComponent(out EnemyScript enemy))
        {
            // A falling Draugr can keep its collider until it lands.
            if (victims.Contains(enemy) || !enemy.HasHealth) return;
            if (victims.Count == 0) score.Hit();
            Vector2 point = collision.ClosestPoint(transform.position);
            enemy.TakeDamage(currentDamage);
            bool killed = !enemy.HasHealth;
            if (killed) victims.Add(enemy);
            feedback.Hit(point, fullCharge, currentDamage, killed ? victims.Count : 0,
                killed && enemy is JottunScript);

            if (fullCharge && killed && victims.Count < MaxHits)
            {
                currentDamage *= .8f;
                return;
            }
        }

        base.OnTriggerEnter2D(collision);
    }
}
