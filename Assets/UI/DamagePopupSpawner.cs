using UnityEngine;

public class DamagePopupSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MonkeyStateMachine stateMachine;
    [SerializeField] private FloatingDamagePopup popupPrefab;
    [SerializeField] private float heightOffset = 1.2f;
    [SerializeField] private bool enableDebugLogs = true;

    private void Awake()
    {
        if (stateMachine == null)
            stateMachine = GetComponentInParent<MonkeyStateMachine>();
        if (stateMachine == null)
            stateMachine = GetComponent<MonkeyStateMachine>();

        if (enableDebugLogs)
        {
            Debug.Log(
                $"[DamagePopupSpawner] Awake on '{name}': stateMachine={(stateMachine != null ? stateMachine.name : "NULL")}, " +
                $"popupPrefab={(popupPrefab != null ? popupPrefab.name : "NULL")}."
            );
        }
    }

    private void OnEnable()
    {
        if (stateMachine != null)
        {
            stateMachine.OnDamageDealt += HandleDamageDealt;
            if (enableDebugLogs)
                Debug.Log($"[DamagePopupSpawner] Subscribed to OnDamageDealt on '{stateMachine.name}'.");
        }
        else if (enableDebugLogs)
        {
            Debug.LogWarning($"[DamagePopupSpawner] OnEnable on '{name}' has no stateMachine to subscribe to.");
        }
    }

    private void OnDisable()
    {
        if (stateMachine != null)
        {
            stateMachine.OnDamageDealt -= HandleDamageDealt;
            if (enableDebugLogs)
                Debug.Log($"[DamagePopupSpawner] Unsubscribed from OnDamageDealt on '{stateMachine.name}'.");
        }
    }

    private void HandleDamageDealt(IDamageable target, float amount)
    {
        if (enableDebugLogs)
        {
            Debug.Log(
                $"[DamagePopupSpawner] HandleDamageDealt received: target={(target != null ? (target as Component)?.name ?? target.GetType().Name : "NULL")}, " +
                $"amount={amount}, popupPrefab={(popupPrefab != null ? popupPrefab.name : "NULL")}."
            );
        }

        if (popupPrefab == null || target == null) return;

        Vector3 spawnPos = transform.position + Vector3.up * heightOffset;
        if (target is Component targetComp)
            spawnPos = targetComp.transform.position + Vector3.up * heightOffset;

        FloatingDamagePopup popup = Instantiate(popupPrefab, spawnPos, Quaternion.identity);
        popup.Initialize(amount, spawnPos);
    }
}