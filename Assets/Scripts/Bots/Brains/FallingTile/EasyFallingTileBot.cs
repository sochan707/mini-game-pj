using UnityEngine;
using System.Collections.Generic;

// Falling Tile bot, Easy level: reads a new colour slowly and only looks after itself.
// It never pushes, hunts or dives. The values are set in Awake, so the Inspector does not change them.
[RequireComponent(typeof(BotMover))]
public class EasyFallingTileBot : MonoBehaviour
{
    [SerializeField] PlatformManager platforms;
    [SerializeField] PlayerMovement[] rivals;
    [SerializeField] float thinkTime = 0.3f;
    [SerializeField] float pushRange = 1.3f;
    [SerializeField] float huntRange = 4f;
    [SerializeField] float holeCheck = 3f;
    [SerializeField] bool canDive = true;
    [SerializeField] float diveTimeLeft = 1f;
    [SerializeField] float walkSpeed = 6f;
    [SerializeField] float diveGoalMin = 4f;
    [SerializeField] float diveGoalMax = 6f;
    [SerializeField] float diveHitMin = 1.6f;
    [SerializeField] float diveHitMax = 4f;
    [SerializeField] float diveLandDistance = 5f;
    [SerializeField] float maxGapLength = 5f;
    [SerializeField] float senseRange = 2.5f;   // chase and push blobs closer than this. 0 = never
    [SerializeField] float chaseTimeLeft = 2f;  // during the countdown, chase only while this much time is left

    float reactionTime; // stands still this long after a new colour

    BotMover mover;
    PlayerMovement movement;
    PlayerPush push;
    float nextThinkTime;

    // the four directions on the grid: right, left, forward, back
    int[] stepX = { 1, -1, 0, 0 };
    int[] stepZ = { 0, 0, 1, -1 };
    int[] cameFrom; // cameFrom[cell] is the cell we reached it from. -1 means not reached yet
    int[] queue;

    void Awake()
    {
        // Hard was picked in the lobby: add the Hard script, hand it our references and stop here
        if (ScoreManager.hardBots)
        {
            HardFallingTileBot hard = gameObject.AddComponent<HardFallingTileBot>();
            hard.Setup(platforms, rivals);
            enabled = false;
            return;
        }

        mover = GetComponent<BotMover>();
        movement = GetComponent<PlayerMovement>();
        push = GetComponent<PlayerPush>();

        // set here, because values saved in the prefab win over the ones above
        thinkTime = 0.6f;
        reactionTime = 1.2f;
        canDive = false;
        pushRange = 0f;   // 0 = never push
        huntRange = 0f;   // 0 = never hunt blobs next to a hole
        senseRange = 0f;  // 0 = never chase blobs
    }

    void Update()
    {
        if (Time.time < nextThinkTime)
        {
            return;
        }
        // small rand extra so bots don't think on the same frame
        nextThinkTime = Time.time + thinkTime + Random.Range(0f, 0.1f);
        Think();
    }

