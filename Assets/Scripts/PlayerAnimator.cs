using UnityEngine;

public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;          // the Animator on the blob child
    [SerializeField] float speedDamp = 0.1f;     // smooths Idle <-> Walk
    [SerializeField] float leanPerAccel = 0.4f;  // degrees of pitch per unit/s² of forward acceleration
    [SerializeField] float bankPerTurn = 0.03f;  // degrees of roll per degree/s of turning
    [SerializeField] float maxLean = 12f;
    [SerializeField] float leanSmooth = 0.12f;   // seconds to settle

    Rigidbody rb;
    PlayerMovement movement;
    Vector3 lastVelocity;
    float lastYaw;
    Vector2 leanTarget, lean, leanVelocity;      // x = pitch (forward/back), y = roll (into turns)

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        movement = GetComponent<PlayerMovement>();
        lastYaw = rb.rotation.eulerAngles.y;
    }

    // Velocity only changes in physics steps, so measure acceleration and turn rate here.
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 v = rb.linearVelocity;
        Vector3 accel = new Vector3(v.x - lastVelocity.x, 0f, v.z - lastVelocity.z) / dt;
        float yaw = rb.rotation.eulerAngles.y;
        float turnRate = Mathf.DeltaAngle(lastYaw, yaw) / dt;
        lastVelocity = v;
        lastYaw = yaw;

        Vector3 forward = rb.rotation * Vector3.forward;
        leanTarget = new Vector2(
            Mathf.Clamp(Vector3.Dot(accel, forward) * leanPerAccel, -maxLean, maxLean),
            Mathf.Clamp(-turnRate * bankPerTurn, -maxLean, maxLean));
    }

    void Update()
    {
        Vector3 v = rb.linearVelocity;
        animator.SetFloat("Speed", new Vector2(v.x, v.z).magnitude, speedDamp, Time.deltaTime);
        animator.SetFloat("VerticalSpeed", v.y);
        animator.SetBool("Grounded", movement.isGrounded());
        animator.SetBool("Stunned", movement.isStunned);
        animator.SetBool("Recovering", movement.isRecovering);

        lean = Vector2.SmoothDamp(lean, leanTarget, ref leanVelocity, leanSmooth);
        animator.transform.localRotation = Quaternion.Euler(lean.x, 0f, lean.y);
    }
}