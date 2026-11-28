using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MonkeyWalkMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MonkeyStateMachine stateMachine;
    [SerializeField] private MonkeyWalkCamera monkeyCamera;
    [SerializeField] private MonkeyArmAnimator monkeyArms;
    [SerializeField] private MonkeyClimbController climbController;

    [Header("Walk Speed")]
    [SerializeField] private float bipedalSpeed = 3.2f;

    [Header("Sprint")]
    [SerializeField] private KeyCode sprintKey = KeyCode.LeftShift;
    [SerializeField] private float sprintSpeed = 5.8f;
    [SerializeField] private float speedChangeRate = 10f;

    [Header("Jump & Gravity")]
    [SerializeField] private float bipedalJumpHeight = 1.05f;
    [SerializeField] private float gravity = -18f;
    [SerializeField] private float coyoteTime = 0.15f;

    private CharacterController controller;
    private Vector3 verticalVelocity;
    private float coyoteTimer;
    private bool wasGrounded;
    private float currentSpeed;
    private bool isSprinting;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (stateMachine == null)
            stateMachine = GetComponent<MonkeyStateMachine>();
        if (climbController == null)
            climbController = GetComponent<MonkeyClimbController>();

        currentSpeed = bipedalSpeed;
    }

    private void Start()
    {
        if (stateMachine != null)
            stateMachine.SetStance(MonkeyStance.BipedalWalk);
    }

    private void OnDisable()
    {
        isSprinting = false;
        if (stateMachine != null)
            stateMachine.SetWalkMoving(false);
    }

    public void ApplyLaunchVelocity(Vector3 launchVel)
    {
        if (launchVel.y > 0.01f)
        {
            verticalVelocity.y = launchVel.y;
            coyoteTimer = 0f;
        }
    }

    private void Update()
    {
        if (climbController != null && climbController.IsControllingMovement)
        {
            if (stateMachine != null)
                stateMachine.SetWalkMoving(false);
            return;
        }

        float moveX = Input.GetAxis("Horizontal");
        float moveZ = Input.GetAxis("Vertical");
        Vector3 moveDir = (transform.right * moveX + transform.forward * moveZ).normalized;

        // Sprint only on the ground while pushing forward
        isSprinting = Input.GetKey(sprintKey) && controller.isGrounded && moveZ > 0.1f;
        float targetSpeed = isSprinting ? sprintSpeed : bipedalSpeed;
        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * speedChangeRate);

        Vector3 horizontalMove = moveDir * currentSpeed;

        if (controller.isGrounded)
        {
            coyoteTimer = coyoteTime;
            if (verticalVelocity.y < 0f)
                verticalVelocity.y = -2f;

            // Fire landing event only if we were previously airborne/jumping
            if (!wasGrounded && stateMachine != null)
                stateMachine.NotifyLanded();
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        wasGrounded = controller.isGrounded;

        // Fire movement-active event when walking stops or starts
        bool isWalkMovingNow = controller.isGrounded && moveDir.sqrMagnitude > 0.01f;
        if (stateMachine != null)
            stateMachine.SetWalkMoving(isWalkMovingNow);

        if (Input.GetButtonDown("Jump") && coyoteTimer > 0f)
        {
            float jumpVel = Mathf.Sqrt(bipedalJumpHeight * -2f * gravity);
            verticalVelocity.y = jumpVel;
            coyoteTimer = 0f;

            // Event-driven jump notification
            if (stateMachine != null)
                stateMachine.NotifyJump(jumpVel);
        }

        verticalVelocity.y += gravity * Time.deltaTime;
        controller.Move((horizontalMove + verticalVelocity) * Time.deltaTime);

        float planarSpeed = new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude;

        if (monkeyCamera != null)
            monkeyCamera.UpdateWalkCamera(planarSpeed, controller.isGrounded, isSprinting);

        MonkeyStance activeStance = stateMachine != null ? stateMachine.CurrentStance : MonkeyStance.BipedalWalk;
        if (monkeyArms != null)
            monkeyArms.UpdateArms(planarSpeed, controller.isGrounded, activeStance);
    }
}