    void Think()
    {
        if (movement.IsDead())
        {
            mover.Stop();
            return;
        }

        if (!platforms.IsCountingDown())
        {
            PlayerMovement target = FindRivalNearHole();
            if (target == null)
            {
                target = FindNearbyRival();
            }
            if (target == null)
            {
                mover.Stop();
                return;
            }

            if (!ChaseAndPush(target))
            {
                TryDiveAtRival(target);
            }
            return;
        }

        // a new colour just showed: wait, like a player still reading it
        if (platforms.roundTime - platforms.GetTimeLeft() < reactionTime)
        {
            mover.Stop();
            return;
        }

        // countdown: push a blob next to us while there is still time to reach the safe tile
        PlayerMovement nearby = FindNearbyRival();
        if (nearby != null && platforms.GetTimeLeft() > chaseTimeLeft)
        {
            ChaseAndPush(nearby);
            return;
        }

        int goalCell = FindPathToSafeCell();
        if (goalCell != -1)
        {
            GameObject goalTile = platforms.GetTile(goalCell);
            if (IsPathClear(goalTile.transform.position, 0f))
            {
                // ground all the way, so walk straight instead of cell by cell
                mover.SetGoal(goalTile.transform.position);
            }
            else
            {
                GameObject stepTile = platforms.GetTile(FirstStepTo(goalCell));
                mover.SetGoal(stepTile.transform.position);
            }
            TryDiveToTile(goalTile);
        }
        else
        {
            // no safe tile can be reached: go to the nearest one anyway
            GameObject tile = FindBestSafeTile();
            if (tile != null)
            {
                mover.SetGoal(tile.transform.position);
            }
        }

        PushRivalInFront();
    }
    // find nearest safe tile
    GameObject FindBestSafeTile()
    {
        List<GameObject> safeTiles = platforms.GetSafePlatforms();

        GameObject best = null;
        float bestDistance = Mathf.Infinity;
        GameObject nearest = null;
        float nearestDistance = Mathf.Infinity;
        float allowedGap = 0f;
        if (mover.CanJumpGaps())
        {
            allowedGap = maxGapLength;
        }

        for (int i = 0; i < safeTiles.Count; i++)
        {
            Vector3 toTile = safeTiles[i].transform.position - transform.position;
            toTile.y = 0;
            float distance = toTile.magnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = safeTiles[i];
            }

            if (distance < bestDistance && IsPathClear(safeTiles[i].transform.position, allowedGap))
            {
                bestDistance = distance;
                best = safeTiles[i];
            }
        }

