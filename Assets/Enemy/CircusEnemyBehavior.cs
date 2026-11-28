using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CircusEnemyTarget))]
public class CircusEnemyBehavior : MonoBehaviour
{
    [Header("Hit Reaction")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color hitFlashColor = Color.white;
    [SerializeField] private float flashDuration = 0.12f;
    [SerializeField] private float knockbackForce = 4.5f;
    [SerializeField] private float destroyDelayOnDeath = 0.25f;

    private CircusEnemyTarget enemyTarget;
    private Rigidbody rb;
    private Color originalColor;
    private bool hasOriginalColor;
    private Coroutine flashRoutine;

    private void Awake()
    {
        enemyTarget = GetComponent<CircusEnemyTarget>();
        rb = GetComponent<Rigidbody>();

        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();

        if (targetRenderer != null && targetRenderer.material.HasProperty("_Color"))
        {
            originalColor = targetRenderer.material.color;
            hasOriginalColor = true;
        }
    }

    private void OnEnable()
    {
        if (enemyTarget != null)
        {
            enemyTarget.OnDamaged += HandleDamaged;
            enemyTarget.OnDied += HandleDied;
        }
    }

    private void OnDisable()
    {
        if (enemyTarget != null)
        {
            enemyTarget.OnDamaged -= HandleDamaged;
            enemyTarget.OnDied -= HandleDied;
        }
    }

    private void HandleDamaged(float amount, GameObject instigator)
    {
        if (rb != null && !rb.isKinematic && instigator != null)
        {
            Vector3 pushDir = (transform.position - instigator.transform.position);
            pushDir.y = 0.25f;
            rb.AddForce(pushDir.normalized * knockbackForce, ForceMode.Impulse);
        }

        if (hasOriginalColor)
        {
            if (flashRoutine != null)
                StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashHitColor());
        }
    }

    private void HandleDied(GameObject instigator)
    {
        Destroy(gameObject, destroyDelayOnDeath);
    }

    private IEnumerator FlashHitColor()
    {
        targetRenderer.material.color = hitFlashColor;
        yield return new WaitForSeconds(flashDuration);
        targetRenderer.material.color = originalColor;
        flashRoutine = null;
    }
}