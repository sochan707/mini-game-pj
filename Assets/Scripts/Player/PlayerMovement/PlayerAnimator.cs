using UnityEngine;

// Sends the player's state to the Animator, and adds a small lean on top of the clips:
// forward when speeding up, back when braking, and sideways into turns.
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;          // the Animator on the blob child
    [SerializeField] float speedDamp = 0.1f;     // smooths the Idle <-> Walk blend
    [SerializeField] float leanPerAccel = 0.4f;  // degrees of forward lean per unit/s² of speeding up
    [SerializeField] float bankPerTurn = 0.03f;  // degrees of side lean per degree/s of turning
    [SerializeField] float maxLean = 12f;
    [SerializeField] float leanSmooth = 0.12f;   // seconds to settle

    Rigidbody rb;
    PlayerMovement movement;

    Vector3 lastVelocity;
    float lastYaw;

    float targetPitch;  // forward / back lean we want
    float targetRoll;   // side lean we want
    float pitch;
    float roll;
    float pitchVelocity; // used by SmoothDamp
    float rollVelocity;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        movement = GetComponent<PlayerMovement>();
        lastYaw = rb.rotation.eulerAngles.y;
    }

    // Velocity only changes in physics steps, so speeding up and turning are measured here.
    void FixedUpdate()
    {
        Vector3 velocity = rb.linearVelocity;
        Vector3 speedChange = velocity - lastVelocity;
        speedChange.y = 0f;
        Vector3 acceleration = speedChange / Time.fixedDeltaTime;

        float yaw = rb.rotation.eulerAngles.y;
        float turnRate = Mathf.DeltaAngle(lastYaw, yaw) / Time.fixedDeltaTime;

        lastVelocity = velocity;
        lastYaw = yaw;

        Vector3 forward = rb.rotation * Vector3.forward;
        float forwardAcceleration = Vector3.Dot(acceleration, forward);
        targetPitch = Mathf.Clamp(forwardAcceleration * leanPerAccel, -maxLean, maxLean);
        targetRoll = Mathf.Clamp(-turnRate * bankPerTurn, -maxLean, maxLean);
    }

    void Update()
    {
        Vector3 velocity = rb.linearVelocity;
        float horizontalSpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;

        animator.SetFloat("Speed", horizontalSpeed, speedDamp, Time.deltaTime);
        animator.SetFloat("VerticalSpeed", velocity.y);
        animator.SetBool("Grounded", movement.IsGrounded());
        animator.SetBool("Stunned", movement.IsStunned());
        animator.SetBool("Recovering", movement.IsRecovering());
        animator.SetBool("Diving", movement.IsDiving());
        animator.SetBool("Lying", movement.IsLying());
        animator.SetBool("Dead", movement.IsDead());

        // No extra lean while diving, knocked over or drowning. Those clips already set the pose.
        float wantPitch = 0f;
        float wantRoll = 0f;
        if (movement.CanControl())
        {
            wantPitch = targetPitch;
            wantRoll = targetRoll;
        }
        pitch = Mathf.SmoothDamp(pitch, wantPitch, ref pitchVelocity, leanSmooth);
        roll = Mathf.SmoothDamp(roll, wantRoll, ref rollVelocity, leanSmooth);
        animator.transform.localRotation = Quaternion.Euler(pitch, 0f, roll);
    }

    public void PlayPush()
    {
        animator.SetTrigger("Push");
    }
}
