using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(BotMover))]
public class FallingTileBot : MonoBehaviour
{
    [SerializeField] PlatformManager platforms;
    [SerializeField] PlayerMovement[] rivals;
    [SerializeField] float thinkTime = 0.3f;
    [SerializeField] float pushRange = 1.3f;

    BotMover mover;
    PlayerMovement movement;
    PlayerPush push;
    float nextThinkTime;

    void Awake()
    {
        mover = GetComponent<BotMover>();
        movement = GetComponent<PlayerMovement>();
        push = GetComponent<PlayerPush>();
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
            mover.Stop();
            return;
        }

        GameObject tile = FindBestSafeTile();
        if (tile != null)
        {
            mover.SetGoal(tile.transform.position);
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

            if (distance < bestDistance && IsPathClear(safeTiles[i].transform.position))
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

    bool IsPathClear(Vector3 target)
    {
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        int steps = Mathf.CeilToInt(toTarget.magnitude);

        for (int i = 1; i <= steps; i++)
        {
            Vector3 point = transform.position + toTarget * ((float)i / steps);
            if (!mover.HasGroundAt(point))
            {
                return false;
            }
        }
        return true;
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
}
