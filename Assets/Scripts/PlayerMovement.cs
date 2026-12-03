using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] float speed = 6f;
    [SerializeField] float acceleration = 30f;
    [SerializeField] float deceleration = 40f;
    [SerializeField] float turnSpeed = 720f;
    [SerializeField] float jumpForce = 6f;
    [SerializeField, Range(0f, 1f)] float airControl = 0.5f;
    [SerializeField] float jumpCooldown = 5.0f;
    [SerializeField] float knockbackUp = 2.5f;
    [SerializeField] float stunFriction = 8f;
    [SerializeField] float recoverTime = 0.5f;
    Rigidbody rb;
    Collider playerCollider;
    Vector3 move;
    float facingAngle;
    bool jumpPressed;
    float nextJumpTime;
    float stunUntil, recoverUntil;

    public bool canJump => Time.time >= jumpCooldown;
    public bool isStunned => Time.time < stunUntil;
    public bool isRecovering => Time.time >= stunUntil && Time.time < recoverUntil;
    bool canControl => Time.time >= recoverUntil;
    // Awake
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }
    // Start
    void Start()
    {
        facingAngle = transform.eulerAngles.y;
    }

    bool HasKeyboard(Keyboard k)
    {
        if (k != null) return true;
        move = Vector3.zero;
        return false;
    }

    // Movement Direction
    void Face()
    {
        if (move == Vector3.zero) return;
        float target = Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg;
        facingAngle = Mathf.MoveTowardsAngle(facingAngle, target, turnSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(Quaternion.Euler(0f, facingAngle, 0f));
    }

    // Player Movement (WASD)
    void Movement(Keyboard k)
    {
        move = new Vector3(
            (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
            0f,
            (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)
        ).normalized;
    }
    
    // Player Jump
    void Jump(Keyboard k)
    {

        if (k.spaceKey.wasPressedThisFrame) jumpPressed = true;
    }

    public bool isGrounded()
    {
        float distance = transform.position.y - playerCollider.bounds.min.y + 0.1f;
        return Physics.Raycast(transform.position, Vector3.down, distance);
    }
    void ApplyJump(ref Vector3 v, bool grounded)
    {
        if (jumpPressed && grounded && Time.time >= nextJumpTime)
        {
            v.y = jumpForce;
            nextJumpTime = Time.time + jumpCooldown;
        }    
        jumpPressed = false;
    }

    // Knockback
    public void Knockback(Vector3 direction, float force, float stunTime)
    {
        direction.y = 0f;
        direction.Normalize();
        rb.linearVelocity = direction * force + Vector3.up * knockbackUp;
        stunUntil = Time.time + stunTime;
        recoverUntil = stunUntil + recoverTime;
    }

    // Walking
    Vector3 Walk(Vector3 v, bool grounded)
    {
        Vector3 horizontal = new Vector3(v.x, 0f, v.z);
        float rate = move != Vector3.zero ? acceleration : deceleration;
        if(!grounded) rate *= airControl;
        horizontal = Vector3.MoveTowards(horizontal, move * speed, rate * Time.fixedDeltaTime);
        return new Vector3(horizontal.x, v.y, horizontal.z);
    }

    void Update()
    {
        var k = Keyboard.current;
        if (!HasKeyboard(k)) return;

        // Knockback test
        if (k.iKey.wasPressedThisFrame) Knockback(-transform.forward, 8f, 0.6f);
        
        // Jump (Checking)

        Jump(k);
        // WASD movement
        Movement(k);
    }

    void FixedUpdate()
    {
        bool grounded = isGrounded();
        Vector3 v = rb.linearVelocity;

        if (canControl)
        {
            Face();
            v = Walk(v, grounded);
            ApplyJump(ref v, grounded);
        } else
        {
            Vector3 horizontal = Vector3.MoveTowards(new Vector3(v.x, 0f, v.z), Vector3.zero, stunFriction * Time.fixedDeltaTime);
            v = new Vector3(horizontal.x, v.y, horizontal.z);
            jumpPressed = false;
        }

        rb.linearVelocity = v;
    }
}