        if (best != null)
        {
            return best;
        }
        return nearest;
    }

    bool IsPathClear(Vector3 target, float maxGap)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        int steps = Mathf.CeilToInt(toTarget.magnitude);

        if (steps == 0)
        {
            return true;
        }

        float stepLength = toTarget.magnitude / steps;
        float gapLength = 0f;

        for (int i = 1; i <= steps; i++)
        {
            Vector3 point = transform.position + toTarget * ((float)i / steps);
            if (mover.HasGroundAt(point))
            {
                gapLength = 0f;
            }
            else
            {
                gapLength += stepLength;
                if (gapLength > maxGap)
                {
                    return false;
                }
            }
        }
        return true;
    }

    // Breadth first search over the tile grid, starting at the bot's cell.
    // Returns the closest safe cell by number of steps, or -1 if none can be reached.
    int FindPathToSafeCell()
    {
        int size = platforms.size;
        int count = size * size;
        if (cameFrom == null || cameFrom.Length != count)
        {
            cameFrom = new int[count];
            queue = new int[count];
        }
        for (int i = 0; i < count; i++)
        {
            cameFrom[i] = -1;
        }

        int start = platforms.GetCellIndex(transform.position);
        cameFrom[start] = start;
        queue[0] = start;
        int head = 0;
        int tail = 1;

        while (head < tail)
        {
            int cell = queue[head];
            head++;
            if (platforms.IsSafeCell(cell))
            {
                return cell;
            }

            int x = cell % size;
            int z = cell / size;
            for (int d = 0; d < 4; d++)
            {
                int nextX = x + stepX[d];
                int nextZ = z + stepZ[d];
                if (!IsInsideGrid(nextX, nextZ, size))
                {
                    continue;
                }

                int next = nextZ * size + nextX;
                if (platforms.GetTile(next) != null)
                {
                    tail = AddToQueue(next, cell, tail);
                }
                else if (mover.CanJumpGaps())
                {
                    // the neighbor is a hole: try the tile on the other side of it
                    int farX = x + stepX[d] * 2;
                    int farZ = z + stepZ[d] * 2;
                    if (IsInsideGrid(farX, farZ, size))
                    {
                        int far = farZ * size + farX;
                        if (platforms.GetTile(far) != null)
                        {
                            tail = AddToQueue(far, cell, tail);
                        }
                    }
                }
            }
        }
        return -1;
    }

    bool IsInsideGrid(int x, int z, int size)
    {
        return x >= 0 && x < size && z >= 0 && z < size;
    }

    // puts a cell in the queue if we have not reached it yet. Returns the new tail.
    int AddToQueue(int cell, int from, int tail)
    {
        if (cameFrom[cell] != -1)
        {
            return tail;
        }
        cameFrom[cell] = from;
        queue[tail] = cell;
        return tail + 1;
    }

    // walks back from the goal until the cell right after the start
    int FirstStepTo(int goal)
    {
        int start = platforms.GetCellIndex(transform.position);
        int cell = goal;
        while (cell != start && cameFrom[cell] != start)
        {
            cell = cameFrom[cell];
        }
        return cell;
    }

    void PushRivalInFront()
    {
        if (push == null)
        {
            return;
        }

        for (int i = 0; i < rivals.Length; i++)
        {
            if (rivals[i] != null && !rivals[i].IsDead())
            {
                if (mover.IsInFront(rivals[i].transform.position, pushRange))
                {
                    push.TryPush();
                    return;
                }
            }
        }
    }

    void TryDiveToTile(GameObject tile)
    {
        if (!canDive || !movement.CanControl())
        {
            return;
        }

        float timeLeft = platforms.GetTimeLeft();
        if (timeLeft > diveTimeLeft)
        {
            return;
        }

        Vector3 toTile = tile.transform.position - transform.position;
        toTile.y = 0;
        float distance = toTile.magnitude;
        if (distance <= timeLeft * walkSpeed)
        {
            return;
        }
        if (distance < diveGoalMin || distance > diveGoalMax)
        {
            return;
        }
        if (!mover.IsInFront(tile.transform.position, diveGoalMax))
        {
            return;
        }
        if (!IsPathClear(tile.transform.position, 0f))
        {
            return;
        }
        movement.PressDive();
    }

    void TryDiveAtRival(PlayerMovement target)
    {
        if (!canDive || !movement.CanControl())
        {
            return;
        }

        Vector3 toRival = target.transform.position - transform.position;
        toRival.y = 0f;
        float distance = toRival.magnitude;
        if (distance < diveHitMin || distance > diveHitMax)
        {
            return;
        }
        if (!mover.IsInFront(target.transform.position, diveHitMax))
        {
            return;
        }
        if (!mover.HasGroundAt(transform.position + transform.forward * diveLandDistance))
        {
            return;
        }

        movement.PressDive();
    }

    // the closest living rival within senseRange, or null
    PlayerMovement FindNearbyRival()
    {
        PlayerMovement best = null;
        float bestDistance = senseRange;

        for (int i = 0; i < rivals.Length; i++)
        {
            if (rivals[i] == null || rivals[i].IsDead())
            {
                continue;
            }

            Vector3 toRival = rivals[i].transform.position - transform.position;
            toRival.y = 0f;
            float distance = toRival.magnitude;
            if (distance < bestDistance)
            {
                best = rivals[i];
                bestDistance = distance;
            }
        }
        return best;
    }

    // walk to a rival and push when it is right in front. Returns true if we pushed.
    bool ChaseAndPush(PlayerMovement target)
    {
        mover.SetGoal(target.transform.position);
        if (mover.IsInFront(target.transform.position, pushRange))
        {
            push.TryPush();
            return true;
        }
        return false;
    }

    PlayerMovement FindRivalNearHole()
    {
        PlayerMovement best = null;
        float bestDistance = huntRange;

        for (int i = 0; i < rivals.Length; i++)
        {
            if (rivals[i] == null || rivals[i].IsDead())
            {
                continue;
            }

            Vector3 toRival = rivals[i].transform.position - transform.position;
            toRival.y = 0;
            float distance = toRival.magnitude;
            if (distance > bestDistance)
            {
                continue;
            }

            Vector3 behindRival = rivals[i].transform.position + toRival.normalized * holeCheck;
            if (!mover.HasGroundAt(behindRival))
            {
                best = rivals[i];
                bestDistance = distance;
            }
        }

        return best;
    }
}
