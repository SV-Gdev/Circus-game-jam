using System;
using UnityEngine;

public class MonkeyThrowController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MonkeyStateMachine stateMachine;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform holdPoint;

    [Header("Interact & Throw Settings")]
    [SerializeField] private KeyCode interactKey = KeyCode.F;
    [SerializeField] private float interactRange = 5.0f;
    [SerializeField] private float interactSphereRadius = 0.6f;
    [SerializeField] private LayerMask interactableMask = ~0;
    [SerializeField] private float throwSpeed = 24f;
    [SerializeField] private float upwardLookBonus = 4.5f;

    private IThrowable heldThrowable;
    private GameObject heldObject;

    public bool HasHeldItem => heldThrowable != null;

    public event Action<IInteractable> OnInteractPerformed;
    public event Action<GameObject> OnThrowPerformed;

    private void Awake()
    {
        if (stateMachine == null)
            stateMachine = GetComponentInParent<MonkeyStateMachine>();
        if (stateMachine == null)
            stateMachine = GetComponent<MonkeyStateMachine>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        if (Input.GetKeyDown(interactKey))
            Debug.Log($"[ThrowCtrl] F pressed. heldThrowable={(heldThrowable != null)}, cam={(cameraTransform != null ? cameraTransform.name : "NULL")}");

        if (heldThrowable == null && Input.GetKey(interactKey))
            TryInteract();

        if (heldThrowable != null && Input.GetKeyUp(interactKey))
            ThrowHeldItem();
    }

    private void TryInteract()
    {
        if (cameraTransform == null) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        RaycastHit[] hits = Physics.SphereCastAll(
            ray,
            interactSphereRadius,
            interactRange,
            interactableMask,
            QueryTriggerInteraction.Ignore
        );

        if (hits == null || hits.Length == 0) return;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        Transform playerRoot = stateMachine != null ? stateMachine.transform.root : transform.root;

        foreach (RaycastHit hit in hits)
        {
            // Skip the monkey itself, first-person arms, or hold point
            if (hit.collider.transform.root == playerRoot)
                continue;

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable == null || !interactable.CanInteract(gameObject))
                continue;

            interactable.Interact(gameObject);
            OnInteractPerformed?.Invoke(interactable);

            IThrowable throwable = hit.collider.GetComponentInParent<IThrowable>();
            if (throwable != null && !throwable.IsHeld)
            {
                heldThrowable = throwable;
                heldObject = hit.collider.attachedRigidbody != null
                    ? hit.collider.attachedRigidbody.gameObject
                    : hit.collider.gameObject;

                Transform targetHold = holdPoint != null ? holdPoint : cameraTransform;
                heldThrowable.OnPickedUp(targetHold);

                if (stateMachine != null)
                    stateMachine.SetCarryingItem(true, heldObject);
            }

            return;
        }
    }
    private void ThrowHeldItem()
    {
        if (heldThrowable == null) return;

        Vector3 aimDir = cameraTransform != null
            ? cameraTransform.forward.normalized
            : transform.forward.normalized;

        float upLift = Mathf.Max(0f, aimDir.y) * upwardLookBonus;
        Vector3 velocity = (aimDir * throwSpeed) + (Vector3.up * upLift);

        GameObject thrownObj = heldObject;
        IThrowable itemToThrow = heldThrowable;

        heldThrowable = null;
        heldObject = null;

        itemToThrow.OnThrown(velocity, gameObject);
        OnThrowPerformed?.Invoke(thrownObj);

        if (stateMachine != null)
            stateMachine.NotifyItemThrown(thrownObj, velocity);

        Debug.Log($"[ThrowCtrl] Threw '{thrownObj.name}' with velocity {velocity}");
    }
}