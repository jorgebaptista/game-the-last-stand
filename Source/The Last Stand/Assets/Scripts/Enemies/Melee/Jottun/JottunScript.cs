using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class JottunScript : EnemyMeleeScript
{
    [SerializeField] private Shader kingShader;
    private SpriteRenderer body;
    private Material original, royal;
    private Vector3 normalSize, eyePosition, eyeScale, strikePosition, strikeScale;
    private float feet;

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<SpriteRenderer>();
        original = body.sharedMaterial;
        normalSize = transform.localScale;
        eyePosition = eyes.localPosition;
        eyeScale = eyes.localScale;
        strikePosition = attackTrigger.transform.localPosition;
        strikeScale = attackTrigger.transform.localScale;
        var box = GetComponent<BoxCollider2D>();
        feet = box.offset.y - box.size.y / 2;
    }

    /// Scale the body and its hit box from the feet. Sight and strike range stay unchanged.
    public void SetKing(bool king, Vector3 spawnPoint)
    {
        float factor = king ? 1.2f : 1f;
        if (king && !royal) royal = new Material(kingShader);
        body.sharedMaterial = king ? royal : original;
        transform.localScale = normalSize * factor;
        float lift = -feet * (factor - 1);
        transform.position = spawnPoint + Vector3.up * (lift * normalSize.y);
        eyes.localPosition = (eyePosition - Vector3.up * lift) / factor;
        eyes.localScale = eyeScale / factor;
        attackTrigger.transform.localPosition = (strikePosition - Vector3.up * lift) / factor;
        attackTrigger.transform.localScale = strikeScale / factor;
    }

    private void OnDestroy()
    {
        if (royal) Destroy(royal);
    }

    public void DoAttack()
    {
        if (damageable != null)
        {
            damageable.TakeDamage(currentDamage / 2);
            AudioManagerScript.instance.PlaySound(attackSound, name);
        }
        else Debug.LogError("Ballista Script not assigned on OnTriggerEnter2D");
    }

    #region Debug
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Handles.color = Color.red;
        Handles.DrawLine(eyes.position, eyeSight.position);
    }
#endif
    #endregion
}
