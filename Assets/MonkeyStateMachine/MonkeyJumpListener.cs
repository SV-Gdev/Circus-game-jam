using UnityEngine;

public class MonkeyJumpListener : MonoBehaviour
{
    [SerializeField] private MonkeyStateMachine stateMachine;
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private float jumpReachLift = 0.08f;

    private bool isInJumpArc;
    private Vector3 leftBaseLocalPos;
    private Vector3 rightBaseLocalPos;

    private void Awake()
    {
        if (stateMachine == null)
            stateMachine = GetComponent<MonkeyStateMachine>();

        if (leftArm != null) leftBaseLocalPos = leftArm.localPosition;
        if (rightArm != null) rightBaseLocalPos = rightArm.localPosition;
    }

    private void OnEnable()
    {
        if (stateMachine != null)
        {
            stateMachine.OnJumped += HandleJumped;
            stateMachine.OnLanded += HandleLanded;
        }
    }

    private void OnDisable()
    {
        if (stateMachine != null)
        {
            stateMachine.OnJumped -= HandleJumped;
            stateMachine.OnLanded -= HandleLanded;
        }
    }

    private void HandleJumped(MonkeyStance stanceAtJump, float jumpVelocityY)
    {
        isInJumpArc = true;
        // Put your jump-only logic here (e.g., play jump audio, trigger jump animation/event)
    }

    private void HandleLanded(MonkeyStance stanceAtLand)
    {
        isInJumpArc = false;
    }

    private void LateUpdate()
    {
        if (leftArm == null || rightArm == null) return;

        float lift = isInJumpArc ? jumpReachLift : 0f;
        leftArm.localPosition = Vector3.Lerp(
            leftArm.localPosition,
            leftBaseLocalPos + Vector3.up * lift,
            Time.deltaTime * 10f
        );
        rightArm.localPosition = Vector3.Lerp(
            rightArm.localPosition,
            rightBaseLocalPos + Vector3.up * lift,
            Time.deltaTime * 10f
        );
    }
}