using UnityEngine;

// Takes a bot from stone to stone. BotMover walks, this script picks the stone and jumps.
[RequireComponent(typeof(BotMover))]
public class TsunamiBot : MonoBehaviour
{
    [SerializeField] TsunamiCameraController scrollingCamera;
    [SerializeField] StonePoint firstPoint;
    [SerializeField] float startDelay = 0.3f;
    [SerializeField] float reachDistance = 1.2f;
    [SerializeField] float randomOffset = 0.5f;   // so two matches are not the same

    BotMover mover;
    PlayerMovement movement;
    Rigidbody body;
    StonePoint point;
    Vector3 target;
    float waited;
    float stuckTime;

    void Awake()
    {
        mover = GetComponent<BotMover>();
        movement = GetComponent<PlayerMovement>();
        body = GetComponent<Rigidbody>();
    }

    void Start()
    {
        GoTo(firstPoint);
    }

    void Update()
    {
        if (Time.timeScale == 0f || !scrollingCamera.HasStarted)
        {
            return;
        }

        if (movement.IsDead())
        {
            mover.Stop();
            return;
        }

        waited = waited + Time.deltaTime;
        if (waited < startDelay)
        {
            return;
        }

        // switch only on the ground. In the air it would steer to the next stone too early
        if (movement.IsGrounded() && FlatToTarget().magnitude < reachDistance && point.next.Length > 0)
        {
            GoTo(point.next[Random.Range(0, point.next.Length)]);
        }
        mover.SetGoal(target);

        if (movement.CanControl() && movement.IsGrounded())
        {
            if (NeedsJump(FlatToTarget().normalized))
            {
                movement.PressJump();
            }
            JumpWhenStuck();
        }
    }

    void GoTo(StonePoint newPoint)
    {
        point = newPoint;
        target = point.transform.position;

        // the last point stays exact, so the bot ends up past the finish line
        if (point.next.Length > 0)
        {
            target.x += Random.Range(-randomOffset, randomOffset);
            target.z += Random.Range(-randomOffset, randomOffset);
        }
    }

    Vector3 FlatToTarget()
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        return toTarget;
    }

    // true at the edge of a stone, or when something is in the way at shin height
    bool NeedsJump(Vector3 direction)
    {
        Vector3 ahead = transform.position + direction * 0.7f;
        // 1.05: just below the feet, so the side of a stone under water does not count
        bool ground = Physics.Raycast(ahead, Vector3.down, 1.05f, ~0, QueryTriggerInteraction.Ignore);
        Vector3 shin = transform.position + Vector3.down * 0.55f;
        bool blocked = Physics.Raycast(shin, direction, 0.7f, ~0, QueryTriggerInteraction.Ignore);
        return !ground || blocked;
    }

    // safety net: a bot that stands still for a moment jumps
    void JumpWhenStuck()
    {
        Vector3 flatSpeed = body.linearVelocity;
        flatSpeed.y = 0f;

        if (flatSpeed.magnitude > 1f)
        {
            stuckTime = 0f;
            return;
        }

        stuckTime = stuckTime + Time.deltaTime;
        if (stuckTime > 0.2f)
        {
            movement.PressJump();
            stuckTime = 0f;
        }
    }
}
