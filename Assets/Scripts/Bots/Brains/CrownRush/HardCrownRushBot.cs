using System.Collections.Generic;
using UnityEngine;

// Hard Crown Rush bot. The bots share out jobs (chase, cut off, wait), aim where the others
// are heading, jump when dived at, and run from corners when they wear the crown.
// EasyCrownRushBot adds it when Hard is picked in the lobby.
[RequireComponent(typeof(BotMover))]
[RequireComponent(typeof(CrownHolder))]
[RequireComponent(typeof(PlayerPush))]
public class HardCrownRushBot : MonoBehaviour
{
    [SerializeField] Crown crown;
    [SerializeField] Transform crownPoint;      // empty object on the crown, the spot bots walk to
    [SerializeField] float thinkTime = 0.1f;
    [SerializeField] float minStartDelay = 0.5f;
    [SerializeField] float maxStartDelay = 1.5f;
    [SerializeField] float lookAhead = 1.5f;    // how far in front we look for things in the way
    [SerializeField] float jumpHeight = 1.5f;   // lower than this above the feet = jump over it
    [SerializeField] PlayerMovement[] blobs;    // all four blobs, the bot skips itself
    [SerializeField] float pushRange = 2.2f;
    [SerializeField] float diveMin = 2.6f;      // closer than this a push is better
    [SerializeField] float diveMax = 6f;
    [SerializeField] float minDiveWait = 1.5f;
    [SerializeField] float maxDiveWait = 4f;
    [SerializeField] float escapeDistance = 4f; // how far ahead it picks a spot to run to
    [SerializeField] float edgeMargin = 5f;     // a push slides a blob about this far
    [SerializeField] float maxLead = 1f;        // the furthest into the future it guesses
    [SerializeField] float waitDistance = 4f;   // how far the waiting bots stand back
    [SerializeField] float jobTime = 1f;        // jobs are kept this long, so they do not flip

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
    float nextDiveTry;
    float turnSide = 1f;    // 1 = try turning right first, -1 = left
    int solidMask;
    int rank;               // 0 = nearest bot (chase or grab), 1 = cut off, 2 = wait
    float nextRankTime;
    CrownHolder rankedWearer;   // who wore the crown when the jobs were given out
    bool canDive;               // only true when the goal is something to hit
    List<HardCrownRushBot> allBots = new List<HardCrownRushBot>();

    // turns to try when the way is blocked, smallest first
    float[] turnAngles = { 30f, 60f, 90f, 120f, 150f };

    void Awake()
    {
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

    // the Easy script calls this right after it adds this one
    public void Setup(Crown theCrown, Transform pointOnCrown, PlayerMovement[] allBlobs)
    {
        crown = theCrown;
        crownPoint = pointOnCrown;
        blobs = allBlobs;
    }

    void Start()
    {
        home = crown.transform.position;
        for (int i = 0; i < blobs.Length; i++)
        {
            if (blobs[i] != null && blobs[i].GetComponent<HardCrownRushBot>() != null)
            {
                allBots.Add(blobs[i].GetComponent<HardCrownRushBot>());
            }
        }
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
            nextThinkTime = Time.time + thinkTime;
            Think();
        }
        Walk();
        // every frame, so a chance is not missed between two thinks
        PushInFront();
        TryDive();
        JumpFromDive();
    }

    void Think()
    {
        CrownHolder wearer = crown.Holder;

        // new jobs when the crown changes hands, or the old ones have run out
        if (wearer != rankedWearer || Time.time >= nextRankTime)
        {
            GiveRanks(wearer);
        }

        canDive = false;
        if (wearer == myHolder)
        {
            goal = FindEscapePoint();
        }
        else if (wearer == null)
        {
            if (rank == 0)
            {
                goal = crownPoint.position;
                canDive = true;
            }
            else
            {
                // ready to hit whoever picks it up
                goal = StandBack(crownPoint.position);
            }
        }
        else
        {
            PlayerMovement target = wearer.GetComponent<PlayerMovement>();
            float distance = FlatDistance(transform.position, target.transform.position);
            if (rank == 2)
            {
                // the crown will drop around here
                goal = StandBack(target.transform.position);
            }
            else if (rank == 1 && distance > diveMax)
            {
                // cut across: head for where the wearer is going
                goal = Predict(target, maxLead);
                canDive = true;
            }
            else
            {
                goal = Predict(target, LeadTime(distance));
                canDive = true;
            }
        }
    }

