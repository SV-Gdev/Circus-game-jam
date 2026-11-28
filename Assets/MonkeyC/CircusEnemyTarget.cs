using System;
using UnityEngine;

public class CircusEnemyTarget : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private bool enableDebugLogs = true;

    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0f;

    public event Action<float, GameObject> OnDamaged;
    public event Action<GameObject> OnDied;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        if (enableDebugLogs)
            Debug.Log($"[CircusEnemyTarget] '{name}' initialized with {CurrentHealth}/{maxHealth} HP.");
    }

    public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator)
    {
        if (IsDead)
        {
            if (enableDebugLogs)
                Debug.Log($"[CircusEnemyTarget] '{name}' ignored {amount} damage because it is already dead.");
            return;
        }

        if (amount <= 0f)
        {
            if (enableDebugLogs)
                Debug.LogWarning($"[CircusEnemyTarget] '{name}' received non-positive damage ({amount}) from '{instigator?.name ?? "None"}'.");
            return;
        }

        float previousHealth = CurrentHealth;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

        if (enableDebugLogs)
        {
            Debug.Log(
                $"[CircusEnemyTarget] '{name}' took {amount} damage from '{instigator?.name ?? "None"}' " +
                $"at {hitPoint} (normal {hitNormal}). HP: {previousHealth} -> {CurrentHealth}/{maxHealth}."
            );
        }

        OnDamaged?.Invoke(amount, instigator);

        if (IsDead)
        {
            if (enableDebugLogs)
                Debug.Log($"[CircusEnemyTarget] '{name}' died (instigator: '{instigator?.name ?? "None"}').");
            OnDied?.Invoke(instigator);
        }
    }
}