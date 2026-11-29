using UnityEngine;

public class MonkeyArmAnimatorBridge : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator armAnimator;
    [SerializeField] private MonkeyStateMachine stateMachine;
    [SerializeField] private MonkeyThrowController throwController;

    [Header("Animator Parameter Names")]
    [SerializeField] private string carryingBool = "IsCarrying";
    [SerializeField] private string windingUpBool = "IsWindingUp";
    [SerializeField] private string pickUpTrigger = "PickUp";
    [SerializeField] private string throwTrigger = "Throw";
    [SerializeField] private string punchTrigger = "Punch";
    [SerializeField] private string cancelTrigger = "Cancel";

    private float lastThrowTime;

    private void Awake()
    {
        if (armAnimator == null)
            armAnimator = GetComponentInChildren<Animator>();

        if (stateMachine == null)
            stateMachine = GetComponentInParent<MonkeyStateMachine>();
        if (stateMachine == null)
            stateMachine = GetComponent<MonkeyStateMachine>();

        if (throwController == null)
            throwController = GetComponentInParent<MonkeyThrowController>();
        if (throwController == null)
            throwController = GetComponent<MonkeyThrowController>();
    }

    private void OnEnable()
    {
        if (stateMachine != null)
        {
            stateMachine.OnCarryingChanged += HandleCarryingChanged;
            stateMachine.OnWindUpChanged += HandleWindUpChanged;
            stateMachine.OnItemPickedUp += HandleItemPickedUp;
            stateMachine.OnItemThrown += HandleItemThrown;
        }
    }

    private void OnDisable()
    {
        if (stateMachine != null)
        {
            stateMachine.OnCarryingChanged -= HandleCarryingChanged;
            stateMachine.OnWindUpChanged -= HandleWindUpChanged;
            stateMachine.OnItemPickedUp -= HandleItemPickedUp;
            stateMachine.OnItemThrown -= HandleItemThrown;
        }
    }

    private void HandleCarryingChanged(bool carrying)
    {
        if (armAnimator != null)
            armAnimator.SetBool(carryingBool, carrying);
    }

    private void HandleWindUpChanged(bool windingUp)
    {
        if (armAnimator == null) return;

        armAnimator.SetBool(windingUpBool, windingUp);

        // If wind-up stops while still carrying and right after a throw, treat it as a cancel
        bool justThrown = (Time.time - lastThrowTime) < 0.05f;
        if (!windingUp && !justThrown && stateMachine != null && stateMachine.IsCarryingItem)
        {
            armAnimator.ResetTrigger(throwTrigger);
            armAnimator.SetTrigger(cancelTrigger);
        }
    }

    private void HandleItemPickedUp(GameObject item)
    {
        if (armAnimator != null)
            armAnimator.SetTrigger(pickUpTrigger);
    }

    private void HandleItemThrown(GameObject item, Vector3 velocity)
    {
        lastThrowTime = Time.time;
        if (armAnimator == null) return;
        armAnimator.ResetTrigger(cancelTrigger);
        armAnimator.SetTrigger(throwTrigger);
    }

    public void TriggerPunch()
    {
        if (armAnimator == null) return;
        if (stateMachine != null && stateMachine.IsCarryingItem) return;
        armAnimator.SetTrigger(punchTrigger);
    }
}