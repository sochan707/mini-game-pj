using UnityEngine;

// Easy Tsunami bot. Takes a bot from stone to stone, but starts late, walks slower
// and never pushes or dives, so the player can beat it.
[RequireComponent(typeof(BotMover))]
[RequireComponent(typeof(PlayerPush))]
public class EasyTsunamiBot : MonoBehaviour
{
    [SerializeField] TsunamiCameraController scrollingCamera;
    [SerializeField] float minStartDelay = 0.3f;
    [SerializeField] float maxStartDelay = 0.9f;
    [SerializeField] float reachDistance = 1.2f;
    [SerializeField] float randomOffset = 0.5f;   // so two matches are not the same
    [SerializeField] bool canPush = true;
    [SerializeField] float pushRange = 1.5f;
    [SerializeField] float diveDistance = 5f;     // dive when this close to the finish line

    // shortcut: left alone, about 1 bot in 200 still falls in on the first rocks, mostly when two meet.
    // Trace those jumps if it shows up in play
    const float MoveScale = 0.8f;    // share of the walk speed
    const float SlowGap = 9f;        // walks slower only this far ahead of the wave

    Transform wave;

    BotMover mover;
    PlayerMovement movement;
    Rigidbody body;
    PlayerPush push;
    PlayerMovement player;     // bots push the player only, not each other
    Transform finishLine;
    StonePoint point;
    StonePoint[] allPoints;
    float startDelay;
    Vector3 target;
    float waited;
    float stuckTime;
    bool wasStunned;

    void Awake()
    {
        // Hard was picked in the lobby: add the Hard script, hand it our references and stop here
        if (ScoreManager.hardBots)
        {
            HardTsunamiBot hard = gameObject.AddComponent<HardTsunamiBot>();
            hard.Setup(scrollingCamera);
            enabled = false;
            return;
        }

        mover = GetComponent<BotMover>();
        movement = GetComponent<PlayerMovement>();
        body = GetComponent<Rigidbody>();
        push = GetComponent<PlayerPush>();
        // BotMover stops at edges, so this script walks the bot itself
        mover.enabled = false;

        // easy values. Set here, because the values saved in the scene win over the ones above
        minStartDelay = 0.8f;
        maxStartDelay = 1.2f;
        canPush = false;
        diveDistance = 0f;   // 0 means never dive
    }

    void Start()
    {
        player = GameObject.Find("Player").GetComponent<PlayerMovement>();
        finishLine = GameObject.Find("FinishLine").transform;
        allPoints = FindObjectsByType<StonePoint>(FindObjectsSortMode.None);
        wave = FindFirstObjectByType<TsunamiWaveController>().transform;
        startDelay = Random.Range(minStartDelay, maxStartDelay);
        GoTo(NearestPoint());
    }

    void Update()
    {
        // noted before the early returns, so a shove during the start delay counts too
        if (movement.IsStunned())
        {
            wasStunned = true;
        }

        if (Time.timeScale == 0f || !scrollingCamera.HasStarted)
        {
            return;
        }

        if (movement.IsDead())
        {
            movement.SetMoveInput(Vector3.zero);
            return;
        }

        waited = waited + Time.deltaTime;
        if (waited < startDelay)
        {
            return;
        }

        // a shove can put the bot on another stone. Pick again before the check below, so it goes on from there
        if (wasStunned && movement.CanControl() && movement.IsGrounded())
        {
            PickNewTarget();
            wasStunned = false;
        }

        // switch only on the ground. In the air it would steer to the next stone too early
        if (movement.IsGrounded() && FlatToTarget().magnitude < reachDistance && point.next.Length > 0)
        {
            GoTo(point.next[Random.Range(0, point.next.Length)]);
        }
        WalkToTarget();

        if (canPush)
        {
            PushPlayerInFront();
        }

        if (movement.CanControl() && movement.IsGrounded())
        {
            if (CanDiveToFinish())
            {
                movement.PressDive();
                return;
            }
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

    StonePoint NearestPoint()
    {
        StonePoint nearest = point;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < allPoints.Length; i++)
        {
            Vector3 position = allPoints[i].transform.position;
            bool farBehind = position.z < transform.position.z - 3f;
            bool deadEnd = allPoints[i].next.Length == 0 && position.z < finishLine.position.z;
            if (farBehind || deadEnd)
            {
                continue;
            }

            Vector3 toPoint = position - transform.position;
            toPoint.y = 0f;
            if (toPoint.magnitude < nearestDistance)
            {
                nearest = allPoints[i];
                nearestDistance = toPoint.magnitude;
            }
        }
        return nearest;
    }

    // after a shove. Walking back to the middle of a stone lets the wave catch the bot,
    // so when it is already there or past it, it goes straight on
    void PickNewTarget()
    {
        StonePoint near = NearestPoint();
        Vector3 toNear = near.transform.position - transform.position;
        toNear.y = 0f;

        if (near.next.Length > 0 && near.transform.position.z < transform.position.z + 1.5f && toNear.magnitude < 5f)
        {
            GoTo(near.next[Random.Range(0, near.next.Length)]);
        }
        else
        {
            GoTo(near);
        }
    }

    Vector3 FlatToTarget()
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        return toTarget;
    }

    // also steers in the air, so the bot can brake and not fly over the stone
    void WalkToTarget()
    {
        Vector3 toTarget = FlatToTarget();
        if (toTarget.magnitude < 0.4f)
        {
            movement.SetMoveInput(Vector3.zero);
        }
        else
        {
            Vector3 direction = toTarget.normalized;
            // slower on the ground only, so jumps still reach the next rock.
            // Full speed near the wave, or it gets caught
            if (movement.IsGrounded() && transform.position.z - wave.position.z > SlowGap)
            {
                direction = direction * MoveScale;
            }
            movement.SetMoveInput(direction);
        }
    }

    // never leaves the route to chase. A player already down is left alone, so they can get up
    void PushPlayerInFront()
    {
        if (player.IsDead() || player.IsStunned() || player.IsLying() || player.IsRecovering())
        {
            return;
        }

        if (mover.IsInFront(player.transform.position, pushRange))
        {
            push.TryPush();
        }
    }

    // a dive is faster than running, but the bot lies down after it, so only at the end
    bool CanDiveToFinish()
    {
        float left = finishLine.position.z - transform.position.z;
        if (left <= 0f || left > diveDistance || transform.forward.z < 0.9f)
        {
            return false;
        }

        // only when there is sand at the line, so the bot does not dive into the water
        Vector3 landing = transform.position + transform.forward * left;
        return Physics.Raycast(landing, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore);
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
        if (stuckTime > 0.1f)
        {
            movement.PressJump();
            stuckTime = 0f;
        }
    }
}
