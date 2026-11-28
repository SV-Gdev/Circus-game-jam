using System;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MonkeyClimbController : MonoBehaviour
{
    public enum ClimbMode { None, RopeClimb, RopeWalk, RopeSwing, WallClimb }

    [Header("References")]
    [SerializeField] private MonkeyStateMachine stateMachine;
    [SerializeField] private MonkeyWalkCamera monkeyCamera;
    [SerializeField] private MonkeyArmAnimator monkeyArms;
    [SerializeField] private Transform cameraTransform;

    [Header("Detection")]
    [SerializeField] private string ropeTag = "Rope";
    [SerializeField] private string walkRopeTag = "WalkRope";
    [SerializeField] private string wallTag = "ClimbableWall";
    [SerializeField] private float wallCheckDistance = 0.85f;
    [SerializeField] private float grabCooldown = 0.25f;

    [Header("Rope Climb & Wall Climb Speeds")]
    [SerializeField] private float verticalClimbSpeed = 4.5f;
    [SerializeField] private float sidewaysClimbSpeed = 3.8f;
    [SerializeField] private float ropeStickSnapSpeed = 10f;

    [Header("Rope Walk (Tightrope)")]
    [SerializeField] private float ropeWalkSpeed = 3.0f;
    [SerializeField] private float ropeCenterPullSpeed = 6f;

    [Header("Rope Swing")]
    [SerializeField] private float swingPumpForce = 12f;
    [SerializeField] private float swingGravity = 14f;
    [SerializeField] private float swingDamping = 0.992f;
    [SerializeField] private float maxSwingAngle = 55f;
    [SerializeField] private float jumpOffBoost = 6.5f;

    private CharacterController controller;
    private MonkeyWalkMovement walkMovement;

    [Header("Corner Wrap")]
    [SerializeField] private float wrapDuration = 0.22f;
    [SerializeField] private float wrapGraceTime = 0.3f;

    private bool isWrapping;
    private float wrapT, wrapGrace;
    private Vector3 wrapStart, wrapControl, wrapEnd, wrapEndNormal;

    private ClimbMode currentMode = ClimbMode.None;
    private Transform activeRope;
    private Vector3 wallNormal = Vector3.back;

    private float swingAngle;
    private float swingAngularVelocity;
    private Vector3 swingPivot;
    private float ropeLength = 3.5f;
    private Vector3 swingForwardDir;

    private float cooldownTimer;
    private Vector3 externalVelocity;

    public event Action<ClimbMode, ClimbMode> OnClimbModeChanged;

    public bool IsControllingMovement => currentMode != ClimbMode.None;
    public ClimbMode CurrentMode => currentMode;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        walkMovement = GetComponent<MonkeyWalkMovement>();

        if (stateMachine == null)
            stateMachine = GetComponent<MonkeyStateMachine>();

        if (cameraTransform == null && monkeyCamera != null)
            cameraTransform = monkeyCamera.transform;
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (currentMode == ClimbMode.None)
        {
            CheckForWallClimbStart();
            ApplyExternalVelocity();
            return;
        }

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        switch (currentMode)
        {
            case ClimbMode.RopeClimb:
                HandleRopeClimb(h, v);
                break;

            case ClimbMode.RopeWalk:
                HandleRopeWalk(h, v);
                break;

            case ClimbMode.RopeSwing:
                HandleRopeSwing(h, v);
                break;

            case ClimbMode.WallClimb:
                HandleWallClimb(h, v);
                break;
        }
    }

    private void CheckForWallClimbStart()
    {
        if (cooldownTimer > 0f) return;

        float v = Input.GetAxis("Vertical");
        float h = Input.GetAxis("Horizontal");
        if (v <= 0.1f && Mathf.Abs(h) <= 0.1f) return;

        // If grounded, only latch on when pressing forward (W) into the wall
        if (controller.isGrounded && v <= 0.1f) return;

        Vector3 checkDir = cameraTransform != null
            ? new Vector3(cameraTransform.forward.x, 0f, cameraTransform.forward.z).normalized
            : transform.forward;

        if (checkDir.sqrMagnitude < 0.01f) checkDir = transform.forward;

        if (Physics.Raycast(transform.position + Vector3.up * 0.25f, checkDir, out RaycastHit hit, wallCheckDistance))
        {
            if (hit.collider.CompareTag(wallTag))
            {
                wallNormal = hit.normal;
                EnterMode(ClimbMode.WallClimb, MonkeyStance.Climbing);
            }
        }
    }

    private void HandleRopeClimb(float h, float v)
    {
        if (Input.GetKeyDown(KeyCode.E) && activeRope != null)
        {
            StartSwingingOnRope(activeRope);
            return;
        }

        if (Input.GetButtonDown("Jump"))
        {
            Vector3 launchDir = (cameraTransform != null ? cameraTransform.forward : transform.forward) * 4.5f;
            launchDir.y = jumpOffBoost;
            ReleaseToAir(launchDir, fireJumpEvent: true);
            return;
        }

        bool isClimbingNow = (Mathf.Abs(h) > 0.1f) || (Mathf.Abs(v) > 0.1f);
        if (stateMachine != null)
            stateMachine.SetClimbMoving(isClimbingNow);

        Vector3 inputMove = Vector3.up * (v * verticalClimbSpeed);
        if (cameraTransform != null)
        {
            Vector3 camRight = new Vector3(cameraTransform.right.x, 0f, cameraTransform.right.z).normalized;
            inputMove += camRight * (h * sidewaysClimbSpeed);
        }

        Vector3 move = inputMove;
        if (activeRope != null)
        {
            Vector3 toRopeXZ = new Vector3(activeRope.position.x - transform.position.x, 0f, activeRope.position.z - transform.position.z);
            if (toRopeXZ.magnitude > 0.35f)
                move += toRopeXZ * ropeStickSnapSpeed;
        }

        controller.Move(move * Time.deltaTime);
        UpdateVisuals(inputMove.magnitude, false, MonkeyStance.Climbing);
    }

    private void HandleRopeWalk(float h, float v)
    {
        if (activeRope == null)
        {
            ReleaseToAir(Vector3.zero, fireJumpEvent: false);
            return;
        }

        bool isWalkingRopeNow = (Mathf.Abs(h) > 0.1f) || (Mathf.Abs(v) > 0.1f);
        if (stateMachine != null)
            stateMachine.SetClimbMoving(isWalkingRopeNow);

        Vector3 ropeDir = activeRope.forward.normalized;
        Vector3 ropeSide = Vector3.Cross(Vector3.up, ropeDir).normalized;

        float dirSign = 1f;
        if (cameraTransform != null)
        {
            float alignment = Vector3.Dot(new Vector3(cameraTransform.forward.x, 0f, cameraTransform.forward.z).normalized, ropeDir);
            dirSign = alignment >= 0f ? 1f : -1f;
        }

        Vector3 forwardMove = ropeDir * (v * dirSign * ropeWalkSpeed);
        Vector3 balanceMove = ropeSide * (h * ropeWalkSpeed * 0.45f);

        Vector3 delta = transform.position - activeRope.position;
        float alongRope = Vector3.Dot(delta, ropeDir);
        Vector3 closestPointOnRope = activeRope.position + ropeDir * alongRope;
        Vector3 centerPull = (closestPointOnRope - transform.position) * ropeCenterPullSpeed;
        centerPull.y = -2f;

        if (Input.GetButtonDown("Jump"))
        {
            Vector3 jumpVel = forwardMove + Vector3.up * jumpOffBoost;
            ReleaseToAir(jumpVel, fireJumpEvent: true);
            return;
        }

        Vector3 totalMove = forwardMove + balanceMove + centerPull;
        controller.Move(totalMove * Time.deltaTime);

        float speed = new Vector3(forwardMove.x + balanceMove.x, 0f, forwardMove.z + balanceMove.z).magnitude;
        UpdateVisuals(speed, true, MonkeyStance.BipedalWalk);
    }

    private void HandleRopeSwing(float h, float v)
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            EnterMode(ClimbMode.RopeClimb, MonkeyStance.Climbing);
            return;
        }

        if (stateMachine != null)
            stateMachine.SetClimbMoving(false);

        float pumpInput = Mathf.Abs(h) > Mathf.Abs(v) ? h : v;
        swingAngularVelocity += -pumpInput * swingPumpForce * Time.deltaTime;

        float angularAccel = -(swingGravity / Mathf.Max(0.5f, ropeLength)) * Mathf.Sin(swingAngle * Mathf.Deg2Rad);
        swingAngularVelocity += angularAccel * Time.deltaTime;
        swingAngularVelocity *= swingDamping;

        swingAngle += swingAngularVelocity * Time.deltaTime;
        swingAngle = Mathf.Clamp(swingAngle, -maxSwingAngle, maxSwingAngle);

        if (Mathf.Abs(swingAngle) >= maxSwingAngle)
            swingAngularVelocity = 0f;

        float rad = swingAngle * Mathf.Deg2Rad;
        Vector3 targetPos = swingPivot
            + swingForwardDir * (Mathf.Sin(rad) * ropeLength)
            + Vector3.down * (Mathf.Cos(rad) * ropeLength);

        Vector3 frameDelta = targetPos - transform.position;
        Vector3 swingVelocity = frameDelta / Mathf.Max(Time.deltaTime, 0.0001f);

        if (Input.GetButtonDown("Jump"))
        {
            Vector3 launchVel = swingVelocity * 1.15f + Vector3.up * (jumpOffBoost * 0.7f);
            ReleaseToAir(launchVel, fireJumpEvent: true);
            return;
        }

        controller.Move(frameDelta);
        UpdateVisuals(swingVelocity.magnitude, false, MonkeyStance.Swinging);
    }

    private void HandleWallClimb(float h, float v)
    {
        if (isWrapping)
        {
            UpdateWrap();
            return;
        }
        if (wrapGrace > 0f) wrapGrace -= Time.deltaTime;

        bool isClimbingNow = (Mathf.Abs(h) > 0.1f) || (Mathf.Abs(v) > 0.1f);
        if (stateMachine != null)
            stateMachine.SetClimbMoving(isClimbingNow);

        Vector3 wallUp = Vector3.up;
        Vector3 wallRight = Vector3.Cross(wallNormal, wallUp).normalized;

        Vector3 chestOrigin = transform.position + Vector3.up * 0.35f;
        Vector3 footOrigin = transform.position + Vector3.down * 0.35f;

        bool chestOnWall = Physics.Raycast(chestOrigin, -wallNormal, out RaycastHit hit, wallCheckDistance + 0.3f)
                           && hit.collider.CompareTag(wallTag);
        bool footOnWall = Physics.Raycast(footOrigin, -wallNormal, wallCheckDistance + 0.4f);

        if (chestOnWall)
            wallNormal = hit.normal;

        // ---- Edge detection: look ahead sideways, wrap before the wall is lost ----
        bool blockSideways = false;
        if (chestOnWall && Mathf.Abs(h) > 0.1f)
        {
            Vector3 sideDir = wallRight * Mathf.Sign(h);
            Vector3 leadOrigin = chestOrigin + sideDir * (controller.radius + 0.2f);

            bool wallAhead = Physics.Raycast(leadOrigin, -wallNormal, out RaycastHit leadHit, wallCheckDistance + 0.3f)
                             && leadHit.collider.CompareTag(wallTag);

            if (!wallAhead)
            {
                if (TryBeginWrap(chestOrigin, sideDir, hit.distance))
                    return;                 // wrap animation takes over next frame

                blockSideways = true;       // free edge, nothing to wrap onto: hold, don't fall
            }
        }

        // Top ledge mantle
        if (!chestOnWall && footOnWall && v > 0.1f)
        {
            Vector3 stepOver = (Vector3.up * 0.65f) + (-wallNormal * (controller.radius + 0.45f));
            controller.Move(stepOver);
            ReleaseToAir(-wallNormal * 2.5f, fireJumpEvent: false);
            return;
        }

        // Wall jump
        if (Input.GetButtonDown("Jump"))
        {
            Vector3 horizontalPush = (v < -0.1f) ? (wallNormal * 5.5f) : (-wallNormal * 1.2f);
            Vector3 wallJumpVel = horizontalPush + (wallRight * (h * 3.0f)) + (Vector3.up * (jumpOffBoost * 1.15f));
            ReleaseToAir(wallJumpVel, fireJumpEvent: true);
            return;
        }

        if (wrapGrace <= 0f &&
            ((!chestOnWall && !footOnWall) || (controller.isGrounded && v < -0.1f)))
        {
            ReleaseToAir(Vector3.zero, fireJumpEvent: false);
            return;
        }

        float sideInput = blockSideways ? 0f : h;
        Vector3 climbInputMove = (wallUp * (v * verticalClimbSpeed)) + (wallRight * (sideInput * sidewaysClimbSpeed));
        Vector3 move = climbInputMove + (-wallNormal * 2.0f);

        controller.Move(move * Time.deltaTime);
        UpdateVisuals(climbInputMove.magnitude, false, MonkeyStance.Climbing);
    }

    private bool TryBeginWrap(Vector3 chestOrigin, Vector3 sideDir, float frontDist)
    {
        float r = controller.radius;
        Vector3 pos = transform.position;
        RaycastHit hit;

        // Inner corner: another climbable wall directly ahead in the travel direction
        if (Physics.Raycast(chestOrigin, sideDir, out hit, r + 0.5f) && hit.collider.CompareTag(wallTag))
        {
            Vector3 n = Flat(hit.normal);
            Vector3 end = hit.point + n * (r + 0.1f);
            end.y = pos.y;
            BeginWrap(pos, (pos + end) * 0.5f, end, n);
            return true;
        }

        // Outer corner: start beyond the edge and INSIDE the wall's thickness
        // (measured from the real wall surface), then cast back to hit the side face.
        float[] extraDepths = { 0.15f, 0.4f, 0.7f };
        foreach (float extra in extraDepths)
        {
            float depth = frontDist + extra;
            Vector3 origin = chestOrigin + sideDir * (r + 0.5f) - wallNormal * depth;

            if (Physics.Raycast(origin, -sideDir, out hit, r + 1.0f) &&
                hit.collider.CompareTag(wallTag) &&
                Vector3.Dot(hit.normal, sideDir) > 0.5f)
            {
                Vector3 n = Flat(hit.normal);
                Vector3 edge = hit.point + wallNormal * depth;           // corner on the front plane
                Vector3 end = hit.point + n * (r + 0.1f);                // spot on the side face
                end.y = pos.y;
                Vector3 control = edge + (wallNormal + sideDir) * (r + 0.3f); // swing out around the corner
                control.y = pos.y;

                BeginWrap(pos, control, end, n);
                return true;
            }
        }
        return false;
    }

    private static Vector3 Flat(Vector3 n)
    {
        n.y = 0f;
        return n.sqrMagnitude < 0.001f ? Vector3.back : n.normalized;
    }

    private void BeginWrap(Vector3 start, Vector3 control, Vector3 end, Vector3 endNormal)
    {
        isWrapping = true;
        wrapT = 0f;
        wrapStart = start;
        wrapControl = control;
        wrapEnd = end;
        wrapEndNormal = endNormal;
    }

    private void UpdateWrap()
    {
        wrapT += Time.deltaTime / Mathf.Max(0.05f, wrapDuration);
        float t = Mathf.Clamp01(wrapT);

        // Quadratic Bezier around the corner
        Vector3 p = Vector3.Lerp(Vector3.Lerp(wrapStart, wrapControl, t),
                                 Vector3.Lerp(wrapControl, wrapEnd, t), t);

        // Disable the controller so the corner can't block the move
        controller.enabled = false;
        transform.position = p;
        controller.enabled = true;

        if (stateMachine != null)
            stateMachine.SetClimbMoving(true);
        UpdateVisuals(sidewaysClimbSpeed, false, MonkeyStance.Climbing);

        if (t >= 1f)
        {
            isWrapping = false;
            wallNormal = wrapEndNormal;
            wrapGrace = wrapGraceTime;
        }
    }
    private void SnapToFace(RaycastHit hit)
    {
        Vector3 n = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
        if (n.sqrMagnitude < 0.01f) return;

        Vector3 target = hit.point + n * (controller.radius + 0.1f);
        Vector3 delta = target - transform.position;
        delta.y = 0f;

        wallNormal = n;
        controller.Move(delta);
    }

    private void StartSwingingOnRope(Transform rope)
    {
        activeRope = rope;
        swingPivot = rope.position + Vector3.up * 2.5f;
        ropeLength = Mathf.Clamp(Vector3.Distance(transform.position, swingPivot), 1.5f, 6f);

        swingForwardDir = cameraTransform != null
            ? new Vector3(cameraTransform.forward.x, 0f, cameraTransform.forward.z).normalized
            : transform.forward;
        if (swingForwardDir.sqrMagnitude < 0.01f) swingForwardDir = transform.forward;

        swingAngle = 12f;
        swingAngularVelocity = 18f;

        EnterMode(ClimbMode.RopeSwing, MonkeyStance.Swinging);
    }

    private void EnterMode(ClimbMode mode, MonkeyStance stance)
    {
        if (currentMode == mode) return;

        ClimbMode previousMode = currentMode;
        currentMode = mode;
        externalVelocity = Vector3.zero;

        if (stateMachine != null)
        {
            stateMachine.SetWalkMoving(false);
            stateMachine.SetClimbMoving(false);
            stateMachine.SetStance(stance);
        }

        if (walkMovement != null)
            walkMovement.enabled = false;

        if (monkeyCamera != null)
            monkeyCamera.CurrentStance = stance;

        OnClimbModeChanged?.Invoke(previousMode, currentMode);
    }

    public void ReleaseToAir(Vector3 exitVelocity, bool fireJumpEvent = false)
    {
        ClimbMode previousMode = currentMode;
        currentMode = ClimbMode.None;
        activeRope = null;
        cooldownTimer = grabCooldown;
        externalVelocity = exitVelocity;

        if (stateMachine != null)
        {
            stateMachine.SetClimbMoving(false);
            stateMachine.SetStance(MonkeyStance.BipedalWalk);
            if (fireJumpEvent)
                stateMachine.NotifyJump(exitVelocity.y);
        }

        if (monkeyCamera != null)
            monkeyCamera.CurrentStance = MonkeyStance.BipedalWalk;

        if (walkMovement != null)
        {
            walkMovement.enabled = true;
            walkMovement.ApplyLaunchVelocity(exitVelocity);
        }

        if (previousMode != ClimbMode.None)
            OnClimbModeChanged?.Invoke(previousMode, ClimbMode.None);
    }

    private void ApplyExternalVelocity()
    {
        if (externalVelocity.sqrMagnitude < 0.01f) return;

        // Apply horizontal impulse only; MonkeyWalkMovement handles vertical gravity
        Vector3 horizontalImpulse = new Vector3(externalVelocity.x, 0f, externalVelocity.z);
        controller.Move(horizontalImpulse * Time.deltaTime);
        externalVelocity = Vector3.Lerp(externalVelocity, Vector3.zero, Time.deltaTime * 6f);

        if (controller.isGrounded && externalVelocity.sqrMagnitude < 0.05f)
        {
            externalVelocity = Vector3.zero;
            if (stateMachine != null)
                stateMachine.NotifyLanded();
        }
    }

    private void UpdateVisuals(float speed, bool isGrounded, MonkeyStance stance)
    {
        if (monkeyCamera != null)
            monkeyCamera.UpdateWalkCamera(speed, isGrounded);

        if (monkeyArms != null)
            monkeyArms.UpdateArms(speed, isGrounded, stance);
    }

    private void OnTriggerStay(Collider other)
    {
        if (cooldownTimer > 0f) return;

        if (other.CompareTag(ropeTag) && currentMode == ClimbMode.None)
        {
            if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Space))
            {
                activeRope = other.transform;
                EnterMode(ClimbMode.RopeClimb, MonkeyStance.Climbing);
            }
        }
        else if (other.CompareTag(walkRopeTag) && currentMode == ClimbMode.None)
        {
            activeRope = other.transform;
            EnterMode(ClimbMode.RopeWalk, MonkeyStance.BipedalWalk);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (activeRope != null && other.transform == activeRope &&
            (currentMode == ClimbMode.RopeClimb || currentMode == ClimbMode.RopeWalk))
        {
            ReleaseToAir(Vector3.zero, fireJumpEvent: false);
        }
    }
}