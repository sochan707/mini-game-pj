using UnityEngine;
using UnityEngine.SceneManagement;

// Moves the blob: walk, turn, jump, dive, get knocked over, and drown.
// This script does not read the keyboard. PlayerKeyboardInput (or a bot later)
// tells it what to do with SetMoveInput(), PressJump() and PressDive().
// This is the only script that changes the Rigidbody's velocity.
public class PlayerMovement : MonoBehaviour
{
    [Header("Walking")]
    [SerializeField] float speed = 6f;
    [SerializeField] float acceleration = 30f;
    [SerializeField] float deceleration = 40f;
    [SerializeField] float turnSpeed = 720f;
    [SerializeField, Range(0f, 1f)] float airControl = 0.5f;

    [Header("Jumping")]
    [SerializeField] float jumpForce = 6f;
    [SerializeField] float jumpCooldown = 0.2f;

    [Header("Diving")]
    [SerializeField] float diveSpeed = 9f;
    [SerializeField] float diveUp = 3f;
    [SerializeField] float lieTime = 0.4f;        // how long we stay on our belly after landing
    [SerializeField] float divePushForce = 7f;    // shove given to anyone we dive into
    [SerializeField] float divePushStun = 0.6f;
    [SerializeField] float diveCooldown = 1.5f;   // time from one dive to the next

    [Header("Getting knocked")]
    [SerializeField] float knockbackUp = 2.5f;    // small hop so we leave the ground
    [SerializeField] float stunFriction = 8f;     // how quickly the slide stops
    [SerializeField] float recoverTime = 0.5f;    // time to get back up
    [SerializeField] bool ignoreHitsWhileDown;    // on in Crown Rush, so nobody is kept down forever
    [SerializeField] float safeTime = 1f;         // with the box above on, no hits for this long after getting up

    [Header("Speed boost, Crown Rush only")]
    [SerializeField] float boostScale = 1.3f;     // walk speed times this
    [SerializeField] float boostTime = 2f;

    [Header("Drowning")]
    [SerializeField] float fallY = -1f;           // below this height we are in the water
    [SerializeField] float drownTime = 1.5f;      // length of the drown animation
    [SerializeField] float sinkSpeed = 1f;
    [SerializeField] bool loseGameOnDeath = false; // true in SampleScene: go to EndGame. false: respawn at the start
    [SerializeField] bool respawnAfterDrowning = true; // test, will be false in minigame
    [SerializeField] float removeAfterOut = 5f;   // seconds after drowning until a blob that is out is switched off. 0 = never
    Rigidbody rb;
    Collider playerCollider;
    Vector3 startPosition;

    // input, filled in by PlayerKeyboardInput or a bot
    Vector3 moveInput;
    bool jumpPressed;
    bool divePressed;

    float facingAngle;
    float nextJumpTime;

    bool diving;            // flying through the air after a dive
    float diveStartTime;
    float nextDiveTime;
    bool downFromDive;      // true = lying after a dive, false = knocked over by a push
    float downUntil;        // we are on the ground until this time
    float recoverUntil;     // we are getting back up until this time
    float safeUntil;        // no new knock before this time, when ignoreHitsWhileDown is on
    float boostUntil;       // we walk faster until this time
    bool dead;
    bool outOfRound; // drowned and did not respawn, will be switch off after doing the minigame

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Start()
    {
        facingAngle = transform.eulerAngles.y;
        startPosition = transform.position;
    }

    // ---------- input (called by PlayerKeyboardInput or a bot) ----------

