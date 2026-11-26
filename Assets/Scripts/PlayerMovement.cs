using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] float speed = 6f;
    [SerializeField] float acceleration = 30f;
    [SerializeField] float deceleration = 40f;
    [SerializeField] float turnSpeed = 360f;
    [SerializeField] float jumpForce = 6f;
    [SerializeField, Range(0f, 1f)] float airControl = 0.5f;
    [SerializeField] float jumpCooldown = 2.0f;
    Rigidbody rb;
    Collider playerCollider;
    Vector3 move;
    float facingAngle;
    bool jumpPressed;
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }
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

    bool isGrounded()
    {
        float distance = transform.position.y - playerCollider.bounds.min.y + 0.1f;
        return Physics.Raycast(transform.position, Vector3.down, distance);
    }
    void ApplyJump(ref Vector3 v, bool grounded)
    {
        if (jumpPressed && grounded) v.y = jumpForce;
        jumpPressed = false;
    }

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
        
        // Jump (Checking)
        Jump(k);
        // WASD movement
        Movement(k);
    }

    void FixedUpdate()
    {
        bool grounded = isGrounded();
        Face();
        Vector3 v = Walk(rb.linearVelocity, grounded);
        ApplyJump(ref v, grounded);
        rb.linearVelocity = v;
    }
}
