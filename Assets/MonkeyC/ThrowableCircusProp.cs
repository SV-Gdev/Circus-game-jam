using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ThrowableCircusProp : MonoBehaviour, IInteractable, IThrowable
{
    [SerializeField] private string prompt = "Pick up prop";
    [SerializeField] private float damageOnHit = 25f;
    [SerializeField] private float minImpactSpeed = 3.5f;
    [SerializeField] private float gripForwardPadding = 0.04f;
    [SerializeField] private Vector3 manualGripOffset = Vector3.zero;
    [SerializeField] private bool enableDebugLogs = true;

    private Rigidbody rb;
    private Collider[] colliders;
    private GameObject lastThrower;
    private bool hasBeenThrown;

    private Transform gripParent;
    private Vector3 baseGripLocalPos;
    private Quaternion baseGripLocalRot;
    private Vector3 windUpLocalOffset;
    private Quaternion windUpLocalRot = Quaternion.identity;

    public string InteractionPrompt => prompt;
    public bool IsHeld { get; private set; }
    public Rigidbody Body => rb;

    public event Action<GameObject> OnInteracted;
    public event Action<GameObject> OnPickedUpEvent;
    public event Action<Vector3, GameObject> OnThrownEvent;

    private Vector3 initialLocalScale;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        initialLocalScale = transform.localScale;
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
        gripParent = holdParent;

        rb.isKinematic = true;
        rb.useGravity = false;
        SetCollidersEnabled(false);

        // Stay unparented so non-uniform scale on monkey/arms never stretches or shears the prop
        transform.SetParent(null, true);
        transform.localScale = initialLocalScale;

        float forwardExtent = GetLocalForwardExtent(holdParent);
        baseGripLocalPos = manualGripOffset + new Vector3(0f, 0f, forwardExtent + gripForwardPadding);
        baseGripLocalRot = Quaternion.identity;
        windUpLocalOffset = Vector3.zero;
        windUpLocalRot = Quaternion.identity;

        ApplyGripTransform();
        OnPickedUpEvent?.Invoke(holdParent.gameObject);
    }

    public void SetWindUpPose(Vector3 localOffset, Quaternion localRotOffset)
    {
        if (!IsHeld) return;
        windUpLocalOffset = localOffset;
        windUpLocalRot = localRotOffset;
        ApplyGripTransform();
    }

    private void LateUpdate()
    {
        if (IsHeld && gripParent != null)
            ApplyGripTransform();
    }

    private void ApplyGripTransform()
    {
        Vector3 localOffset = baseGripLocalPos + windUpLocalOffset;
        transform.position = gripParent.TransformPoint(localOffset);
        transform.rotation = gripParent.rotation * (baseGripLocalRot * windUpLocalRot);
        transform.localScale = initialLocalScale;
    }

    private float GetLocalForwardExtent(Transform reference)
    {
        Bounds combined = new Bounds(transform.position, Vector3.zero);
        bool hasBounds = false;

        foreach (Collider col in colliders)
        {
            if (col == null) continue;
            if (!hasBounds)
            {
                combined = col.bounds;
                hasBounds = true;
            }
            else
            {
                combined.Encapsulate(col.bounds);
            }
        }

        if (!hasBounds)
        {
            Renderer rend = GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                combined = rend.bounds;
                hasBounds = true;
            }
        }

        if (!hasBounds) return 0.1f;

        Vector3 ext = combined.extents;
        Vector3 fwd = reference != null ? reference.forward : transform.forward;
        return Mathf.Abs(fwd.x) * ext.x + Mathf.Abs(fwd.y) * ext.y + Mathf.Abs(fwd.z) * ext.z;
    }

    public void OnThrown(Vector3 velocity, GameObject thrower)
    {
        IsHeld = false;
        hasBeenThrown = true;
        lastThrower = thrower;
        gripParent = null;
        windUpLocalOffset = Vector3.zero;
        windUpLocalRot = Quaternion.identity;

        transform.SetParent(null, true);
        transform.localScale = initialLocalScale;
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