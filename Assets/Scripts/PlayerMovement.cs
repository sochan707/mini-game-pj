using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] public float speed = 3f;
    [SerializeField] public float turnSpeed = 360f;
    [SerializeField] public float jumpForce = 6f;
    [SerializeField] public float jumpCooldown = 2.0f;
    [SerializeField] public float dashSpeed = 12f;
    [SerializeField] public float dashTime = 0.15f;
    [SerializeField] public float dashCooldown = 5f;
    Rigidbody rb;
    Collider playerCollider;
    Vector3 move;
    float facingAngle;
    bool jumpPressed;
    float dashEnd, nextDash;
    Vector3 dashDirection;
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

    bool HashKeyboard(Keyboard k)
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
        // TO DO
    }

    void Update()
    {
        var k = Keyboard.current;
        // Game Over (Switching scene)
        if (transform.position.y < -1f)
        {
            EndGameController.PlayerWon = false;
            SceneManager.LoadScene("EndGame");
            return;
        }
        
        if (!HashKeyboard(k)) return;

        // Getting Dash
        if (k.leftShiftKey.wasPressedThisFrame && Time.time >= nextDash)
        {
            dashDirection = move != Vector3.zero ? move : transform.forward;
            dashEnd = Time.time + dashTime;
            nextDash = Time.time + dashCooldown;
        }
        // Getting if the player jumpPressed
        if (k.spaceKey.wasPressedThisFrame)
        {
            jumpPressed = true;
        }

        // WASD movement
        Movement(k);
    }

    void FixedUpdate()
    {
        Vector3 v = new Vector3(move.x * speed, rb.linearVelocity.y, move.z * speed);
        if (Time.time < dashEnd)
        {
            v = new Vector3(dashDirection.x * dashSpeed, 0f, dashDirection.z * dashSpeed);
        }
        Face();
        
        float groundCheckDistance = transform.position.y - playerCollider.bounds.min.y + 0.1f;
        if (jumpPressed && Physics.Raycast(transform.position, Vector3.down, groundCheckDistance))
        {
            v.y = jumpForce;
        }
        jumpPressed = false;
        rb.linearVelocity = v;
    }
}
