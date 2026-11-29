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
    [SerializeField] private int throwMouseButton = 0; // Left click: hold to raise/pull back, release to throw
    [SerializeField] private float interactRange = 5.0f;
    [SerializeField] private float interactSphereRadius = 0.6f;
    [SerializeField] private LayerMask interactableMask = ~0;
    [SerializeField] private float throwSpeed = 24f;
    [SerializeField] private float upwardLookBonus = 4.5f;
    [SerializeField] private float arcReleaseLift = 2.2f;
    [SerializeField] private Vector3 propWindUpOffset = new Vector3(0f, 0.14f, -0.12f);
    [SerializeField] private Vector3 propWindUpEuler = new Vector3(-25f, 0f, 0f);
    [SerializeField] private bool enableDebugLogs = true;

    [Header("ScriptableObject Item Registry")]
    [SerializeField] private ThrowableItemData[] registeredItems;
    [SerializeField] private ThrowableItemData defaultItemData;

    private IThrowable heldThrowable;
    private ScriptableThrowableProp heldScriptableProp;
    private GameObject heldObject;
    private bool isWindingUp;
    private float windUpBlend;

    public bool HasHeldItem => heldThrowable != null;
    public bool IsWindingUp => isWindingUp;

    public event Action<IInteractable> OnInteractPerformed;
    public event Action<bool> OnWindUpChanged;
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
        if (heldThrowable == null)
        {
            windUpBlend = Mathf.MoveTowards(windUpBlend, 0f, Time.deltaTime * 16f);

            if (Input.GetKeyDown(interactKey))
            {
                if (enableDebugLogs)
                    Debug.Log($"[ThrowCtrl] F pressed to grab. cam={(cameraTransform != null ? cameraTransform.name : "NULL")}");
                TryInteract();
            }
            return;
        }

        bool holdingThrowButton = Input.GetMouseButton(throwMouseButton);

        if (holdingThrowButton && !isWindingUp)
            SetWindingUp(true);
        else if (!holdingThrowButton && isWindingUp)
        {
            SetWindingUp(false);
            ThrowHeldItem();
            return;
        }

        float targetBlend = isWindingUp ? 1f : 0f;
        windUpBlend = Mathf.Lerp(windUpBlend, targetBlend, Time.deltaTime * 18f);

        if (heldScriptableProp != null)
        {
            heldScriptableProp.SetWindUpPose(
                propWindUpOffset * windUpBlend,
                Quaternion.Euler(propWindUpEuler * windUpBlend)
            );
        }
    }

    private ThrowableItemData ResolveItemDataForObject(GameObject target)
    {
        if (target == null) return defaultItemData;

        string cleanName = target.name.Replace("(Clone)", "").Trim();

        if (registeredItems != null)
        {
            foreach (ThrowableItemData data in registeredItems)
            {
                if (data == null || data.ItemPrefab == null) continue;
                if (target == data.ItemPrefab || string.Equals(cleanName, data.ItemPrefab.name, StringComparison.OrdinalIgnoreCase))
                    return data;
            }
        }

        return defaultItemData;
    }

    private void SetWindingUp(bool windingUp)
    {
        if (isWindingUp == windingUp) return;
        isWindingUp = windingUp;

        if (enableDebugLogs)
            Debug.Log($"[ThrowCtrl] isWindingUp -> {isWindingUp} (heldObject={(heldObject != null ? heldObject.name : "NULL")})");

        OnWindUpChanged?.Invoke(isWindingUp);
        if (stateMachine != null)
            stateMachine.SetWindingUp(isWindingUp);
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
            if (hit.collider.transform.root == playerRoot)
                continue;

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && !interactable.CanInteract(gameObject))
                continue;

            interactable?.Interact(gameObject);
            if (interactable != null)
                OnInteractPerformed?.Invoke(interactable);

            IThrowable throwable = hit.collider.GetComponentInParent<IThrowable>();
            ThrowableItemData resolvedData = null;

            if (throwable == null)
            {
                GameObject propRoot = hit.collider.attachedRigidbody != null
                    ? hit.collider.attachedRigidbody.gameObject
                    : hit.collider.gameObject;

                resolvedData = ResolveItemDataForObject(propRoot);
                if (resolvedData != null)
                {
                    ScriptableThrowableProp dynamicProp = propRoot.AddComponent<ScriptableThrowableProp>();
                    dynamicProp.InitializeData(resolvedData, enableDebugLogs);
                    throwable = dynamicProp;
                }
            }

            if (throwable != null && !throwable.IsHeld)
            {
                heldThrowable = throwable;
                heldScriptableProp = throwable as ScriptableThrowableProp;
                heldObject = throwable is Component comp ? comp.gameObject : hit.collider.gameObject;

                if (resolvedData == null && heldScriptableProp != null)
                    resolvedData = heldScriptableProp.ItemData;

                Transform targetHold = holdPoint != null ? holdPoint : cameraTransform;
                heldThrowable.OnPickedUp(targetHold);

                if (stateMachine != null)
                    stateMachine.SetCarryingItem(true, heldObject, resolvedData);

                if (enableDebugLogs)
                    Debug.Log($"[ThrowCtrl] Grabbed '{heldObject.name}' using data '{(resolvedData != null ? resolvedData.name : "None")}'.");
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

        float speedMult = (heldScriptableProp != null && heldScriptableProp.ItemData != null && heldScriptableProp.ItemData.UseCustomThrowStats)
            ? heldScriptableProp.ItemData.ThrowSpeedMultiplier
            : 1f;

        Vector3 arcDir = (aimDir + Vector3.up * 0.14f).normalized;
        float upLift = Mathf.Max(0f, aimDir.y) * upwardLookBonus + (arcReleaseLift * windUpBlend);
        Vector3 velocity = (arcDir * (throwSpeed * speedMult)) + (Vector3.up * upLift);

        GameObject thrownObj = heldObject;
        IThrowable itemToThrow = heldThrowable;

        heldThrowable = null;
        heldScriptableProp = null;
        heldObject = null;
        windUpBlend = 0f;

        itemToThrow.OnThrown(velocity, gameObject);
        OnThrowPerformed?.Invoke(thrownObj);

        if (stateMachine != null)
            stateMachine.NotifyItemThrown(thrownObj, velocity);

        if (enableDebugLogs)
            Debug.Log($"[ThrowCtrl] Threw '{thrownObj.name}' with velocity {velocity}");
    }
}