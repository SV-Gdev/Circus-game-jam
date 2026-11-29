using System;
using UnityEngine;

public class ScriptableThrowableProp : MonoBehaviour, IInteractable, IThrowable
{
    [SerializeField] private ThrowableItemData itemData;
    [SerializeField] private bool enableDebugLogs = true;

    private Rigidbody rb;
    private Collider[] colliders;
    private Vector3 initialLocalScale;
    private GameObject lastThrower;
    private bool hasBeenThrown;

    private Transform gripParent;
    private Vector3 baseGripLocalPos;
    private Quaternion baseGripLocalRot;
    private Vector3 windUpLocalOffset;
    private Quaternion windUpLocalRot = Quaternion.identity;

    public ThrowableItemData ItemData => itemData;
    public string InteractionPrompt => itemData != null ? $"Pick up {itemData.ItemName}" : "Pick up prop";
    public bool IsHeld { get; private set; }
    public Rigidbody Body => rb;

    public event Action<GameObject> OnInteracted;
    public event Action<GameObject> OnPickedUpEvent;
    public event Action<Vector3, GameObject> OnThrownEvent;
    public event Action<Vector3> OnDroppedEvent;

    public void InitializeData(ThrowableItemData data, bool debugLogs = true)
    {
        itemData = data;
        enableDebugLogs = debugLogs;
        EnsurePhysicsComponents();
    }

    private void Awake()
    {
        initialLocalScale = transform.localScale;
        EnsurePhysicsComponents();
    }

    private void EnsurePhysicsComponents()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();

        colliders = GetComponentsInChildren<Collider>(true);
        if (colliders == null || colliders.Length == 0)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            colliders = new Collider[] { box };
        }
    }

    public bool CanInteract(GameObject interactor) => !IsHeld;

    public void Interact(GameObject interactor)
    {
        OnInteracted?.Invoke(interactor);
    }

    public void OnPickedUp(Transform holdParent)
    {
        EnsurePhysicsComponents();

        IsHeld = true;
        hasBeenThrown = false;
        lastThrower = null;
        gripParent = holdParent;

        rb.isKinematic = true;
        rb.useGravity = false;
        SetCollidersEnabled(false);

        transform.SetParent(null, true);
        transform.localScale = initialLocalScale;

        float forwardPadding = itemData != null ? itemData.GripForwardPadding : 0.04f;
        Vector3 manualOffset = itemData != null ? itemData.ManualGripOffset : Vector3.zero;
        float forwardExtent = GetLocalForwardExtent(holdParent);

        baseGripLocalPos = manualOffset + new Vector3(0f, 0f, forwardExtent + forwardPadding);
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
        transform.position = gripParent.position + gripParent.rotation * localOffset;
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
        EnsurePhysicsComponents();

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
            Debug.Log($"[ScriptableThrowableProp] '{name}' thrown with velocity {velocity} by '{thrower?.name ?? "None"}'.");

        OnThrownEvent?.Invoke(velocity, thrower);
    }

    public void OnDropped(Vector3 dropVelocity)
    {
        EnsurePhysicsComponents();

        IsHeld = false;
        hasBeenThrown = false;
        lastThrower = null;
        gripParent = null;
        windUpLocalOffset = Vector3.zero;
        windUpLocalRot = Quaternion.identity;

        transform.SetParent(null, true);
        transform.localScale = initialLocalScale;
        SetCollidersEnabled(true);

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = dropVelocity;

        if (enableDebugLogs)
            Debug.Log($"[ScriptableThrowableProp] '{name}' dropped gently with velocity {dropVelocity}.");

        OnDroppedEvent?.Invoke(dropVelocity);
    }

    private void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;
        float minSpeed = itemData != null ? itemData.MinImpactSpeed : 3.5f;

        if (!hasBeenThrown) return;
        if (lastThrower != null && (collision.gameObject == lastThrower || collision.collider.transform.root == lastThrower.transform.root))
            return;

        if (impactSpeed < minSpeed)
            return;

        IDamageable damageable = collision.collider.GetComponentInParent<IDamageable>();
        if (damageable == null)
            damageable = collision.collider.GetComponentInChildren<IDamageable>();

        if (damageable != null && !damageable.IsDead)
        {
            float baseDmg = itemData != null ? itemData.BaseDamage : 25f;
            float mult = (itemData != null && itemData.UseCustomThrowStats) ? itemData.DamageMultiplier : 1f;
            float finalDamage = baseDmg * mult;

            ContactPoint contact = collision.GetContact(0);
            damageable.TakeDamage(finalDamage, contact.point, contact.normal, lastThrower);

            MonkeyStateMachine sm = lastThrower != null ? lastThrower.GetComponent<MonkeyStateMachine>() : null;
            if (sm != null)
                sm.NotifyDamageDealt(damageable, finalDamage);

            if (enableDebugLogs)
                Debug.Log($"[ScriptableThrowableProp] Applied {finalDamage} damage to '{collision.collider.name}'.");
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