    // one bot hands out the jobs for all of them, so two never pick the same one
    void GiveRanks(CrownHolder wearer)
    {
        Vector3 target = crownPoint.position;
        if (wearer != null)
        {
            target = wearer.transform.position;
        }

        List<HardCrownRushBot> waiting = new List<HardCrownRushBot>();
        for (int i = 0; i < allBots.Count; i++)
        {
            // the wearer runs away, it needs no job
            if (allBots[i].myHolder != wearer)
            {
                waiting.Add(allBots[i]);
            }
            allBots[i].rankedWearer = wearer;
            allBots[i].nextRankTime = Time.time + jobTime;
        }

        // nearest first
        int nextRank = 0;
        while (waiting.Count > 0)
        {
            int nearest = 0;
            float nearestDistance = Mathf.Infinity;
            for (int i = 0; i < waiting.Count; i++)
            {
                float distance = FlatDistance(waiting[i].transform.position, target);
                // a bot that is down, drowned or switched off goes to the back of the line
                if (!waiting[i].isActiveAndEnabled || !waiting[i].movement.CanControl())
                {
                    distance = distance + 1000f;
                }
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = i;
                }
            }
            waiting[nearest].rank = nextRank;
            waiting.RemoveAt(nearest);
            nextRank++;
        }
    }

    // how far into the future to aim, more when the target is further away
    float LeadTime(float distance)
    {
        // close: face it, so the push lands
        if (distance < diveMin)
        {
            return 0.1f;
        }
        // dive range: a dive flies at about 9
        if (distance <= diveMax)
        {
            return distance / 9f;
        }
        // further: we walk at 6
        return Mathf.Min(distance / 6f, maxLead);
    }

    // where a blob will be if it keeps going, pulled back if that is in the water
    Vector3 Predict(PlayerMovement blob, float time)
    {
        Vector3 speed = blob.GetComponent<Rigidbody>().linearVelocity;
        speed.y = 0f;
        Vector3 spot = blob.transform.position + speed * time;

        for (int i = 0; i < 4; i++)
        {
            if (!HasGroundBelow(spot))
            {
                spot = Vector3.Lerp(blob.transform.position, spot, 0.5f);
            }
        }
        return spot;
    }

    // a spot on our side of the middle point, waitDistance away from it
    Vector3 StandBack(Vector3 middle)
    {
        Vector3 away = transform.position - middle;
        away.y = 0f;
        Vector3 spot = middle + away.normalized * waitDistance;

        // our side is water: stand on the island side instead
        if (!HasGroundBelow(spot))
        {
            Vector3 inland = home - middle;
            inland.y = 0f;
            spot = middle + inland.normalized * waitDistance;
        }
        return spot;
    }

    // of 8 ways, the one that stays clear of where the others are heading and leads somewhere
    Vector3 FindEscapePoint()
    {
        Vector3 best = home;
        float bestScore = -Mathf.Infinity;

        for (int i = 0; i < 8; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            Vector3 point = transform.position + direction * escapeDistance;
            if (!IsAwayFromWater(point) || IsBlocked(transform.position, direction, escapeDistance, jumpHeight))
            {
                continue;
            }

            // far from the others is good, far from the middle is bad (corners are traps)
            float score = NearestRivalDistance(point) - Vector3.Distance(point, home) * 0.3f;
            // fewer than 3 ways out is a dead end
            if (CountWaysOut(point) < 3)
            {
                score = score - 6f;
            }
            if (score > bestScore)
            {
                bestScore = score;
                best = point;
            }
        }
        return best;
    }

    // how many of 8 ways we could keep running from there
    int CountWaysOut(Vector3 point)
    {
        int ways = 0;
        for (int i = 0; i < 8; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            if (HasGroundBelow(point + direction * escapeDistance)
                && !IsBlocked(point, direction, escapeDistance, jumpHeight))
            {
                ways++;
            }
        }
        return ways;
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
            // where it is and where it is heading, a charging rival would else seem gone past
            nearest = Mathf.Min(nearest, FlatDistance(blobs[i].transform.position, point));
            nearest = Mathf.Min(nearest, FlatDistance(Predict(blobs[i], 0.5f), point));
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
        bool blocked = IsBlocked(transform.position, direction, distance, 0.2f);

        if (blocked && !IsBlocked(transform.position, direction, distance, jumpHeight))
        {
            movement.SetMoveInput(direction);
            movement.PressJump();
            return;
        }

        if (blocked || !HasGroundAhead(direction))
        {
            direction = FindWayAround(direction);
        }

        movement.SetMoveInput(direction);
        JumpWhenStuck();
    }

    void PushInFront()
    {
        CrownHolder wearer = crown.Holder;

        for (int i = 0; i < blobs.Length; i++)
        {
            if (blobs[i] == null || blobs[i] == movement || blobs[i].IsDead() || blobs[i].IsKnockedDown())
            {
                continue;
            }
            // when another blob wears the crown, only that one is worth a push
            if (wearer != null && wearer != myHolder && blobs[i].gameObject != wearer.gameObject)
            {
                continue;
            }
            if (mover.IsInFront(blobs[i].transform.position, pushRange))
            {
                push.TryPush();
                return;
            }
        }
    }

    // dives at the crown or where its wearer is heading when lined up
    void TryDive()
    {
        // never with the crown on: lying down after a dive makes an easy target
        if (!canDive || crown.Holder == myHolder || Time.time < nextDiveTry || !movement.CanControl() || !movement.IsGrounded())
        {
            return;
        }

        Vector3 toGoal = goal - transform.position;
        toGoal.y = 0f;
        float distance = toGoal.magnitude;
        if (distance < diveMin || distance > diveMax || Vector3.Angle(transform.forward, toGoal) > 12f)
        {
            return;
        }

        // a dive flies about 5.5 and then slides about 5 more, both must end on sand
        if (!HasGroundBelow(transform.position + transform.forward * 5.5f)
            || !HasGroundBelow(transform.position + transform.forward * 10.5f)
            || IsBlocked(transform.position, transform.forward, distance, 0.2f))
        {
            return;
        }

        movement.PressDive();
        // a random wait, so the three bots do not dive together every time
        nextDiveTry = Time.time + Random.Range(minDiveWait, maxDiveWait);
    }

    // a rival flying at us: jump
    // shortcut: the hop is too low to clear a blob so the dive still hits, step aside too if it must dodge
    void JumpFromDive()
    {
        for (int i = 0; i < blobs.Length; i++)
        {
            if (blobs[i] == null || blobs[i] == movement || !blobs[i].IsDiving())
            {
                continue;
            }
            Vector3 toMe = transform.position - blobs[i].transform.position;
            toMe.y = 0f;
            Vector3 flying = blobs[i].GetComponent<Rigidbody>().linearVelocity;
            flying.y = 0f;
            if (toMe.magnitude < diveMax && Vector3.Angle(flying, toMe) < 25f)
            {
                movement.PressJump();
                return;
            }
        }
    }

    float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // something solid in the way, checked from this height above the feet and up
    bool IsBlocked(Vector3 from, Vector3 direction, float distance, float height)
    {
        float radius = bodyCollider.bounds.extents.x * 0.9f;
        Vector3 origin = from;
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
                if (!IsBlocked(transform.position, direction, lookAhead, 0.2f) && HasGroundAhead(direction))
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
