using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class SpikeTarScript : TrapScript
{
    [Header("Spikes Settings")]
    [Space]
    [SerializeField]
    private float damage = 10f;

    private Collider2D[] enemyColliders;

    [Header("Tar Settings")]
    [Space]
    [Range(0, 1)]
    [SerializeField]
    private float slowPercentage = 0.5f;

    /// <summary>Damage dealt to each enemy per trigger.</summary>
    public float Damage => damage;

    /// <summary>Fraction of normal movement speed retained on tar.</summary>
    public float SpeedMultiplier => slowPercentage;

    private void Attack()
    {
        enemyColliders = Physics2D.OverlapAreaAll(checkAreaA.position, checkAreaB.position, enemyLayerMask);

        foreach (Collider2D enemyCollider in enemyColliders)
        {
            enemyCollider.GetComponent<EnemyScript>().TakeDamage(damage, byTrap: true);
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            collision.GetComponent<EnemyScript>().SlowDown(true, slowPercentage);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy"))
        {
            collision.GetComponent<EnemyScript>().SlowDown(false);
        }
    }

    #region Debug
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Handles.color = Color.red;
        Handles.DrawLine(checkAreaA.position, checkAreaB.position);
    }
#endif
    #endregion
}
