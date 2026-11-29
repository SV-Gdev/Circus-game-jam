using UnityEngine;

public class MonkeyArmAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MonkeyStateMachine stateMachine;
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;

    [Header("Bipedal Waddle (Upright Balance)")]
    [SerializeField] private Vector3 bipedBaseOffset = new Vector3(0f, 0.02f, -0.02f);
    [SerializeField] private Vector3 bipedBaseEuler = new Vector3(-8f, 0f, 18f);
    [SerializeField] private float bipedCycleSpeed = 7.5f;
    [SerializeField] private float bipedSwingForward = 0.06f;
    [SerializeField] private float bipedOutwardFlare = 0.04f;
    [SerializeField] private float bipedPitchSwing = 16f;

    [Header("Climbing (Hand-Over-Hand Reach)")]
    [SerializeField] private Vector3 climbBaseOffset = new Vector3(0.06f, 0.14f, 0.12f);
    [SerializeField] private Vector3 climbBaseEuler = new Vector3(-38f, 0f, -10f);
    [SerializeField] private float climbCycleSpeed = 10f;
    [SerializeField] private float climbVerticalReach = 0.11f;
    [SerializeField] private float climbForwardGrab = 0.05f;
    [SerializeField] private float climbPitchReach = 24f;

    [Header("Swinging (Overhead Rope Grip)")]
    [SerializeField] private Vector3 swingBaseOffset = new Vector3(0.11f, 0.22f, 0.10f);
    [SerializeField] private Vector3 swingBaseEuler = new Vector3(-55f, 0f, -16f);
    [SerializeField] private float swingSwayAmount = 0.025f;

    [Header("One-Handed Carry, Wind-Up & Throw Pose")]
    [SerializeField] private Vector3 oneHandCarryPosOffset = new Vector3(0.07f, 0.05f, 0.14f);
    [SerializeField] private Vector3 oneHandCarryEuler = new Vector3(-28f, 0f, -8f);
    [SerializeField] private Vector3 oneHandWindUpOffset = new Vector3(0.05f, 0.18f, -0.14f);
    [SerializeField] private Vector3 oneHandWindUpEuler = new Vector3(-45f, 0f, 0f);
    [SerializeField] private Vector3 oneHandThrowImpulsePos = new Vector3(0f, 0.06f, 0.24f);
    [SerializeField] private float oneHandThrowPitchSnap = 35f;

    [Header("Two-Handed Carry, Wind-Up & Throw Pose")]
    [SerializeField] private Vector3 twoHandCarryPosOffset = new Vector3(0.14f, 0.06f, 0.16f);
    [SerializeField] private Vector3 twoHandCarryEuler = new Vector3(-34f, 12f, -4f);
    [SerializeField] private Vector3 twoHandWindUpOffset = new Vector3(0.12f, 0.20f, -0.16f);
    [SerializeField] private Vector3 twoHandWindUpEuler = new Vector3(-50f, 8f, 0f);
    [SerializeField] private Vector3 twoHandThrowImpulsePos = new Vector3(0.04f, 0.07f, 0.26f);
    [SerializeField] private float twoHandThrowPitchSnap = 40f;

    [Header("Throw Timing & Blend")]
    [SerializeField] private float windUpLerpSpeed = 18f;
    [SerializeField] private float throwAnimDuration = 0.14f;
    [SerializeField] private float throwSnapLerpSpeed = 24f;

    [Header("Look Sway (Follows Mouse Inertia)")]
    [SerializeField] private float swayAmount = 0.015f;
    [SerializeField] private float maxSway = 0.04f;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = false;

    private Vector3 leftStartPos;
    private Vector3 rightStartPos;
    private Quaternion leftStartRot;
    private Quaternion rightStartRot;

    private ThrowableItemData activeItemData;
    private bool isWalkMoving;
    private bool isClimbMoving;
    private bool isCarryingItem;
    private bool isWindingUp;
    private float throwTimer;
    private float lastMoveSpeed;
    private float cycleTimer;
    private Vector3 lookSwayOffset;

    private void Awake()
    {
        if (stateMachine == null)
            stateMachine = GetComponentInParent<MonkeyStateMachine>();

        if (leftArm != null)
        {
            leftStartPos = leftArm.localPosition;
            leftStartRot = leftArm.localRotation;
        }

        if (rightArm != null)
        {
            rightStartPos = rightArm.localPosition;
            rightStartRot = rightArm.localRotation;
        }
    }

    private void OnEnable()
    {
        if (stateMachine != null)
        {
            stateMachine.OnWalkMovementChanged += HandleWalkMovementChanged;
            stateMachine.OnClimbMovementChanged += HandleClimbMovementChanged;
            stateMachine.OnCarryingChanged += HandleCarryingChanged;
            stateMachine.OnActiveItemDataChanged += HandleActiveItemDataChanged;
            stateMachine.OnWindUpChanged += HandleWindUpChanged;
            stateMachine.OnItemThrown += HandleItemThrown;

            activeItemData = stateMachine.ActiveItemData;
            isCarryingItem = stateMachine.IsCarryingItem;
            isWindingUp = stateMachine.IsWindingUp;
        }
    }

    private void OnDisable()
    {
        if (stateMachine != null)
        {
            stateMachine.OnWalkMovementChanged -= HandleWalkMovementChanged;
            stateMachine.OnClimbMovementChanged -= HandleClimbMovementChanged;
            stateMachine.OnCarryingChanged -= HandleCarryingChanged;
            stateMachine.OnActiveItemDataChanged -= HandleActiveItemDataChanged;
            stateMachine.OnWindUpChanged -= HandleWindUpChanged;
            stateMachine.OnItemThrown -= HandleItemThrown;
        }
    }

    private void HandleWalkMovementChanged(bool moving)
    {
        isWalkMoving = moving;
        if (!moving) cycleTimer = 0f;
    }

    private void HandleClimbMovementChanged(bool moving)
    {
        isClimbMoving = moving;
        if (!moving) cycleTimer = 0f;
    }

    private void HandleCarryingChanged(bool carrying)
    {
        isCarryingItem = carrying;
        if (!carrying)
        {
            isWindingUp = false;
            activeItemData = null;
        }
    }

    private void HandleActiveItemDataChanged(ThrowableItemData itemData)
    {
        activeItemData = itemData;
        if (enableDebugLogs)
        {
            string gripLabel = itemData != null ? itemData.GripType.ToString() : "None";
            Debug.Log($"[ArmAnim] ActiveItemData -> '{(itemData != null ? itemData.name : "NULL")}' (Grip={gripLabel})");
        }
    }

    private void HandleWindUpChanged(bool windingUp)
    {
        isWindingUp = windingUp;
        if (enableDebugLogs)
            Debug.Log($"[ArmAnim] HandleWindUpChanged -> {isWindingUp}");
    }

    private void HandleItemThrown(GameObject item, Vector3 throwVelocity)
    {
        isWindingUp = false;
        activeItemData = null;
        throwTimer = throwAnimDuration;
        if (enableDebugLogs)
            Debug.Log($"[ArmAnim] HandleItemThrown -> throwTimer={throwTimer:F2}s");
    }

    public void UpdateArms(float moveSpeed, bool isGrounded, MonkeyStance stance)
    {
        if (leftArm == null || rightArm == null) return;

        lastMoveSpeed = moveSpeed;

        if (throwTimer > 0f)
            throwTimer = Mathf.Max(0f, throwTimer - Time.deltaTime);

        bool isClimbing = (stance == MonkeyStance.Climbing);
        bool isSwinging = (stance == MonkeyStance.Swinging);

        bool isActiveMotion = isClimbing
            ? isClimbMoving
            : (isWalkMoving && isGrounded);

        float cycleRate = isClimbing ? climbCycleSpeed : bipedCycleSpeed;

        if (isActiveMotion && !isSwinging)
        {
            float speedFactor = Mathf.Clamp(lastMoveSpeed / 4f, 0.6f, 1.5f);
            cycleTimer += Time.deltaTime * cycleRate * speedFactor;
        }
        else if (!isSwinging)
        {
            cycleTimer = 0f;
        }

        AnimateSingleArm(leftArm, leftStartPos, leftStartRot, cycleTimer, isActiveMotion, stance, isLeft: true);
        AnimateSingleArm(rightArm, rightStartPos, rightStartRot, cycleTimer + Mathf.PI, isActiveMotion, stance, isLeft: false);

        if (isActiveMotion || isSwinging || isCarryingItem || isWindingUp || throwTimer > 0f)
        {
            float mouseX = Input.GetAxis("Mouse X") * swayAmount;
            float mouseY = Input.GetAxis("Mouse Y") * swayAmount;
            Vector3 targetSway = new Vector3(
                Mathf.Clamp(-mouseX, -maxSway, maxSway),
                Mathf.Clamp(-mouseY, -maxSway, maxSway),
                0f
            );
            lookSwayOffset = Vector3.Lerp(lookSwayOffset, targetSway, Time.deltaTime * 10f);
        }
        else
        {
            lookSwayOffset = Vector3.Lerp(lookSwayOffset, Vector3.zero, Time.deltaTime * 12f);
        }
    }

    private void AnimateSingleArm(
        Transform arm,
        Vector3 basePos,
        Quaternion baseRot,
        float phase,
        bool isActiveMotion,
        MonkeyStance stance,
        bool isLeft)
    {
        float sideSign = isLeft ? -1f : 1f;
        Vector3 stancePosOffset = Vector3.zero;
        Vector3 stanceRotEuler = Vector3.zero;
        Vector3 animPos = Vector3.zero;
        Vector3 animRot = Vector3.zero;

        switch (stance)
        {
            case MonkeyStance.Climbing:
                stancePosOffset = new Vector3(-sideSign * climbBaseOffset.x, climbBaseOffset.y, climbBaseOffset.z);
                stanceRotEuler = new Vector3(climbBaseEuler.x, climbBaseEuler.y, sideSign * climbBaseEuler.z);

                if (isActiveMotion)
                {
                    float reachWave = Mathf.Sin(phase);
                    float grabPulse = Mathf.Max(0f, Mathf.Cos(phase));
                    animPos.y = reachWave * climbVerticalReach;
                    animPos.z = grabPulse * climbForwardGrab;
                    animRot.x = -reachWave * climbPitchReach;
                }
                break;

            case MonkeyStance.Swinging:
                stancePosOffset = new Vector3(-sideSign * swingBaseOffset.x, swingBaseOffset.y, swingBaseOffset.z);
                stanceRotEuler = new Vector3(swingBaseEuler.x, swingBaseEuler.y, sideSign * swingBaseEuler.z);

                float hangSway = Mathf.Sin(Time.time * 3.5f) * swingSwayAmount;
                animPos.x = hangSway;
                animPos.z = Mathf.Cos(Time.time * 3.5f) * (swingSwayAmount * 0.6f);
                break;

            case MonkeyStance.BipedalWalk:
            default:
                stancePosOffset = bipedBaseOffset;
                stancePosOffset.x += sideSign * bipedOutwardFlare;
                stanceRotEuler = bipedBaseEuler;
                stanceRotEuler.z *= sideSign;

                if (isActiveMotion)
                {
                    float forwardWave = Mathf.Sin(phase);
                    animPos.z = forwardWave * bipedSwingForward;
                    animPos.y = Mathf.Abs(forwardWave) * 0.025f;
                    animRot.x = -forwardWave * bipedPitchSwing;
                    animRot.z = sideSign * Mathf.Abs(forwardWave) * 6f;
                }
                break;
        }

        bool isTwoHanded = activeItemData != null && activeItemData.GripType == ItemGripType.TwoHanded;

        Vector3 activeCarryPos = isTwoHanded ? twoHandCarryPosOffset : oneHandCarryPosOffset;
        Vector3 activeCarryEuler = isTwoHanded ? twoHandCarryEuler : oneHandCarryEuler;
        Vector3 activeWindUpPos = isTwoHanded ? twoHandWindUpOffset : oneHandWindUpOffset;
        Vector3 activeWindUpEuler = isTwoHanded ? twoHandWindUpEuler : oneHandWindUpEuler;
        Vector3 activeThrowPos = isTwoHanded ? twoHandThrowImpulsePos : oneHandThrowImpulsePos;
        float activeThrowPitch = isTwoHanded ? twoHandThrowPitchSnap : oneHandThrowPitchSnap;

        if (activeItemData != null && activeItemData.UseCustomPoseOffsets)
        {
            activeCarryPos = activeItemData.CarryPosOffset;
            activeCarryEuler = activeItemData.CarryEuler;
            activeWindUpPos = activeItemData.WindUpBackOffset;
            activeWindUpEuler = activeItemData.WindUpEuler;
            activeThrowPos = activeItemData.ThrowImpulsePos;
            activeThrowPitch = activeItemData.ThrowPitchSnap;
        }

        if (isCarryingItem)
        {
            // For two-handed items, pull both hands inward toward the centerline (-sideSign * activeCarryPos.x)
            float xSign = isTwoHanded ? -sideSign : -sideSign;
            stancePosOffset += new Vector3(xSign * activeCarryPos.x, activeCarryPos.y, activeCarryPos.z);
            stanceRotEuler = new Vector3(activeCarryEuler.x, sideSign * activeCarryEuler.y, sideSign * activeCarryEuler.z);
        }

        if (isWindingUp)
        {
            animPos += new Vector3(-sideSign * activeWindUpPos.x, activeWindUpPos.y, activeWindUpPos.z);
            animRot += new Vector3(activeWindUpEuler.x, sideSign * activeWindUpEuler.y, sideSign * activeWindUpEuler.z);
        }

        if (throwTimer > 0f)
        {
            float throwRatio = Mathf.Sin((throwTimer / throwAnimDuration) * Mathf.PI);
            animPos += activeThrowPos * throwRatio;
            animRot.x += activeThrowPitch * throwRatio;
        }

        Vector3 targetPos = basePos + stancePosOffset + animPos + lookSwayOffset;
        Quaternion targetRot = baseRot * Quaternion.Euler(stanceRotEuler + animRot);

        float lerpSpeed = throwTimer > 0f
            ? throwSnapLerpSpeed
            : (isWindingUp ? windUpLerpSpeed : 12f);

        arm.localPosition = Vector3.Lerp(arm.localPosition, targetPos, Time.deltaTime * lerpSpeed);
        arm.localRotation = Quaternion.Slerp(arm.localRotation, targetRot, Time.deltaTime * lerpSpeed);
    }
}   