using UnityEngine;

// Easy Crown Rush bot. Goes for the free crown, chases and pushes the wearer, runs away with it.
// Easy to beat: slow to think, walk and push, and it never dives.
[RequireComponent(typeof(BotMover))]
[RequireComponent(typeof(CrownHolder))]
[RequireComponent(typeof(PlayerPush))]
public class EasyCrownRushBot : MonoBehaviour
{
    [SerializeField] Crown crown;
    [SerializeField] Transform crownPoint;      // empty object on the crown, the spot bots walk to
    [SerializeField] float thinkTime;           // these three are set in Awake
    [SerializeField] float minStartDelay;
    [SerializeField] float maxStartDelay;
    [SerializeField] float lookAhead = 1.5f;    // how far in front we look for things in the way
    [SerializeField] float jumpHeight = 1.5f;   // lower than this above the feet = jump over it
    [SerializeField] PlayerMovement[] blobs;    // all four blobs, the bot skips itself
    [SerializeField] float pushRange = 2.2f;
    [SerializeField] float escapeDistance = 4f; // how far ahead it picks a spot to run to
    [SerializeField] float edgeMargin = 5f;     // a push slides a blob about this far

    float walkScale = 0.75f;     // share of walk speed, the player walks at 1
    float crownWalkScale = 0.6f; // slower with the crown, so the player and other bots can catch it
    float pushDelay = 0.6f;     // the wearer has to stay in front this long before a push
    float pushRest = 4f;        // and after a push the bot waits this long for the next

    PlayerMovement movement;
    BotMover mover;
    PlayerPush push;
    CrownHolder myHolder;
    Rigidbody body;
    Collider bodyCollider;
    Vector3 goal;
    Vector3 home;       // the middle of the island, where the crown starts
    float nextThinkTime;
    float startDelay;
    float waited;
    float stuckTime;
    float inFrontTime;
    float nextPushTime;
    float turnSide = 1f;    // 1 = try turning right first, -1 = left
    int solidMask;

    // turns to try when the way is blocked, smallest first
    float[] turnAngles = { 30f, 60f, 90f, 120f, 150f };

    void Awake()
    {
        // Hard was picked in the lobby: add the Hard script, hand it our references and stop here
        if (ScoreManager.hardBots)
        {
            HardCrownRushBot hard = gameObject.AddComponent<HardCrownRushBot>();
            hard.Setup(crown, crownPoint, blobs);
            enabled = false;
            return;
        }

        // Easy values. Set here because the scene still has the old ones saved
        thinkTime = 0.7f;
        minStartDelay = 1.5f;
        maxStartDelay = 2.5f;

        movement = GetComponent<PlayerMovement>();
        body = GetComponent<Rigidbody>();
        bodyCollider = GetComponent<Collider>();
        push = GetComponent<PlayerPush>();
        myHolder = GetComponent<CrownHolder>();
        // BotMover was made for small blobs on tiles, so this script walks the bot itself
        mover = GetComponent<BotMover>();
        mover.enabled = false;
        // other blobs are not walls, so the checks leave them out
        solidMask = ~LayerMask.GetMask("Player");
    }

    void Start()
    {
        home = crown.transform.position;
        startDelay = Random.Range(minStartDelay, maxStartDelay);
        // so the three bots do not all go around the same side
        if (Random.value < 0.5f)
        {
            turnSide = -1f;
        }
    }

    void Update()
    {
        // the round is over
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (movement.IsDead())
        {
            movement.SetMoveInput(Vector3.zero);
            return;
        }

        // give the player a moment to react, there is no countdown
        waited = waited + Time.deltaTime;
        if (waited < startDelay)
        {
            return;
        }

        if (Time.time >= nextThinkTime)
        {
            // small rand extra so bots don't think on the same frame
            nextThinkTime = Time.time + thinkTime + Random.Range(0f, 0.1f);
            Think();
        }
        Walk();
        // every frame, so the push timer counts right
        PushWearer();
    }

    void Think()
    {
        CrownHolder wearer = crown.Holder;

        if (wearer == null)
        {
            goal = crownPoint.position;
        }
        else if (wearer == myHolder)
        {
            goal = FindEscapePoint();
        }
        else
        {
            goal = wearer.transform.position;
        }
    }

    // of 8 ways, the one that ends furthest from the others and away from the water
    Vector3 FindEscapePoint()
    {
        Vector3 best = home;
        float bestScore = -Mathf.Infinity;

        for (int i = 0; i < 8; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            Vector3 point = transform.position + direction * escapeDistance;
            if (!IsAwayFromWater(point) || IsBlocked(direction, escapeDistance, jumpHeight))
            {
                continue;
            }

            // far from the others is good, far from the middle is bad (corners are traps)
            float score = NearestRivalDistance(point) - Vector3.Distance(point, home) * 0.3f;
            if (score > bestScore)
            {
                bestScore = score;
                best = point;
            }
        }
        return best;
    }

