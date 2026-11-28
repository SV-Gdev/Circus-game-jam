using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ThrowableCircusProp : MonoBehaviour, IInteractable, IThrowable
{
    [SerializeField] private string prompt = "Pick up prop";
    [SerializeField] private float damageOnHit = 25f;
    [SerializeField] private float minImpactSpeed = 3.5f;
    [SerializeField] private bool enableDebugLogs = true;

    private Rigidbody rb;
    private Collider[] colliders;
    private GameObject lastThrower;
    private bool hasBeenThrown;

    public string InteractionPrompt => prompt;
    public bool IsHeld { get; private set; }
    public Rigidbody Body => rb;

    public event Action<GameObject> OnInteracted;
    public event Action<GameObject> OnPickedUpEvent;
    public event Action<Vector3, GameObject> OnThrownEvent;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
    }

    public bool CanInteract(GameObject interactor) => !IsHeld;

    public void Interact(GameObject interactor)
    {
        OnInteracted?.Invoke(interactor);
    }

    public void OnPickedUp(Transform holdParent)
    {
        IsHeld = true;
        hasBeenThrown = false;
        lastThrower = null;

        rb.isKinematic = true;
        rb.useGravity = false;
        SetCollidersEnabled(false);

        transform.SetParent(holdParent);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        OnPickedUpEvent?.Invoke(holdParent.gameObject);
    }

    public void OnThrown(Vector3 velocity, GameObject thrower)
    {
        IsHeld = false;
        hasBeenThrown = true;
        lastThrower = thrower;

        transform.SetParent(null);
        SetCollidersEnabled(true);

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = velocity;

        if (enableDebugLogs)
            Debug.Log($"[ThrowableCircusProp] '{name}' thrown with velocity {velocity} by '{thrower?.name ?? "None"}'.");

        OnThrownEvent?.Invoke(velocity, thrower);
    }

    private void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;

        if (enableDebugLogs)
        {
            Debug.Log(
                $"[ThrowableCircusProp] '{name}' collided with '{collision.collider.name}' " +
                $"(root '{collision.collider.transform.root.name}'), hasBeenThrown={hasBeenThrown}, " +
                $"speed={impactSpeed:F2} (min={minImpactSpeed})."
            );
        }

        if (!hasBeenThrown) return;
        if (lastThrower != null && (collision.gameObject == lastThrower || collision.collider.transform.root == lastThrower.transform.root))
        {
            if (enableDebugLogs)
                Debug.Log($"[ThrowableCircusProp] Ignored collision with thrower '{lastThrower.name}'.");
            return;
        }

        if (impactSpeed < minImpactSpeed)
        {
            if (enableDebugLogs)
                Debug.Log($"[ThrowableCircusProp] Impact speed {impactSpeed:F2} below minImpactSpeed {minImpactSpeed} on '{collision.collider.name}'.");
            return;
        }

        IDamageable damageable = collision.collider.GetComponentInParent<IDamageable>();
        if (damageable == null)
            damageable = collision.collider.GetComponentInChildren<IDamageable>();

        if (damageable != null && !damageable.IsDead)
        {
            ContactPoint contact = collision.GetContact(0);
            damageable.TakeDamage(damageOnHit, contact.point, contact.normal, lastThrower);

            MonkeyStateMachine sm = lastThrower != null ? lastThrower.GetComponent<MonkeyStateMachine>() : null;
            if (sm != null)
                sm.NotifyDamageDealt(damageable, damageOnHit);

            if (enableDebugLogs)
                Debug.Log($"[ThrowableCircusProp] Applied {damageOnHit} damage to '{collision.collider.name}' at {contact.point}.");
        }
        else if (enableDebugLogs)
        {
            Debug.Log($"[ThrowableCircusProp] No live IDamageable found on '{collision.collider.name}' or its hierarchy.");
        }

        hasBeenThrown = false;
    }

    private void SetCollidersEnabled(bool enabled)
    {
        foreach (Collider col in colliders)
        {
            if (col != null)
                col.enabled = enabled;
        }
    }
}