    public void SetMoveInput(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.magnitude > 1f)
        {
            direction.Normalize();
        }
        moveInput = direction;
    }

    public void PressJump()
    {
        jumpPressed = true;
    }

    public void PressDive()
    {
        divePressed = true;
    }

    // ---------- state (read by PlayerAnimator and PlayerPush) ----------

    public bool IsDiving()
    {
        return diving;
    }

    public bool IsStunned()
    {
        return !dead && !downFromDive && Time.time < downUntil;
    }

    // true from the hit until back on the feet. Lying after our own dive does not count
    public bool IsKnockedDown()
    {
        return !dead && !downFromDive && Time.time < recoverUntil;
    }

    public bool IsLying()
    {
        return !dead && downFromDive && Time.time < downUntil;
    }

    public bool IsRecovering()
    {
        return !dead && !diving && Time.time >= downUntil && Time.time < recoverUntil;
    }

    public bool IsDead()
    {
        return dead;
    }

    public bool IsOut()
    {
        return outOfRound;
    }

    public bool CanControl()
    {
        return !dead && !diving && Time.time >= recoverUntil;
    }

    // seconds until the move can be used again (0 = ready). Read by CooldownUI.
    public float GetJumpCooldownLeft()
    {
        return Mathf.Max(0f, nextJumpTime - Time.time);
    }

    public float GetDiveCooldownLeft()
    {
        return Mathf.Max(0f, nextDiveTime - Time.time);
    }

    public bool IsGrounded()
    {
        // A sphere is used instead of a thin ray so standing on a platform edge still counts.
        // Triggers (coins, walls) are ignored so they don't count as ground.
        float radius = playerCollider.bounds.extents.x * 0.9f;
        float distance = transform.position.y - playerCollider.bounds.min.y - radius + 0.1f;
        RaycastHit hit;
        return Physics.SphereCast(transform.position, radius, Vector3.down, out hit, distance, ~0, QueryTriggerInteraction.Ignore);
    }

    // ---------- physics ----------

    void FixedUpdate()
    {
        if (dead)
        {
            // sink slowly while the drown animation plays
            rb.linearVelocity = new Vector3(0f, -sinkSpeed, 0f);
            jumpPressed = false;
            divePressed = false;
            return;
        }

        if (transform.position.y < fallY)
        {
            jumpPressed = false;
            divePressed = false;
            Drown();
            return;
        }

        bool grounded = IsGrounded();
        Vector3 velocity = rb.linearVelocity;

        if (diving)
        {
            // wait a moment so the dive can leave the ground before we check for the landing
            if (grounded && Time.time > diveStartTime + 0.15f)
            {
                diving = false;
                FallOver(lieTime, true);
            }
        }
        else if (CanControl())
        {
            Turn();
            velocity = Walk(velocity, grounded);

            if (jumpPressed && grounded && Time.time >= nextJumpTime)
            {
                velocity.y = jumpForce;
                nextJumpTime = Time.time + jumpCooldown;
            }

            if (divePressed && Time.time >= nextDiveTime)
            {
                velocity = StartDive();
            }
        }
        else
        {
            // knocked over or getting up: no steering, the slide slows down to a stop
            Vector3 slide = new Vector3(velocity.x, 0f, velocity.z);
            slide = Vector3.MoveTowards(slide, Vector3.zero, stunFriction * Time.fixedDeltaTime);
            velocity.x = slide.x;
            velocity.z = slide.z;
        }

        // A press that could not be used this step is thrown away, so it does not fire later.
        jumpPressed = false;
        divePressed = false;
        rb.linearVelocity = velocity;
    }

    // Turn smoothly toward the direction we are walking.
    void Turn()
    {
        if (moveInput == Vector3.zero)
        {
            return;
        }
        float targetAngle = Mathf.Atan2(moveInput.x, moveInput.z) * Mathf.Rad2Deg;
        facingAngle = Mathf.MoveTowardsAngle(facingAngle, targetAngle, turnSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(Quaternion.Euler(0f, facingAngle, 0f));
    }

    // Speed up or slow down toward the input direction. Y is kept for gravity and jumps.
    Vector3 Walk(Vector3 velocity, bool grounded)
    {
        float rate = deceleration;
        if (moveInput != Vector3.zero)
        {
            rate = acceleration;
        }
        if (!grounded)
        {
            rate = rate * airControl;
        }

        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
        float walkSpeed = speed;
        if (Time.time < boostUntil)
        {
            walkSpeed = speed * boostScale;
        }
        horizontal = Vector3.MoveTowards(horizontal, moveInput * walkSpeed, rate * Time.fixedDeltaTime);
        return new Vector3(horizontal.x, velocity.y, horizontal.z);
    }

    // Jump forward the way we are facing. Works from the ground or in the air.
    Vector3 StartDive()
    {
        diving = true;
        diveStartTime = Time.time;
        nextDiveTime = Time.time + diveCooldown;
        Vector3 forward = rb.rotation * Vector3.forward;
        return forward * diveSpeed + Vector3.up * diveUp;
    }

    void FallOver(float duration, bool fromDive)
    {
        downFromDive = fromDive;
        downUntil = Time.time + duration;
        recoverUntil = downUntil + recoverTime;
    }

    // ---------- speed boost ----------

    // for picking up the crown. A new boost restarts the time
    public void Boost()
    {
        boostUntil = Time.time + boostTime;
    }

    // ---------- being hit ----------

    // Called by anything that pushes us: another player, a wall, the tsunami...
    public void Knockback(Vector3 direction, float force, float stunTime)
    {
        if (dead || (ignoreHitsWhileDown && Time.time < safeUntil))
        {
            return;
        }
        direction.y = 0f;
        direction.Normalize();
        rb.linearVelocity = direction * force + Vector3.up * knockbackUp;
        diving = false; // getting hit cancels a dive
        FallOver(stunTime, false);
        safeUntil = recoverUntil + safeTime;
    }

    // Diving into another player knocks them over.
    void OnCollisionEnter(Collision collision)
    {
        if (!diving)
        {
            return;
        }
        PlayerMovement other = collision.collider.GetComponentInParent<PlayerMovement>();
        if (other == null || other == this)
        {
            return;
        }
        other.Knockback(other.transform.position - transform.position, divePushForce, divePushStun);
    }

    // ---------- drowning and respawn ----------

    // Called when we fall into the water. Public so a hazard (the tsunami) can call it too.
    public void Drown()
    {
        if (dead)
        {
            return;
        }
        dead = true;
        diving = false;
        downUntil = 0f;
        recoverUntil = 0f;
        safeUntil = 0f;
        boostUntil = 0f;
        Invoke(nameof(AfterDrowning), drownTime);

        // a blob that is out for good is switched off later, so it stops costing time
        if (!loseGameOnDeath && !respawnAfterDrowning && removeAfterOut > 0f)
        {
            Invoke(nameof(RemoveBody), removeAfterOut);
        }
    }

    // Only the object is switched off. IsDead() and IsOut() still work, so the game still counts it as out.
    void RemoveBody()
    {
        gameObject.SetActive(false);
    }

    void AfterDrowning()
    {
        if (loseGameOnDeath)
        {
            EndGameController.PlayerWon = false;
            SceneManager.LoadScene("EndGame");
        }
        else if (respawnAfterDrowning)
        {
            Respawn();
        }
        else
        {
            outOfRound = true; // stay sucking, minigame manager will sees IsOut()
        }
    }

    public void Respawn()
    {
        dead = false;
        rb.position = startPosition;
        transform.position = startPosition;
        rb.linearVelocity = Vector3.zero;
    }
}
