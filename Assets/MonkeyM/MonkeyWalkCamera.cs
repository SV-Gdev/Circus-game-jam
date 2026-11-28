using UnityEngine;

public class MonkeyWalkCamera : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerBody;
    [SerializeField] private Transform cameraRoot;

    [Header("Look Settings")]
    [SerializeField] private float mouseSensitivity = 2.0f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 40f; // Locks downward look near hand/chest level

    [Header("Stance Heights")]
    [SerializeField] private float quadrupedHeight = 0.65f;
    [SerializeField] private float bipedalHeight = 1.25f;
    [SerializeField] private float heightTransitionSpeed = 8f;

    [Header("Quadruped Walk (All Fours Scurry)")]
    [SerializeField] private float quadStepFrequency = 11f;
    [SerializeField] private float quadBounceAmount = 0.045f;
    [SerializeField] private float quadSwayAmount = 0.03f;
    [SerializeField] private float quadRollAngle = 2.2f;
    [SerializeField] private float quadPitchTilt = 7f; // Looking slightly forward/down

    [Header("Bipedal Walk (Upright Waddle)")]
    [SerializeField] private float bipedStepFrequency = 7.5f;
    [SerializeField] private float bipedBounceAmount = 0.07f;
    [SerializeField] private float bipedSwayAmount = 0.05f;
    [SerializeField] private float bipedRollAngle = 4.0f; // Heavier side-to-side waddle

    [Header("Sprint Bounce (Up/Down Only)")]
    [SerializeField] private float sprintStepFrequency = 12f;
    [SerializeField] private float sprintBounceAmount = 0.11f;
    [SerializeField] private float sprintNodAngle = 2.5f;
    [SerializeField] private float sprintBlendSpeed = 8f;
    [SerializeField] private float moveBlendSpeed = 10f;

    private float pitch;
    private float gaitTimer;
    private float sprintBlend;
    private float moveBlend;

    public MonkeyStance CurrentStance { get; set; } = MonkeyStance.QuadrupedWalk;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleLook();
        UpdateStanceHeight();
    }

    private void HandleLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        playerBody.Rotate(Vector3.up * mouseX);
        pitch = Mathf.Clamp(pitch - mouseY, minPitch, maxPitch);
    }

    private void UpdateStanceHeight()
    {
        float targetY = (CurrentStance == MonkeyStance.BipedalWalk) ? bipedalHeight : quadrupedHeight;
        Vector3 rootPos = cameraRoot.localPosition;
        rootPos.y = Mathf.Lerp(rootPos.y, targetY, Time.deltaTime * heightTransitionSpeed);
        cameraRoot.localPosition = rootPos;
    }

    // Call from your movement script with current horizontal speed, grounded state, and sprint state
    public void UpdateWalkCamera(float horizontalSpeed, bool isGrounded, bool isSprinting = false)
    {
        bool isMoving = isGrounded && horizontalSpeed > 0.15f;
        bool biped = CurrentStance == MonkeyStance.BipedalWalk;

        // Smooth blends so starting/stopping/sprinting never pops
        moveBlend = Mathf.MoveTowards(moveBlend, isMoving ? 1f : 0f, Time.deltaTime * moveBlendSpeed);
        sprintBlend = Mathf.MoveTowards(sprintBlend, (isMoving && isSprinting) ? 1f : 0f, Time.deltaTime * sprintBlendSpeed);

        float walkFreq = biped ? bipedStepFrequency : quadStepFrequency;
        float walkBounce = biped ? bipedBounceAmount : quadBounceAmount;
        float walkSway = biped ? bipedSwayAmount : quadSwayAmount;
        float walkRoll = biped ? bipedRollAngle : quadRollAngle;
        float basePitchBias = (CurrentStance == MonkeyStance.QuadrupedWalk) ? quadPitchTilt : 0f;

        // Sprint = faster, bigger vertical bounce, NO side sway / roll
        float freq = Mathf.Lerp(walkFreq, sprintStepFrequency, sprintBlend);
        float bounce = Mathf.Lerp(walkBounce, sprintBounceAmount, sprintBlend);
        float sway = Mathf.Lerp(walkSway, 0f, sprintBlend);
        float roll = Mathf.Lerp(walkRoll, 0f, sprintBlend);
        float nod = Mathf.Lerp(1.5f, sprintNodAngle, sprintBlend);

        if (isMoving || moveBlend > 0f)
        {
            float speedFactor = Mathf.Clamp(horizontalSpeed / 4f, 0.6f, 1.5f);
            gaitTimer += Time.deltaTime * freq * speedFactor;
        }
        else
        {
            gaitTimer = 0f;
        }

        float stepWave = Mathf.Abs(Mathf.Sin(gaitTimer)); // head rises/falls on every step
        float sideWave = Mathf.Cos(gaitTimer);
        float idleBreath = Mathf.Sin(Time.time * 2.2f) * 0.012f;

        Vector3 pos = new Vector3(
            sideWave * sway * moveBlend,
            stepWave * bounce * moveBlend + idleBreath * (1f - moveBlend),
            0f);

        float pitchOffset = basePitchBias + stepWave * nod * moveBlend;
        float rollOffset = -sideWave * roll * moveBlend;

        // Clamp final pitch so tilt + step nod never push the camera below maxPitch
        float finalPitch = Mathf.Clamp(pitch + pitchOffset, minPitch, maxPitch);

        transform.localPosition = pos;
        transform.localRotation = Quaternion.Euler(finalPitch, 0f, rollOffset);
    }

    // Optional helper to adjust the downward look lock dynamically (e.g., when climbing or using hands)
    public void SetDownwardPitchLimit(float newMaxPitch)
    {
        maxPitch = Mathf.Clamp(newMaxPitch, minPitch, 85f);
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }
}