    // sand on every side, far enough that one push cannot send us swimming
    bool IsAwayFromWater(Vector3 point)
    {
        return HasGroundBelow(point + Vector3.forward * edgeMargin)
            && HasGroundBelow(point + Vector3.back * edgeMargin)
            && HasGroundBelow(point + Vector3.left * edgeMargin)
            && HasGroundBelow(point + Vector3.right * edgeMargin);
    }

    float NearestRivalDistance(Vector3 point)
    {
        float nearest = Mathf.Infinity;

        for (int i = 0; i < blobs.Length; i++)
        {
            if (blobs[i] == null || blobs[i] == movement || blobs[i].IsDead())
            {
                continue;
            }
            Vector3 toRival = blobs[i].transform.position - point;
            toRival.y = 0f;
            nearest = Mathf.Min(nearest, toRival.magnitude);
        }
        return nearest;
    }

    void Walk()
    {
        Vector3 toGoal = goal - transform.position;
        toGoal.y = 0f;

        if (toGoal.magnitude < 0.3f)
        {
            movement.SetMoveInput(Vector3.zero);
            return;
        }

        // in the air or knocked over: keep the last direction
        if (!movement.CanControl() || !movement.IsGrounded())
        {
            return;
        }

        Vector3 direction = toGoal.normalized;
        // do not look past the goal, or a thing behind the crown would stop us
        float distance = Mathf.Min(lookAhead, toGoal.magnitude);
        bool blocked = IsBlocked(direction, distance, 0.2f);

        // jump only when there is sand to land on, a jump goes about 6
        if (blocked && !IsBlocked(direction, distance, jumpHeight) && HasGroundBelow(transform.position + direction * 6f))
        {
            movement.SetMoveInput(direction);
            movement.PressJump();
            return;
        }

        if (blocked || !HasGroundAhead(direction))
        {
            direction = FindWayAround(direction);
        }

        // slower than the player. Jumps above keep full speed, so they still clear things
        if (crown.Holder == myHolder)
        {
            movement.SetMoveInput(direction * crownWalkScale);
        }
        else
        {
            movement.SetMoveInput(direction * walkScale);
        }
        JumpWhenStuck();
    }

    // only the blob with the crown is worth a push
    void PushWearer()
    {
        CrownHolder wearer = crown.Holder;

        if (wearer == null || wearer == myHolder || !mover.IsInFront(wearer.transform.position, pushRange))
        {
            inFrontTime = 0f;
            return;
        }

        inFrontTime = inFrontTime + Time.deltaTime;
        if (inFrontTime >= pushDelay && Time.time >= nextPushTime && movement.CanControl())
        {
            push.TryPush();
            nextPushTime = Time.time + pushRest;
        }
    }

    // something solid in the way, checked from this height above the feet and up
    bool IsBlocked(Vector3 direction, float distance, float height)
    {
        float radius = bodyCollider.bounds.extents.x * 0.9f;
        Vector3 origin = transform.position;
        origin.y = bodyCollider.bounds.min.y + height + radius;

        RaycastHit hit;
        return Physics.SphereCast(origin, radius, direction, out hit, distance, solidMask, QueryTriggerInteraction.Ignore);
    }

    bool HasGroundAhead(Vector3 direction)
    {
        return HasGroundBelow(transform.position + direction * (bodyCollider.bounds.extents.x + 0.5f));
    }

    // the water has no collider, so nothing under the spot means water
    bool HasGroundBelow(Vector3 spot)
    {
        // long enough to still see the sand while standing on top of something
        float down = bodyCollider.bounds.extents.y + 3f;
        return Physics.Raycast(spot, Vector3.down, down, solidMask, QueryTriggerInteraction.Ignore);
    }

    // tries every turn on one side before the other, so the bot does not wiggle left and right
    Vector3 FindWayAround(Vector3 wanted)
    {
        for (int side = 0; side < 2; side++)
        {
            for (int i = 0; i < turnAngles.Length; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, turnAngles[i] * turnSide, 0f) * wanted;
                if (!IsBlocked(direction, lookAhead, 0.2f) && HasGroundAhead(direction))
                {
                    return direction;
                }
            }
            turnSide = -turnSide;
        }
        // boxed in: go back
        return -wanted;
    }

    // safety net: a bot caught on something jumps and tries the other side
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
        if (stuckTime > 0.5f)
        {
            movement.PressJump();
            turnSide = -turnSide;
            stuckTime = 0f;
        }
    }
}
