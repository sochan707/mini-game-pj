using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] public float speed = 3f;
    [SerializeField] public float turnSpeed = 360f;
    [SerializeField] public float jumpForce = 6f;
    [SerializeField] public float jumpCooldown = 2.0f;
    Rigidbody rb;
    Collider playerCollider;
    Vector3 move;
    float facingAngle;
    bool jumpPressed;
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
    }
    void Start()
    {
        facingAngle = transform.eulerAngles.y;
        Debug.Log("PlayerMove is awake!");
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
    void ApplyJump(ref Vector3 v)
    {
        if (jumpPressed && isGrounded()) v.y = jumpForce;
        jumpPressed = false;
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
        Face();
        Vector3 v = new Vector3(move.x * speed, rb.linearVelocity.y, move.z * speed);
        ApplyJump(ref v);
        rb.linearVelocity = v;
    }
}
